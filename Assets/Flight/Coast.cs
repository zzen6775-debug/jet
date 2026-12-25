using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;

public partial class Sortie {
 public GameObject coast;
 readonly Dictionary<string,MeshRenderer> art=new Dictionary<string,MeshRenderer>();
 readonly Dictionary<Material,Material> paintsBySource=new Dictionary<Material,Material>();
 readonly List<Transform> vanes=new List<Transform>();
 readonly Transform[] wheels=new Transform[TotalPilots],flypast=new Transform[3];
 readonly TrailRenderer[,] vapour=new TrailRenderer[TotalPilots,2];
 readonly TrailRenderer[] damageSmoke=new TrailRenderer[TotalPilots];
 Material wake,fireGlow;
 Material navRed,navGreen,navWhite;
 Material skyMat,oceanMat;
 Light sunLight,fillLight;
 int appliedDayPhase=-1;
 Transform[] mapRoots=new Transform[3];
 Transform activeMapRoot;
 int appliedMap=-1;
 readonly List<Transform> plumes=new List<Transform>();
 int engineType=-1;
 void Exhaust(){
    if(engineType!=desk.Current){
        foreach(var f in plumes)if(f)Destroy(f.gameObject);
        plumes.Clear();engineType=desk.Current;
        foreach(var m in transform.GetChild(0).GetComponentsInChildren<MeshRenderer>()){
            if(!m.name.StartsWith("Nozzle"))continue;
            var flare=GameObject.CreatePrimitive(PrimitiveType.Quad);
            flare.GetComponent<Collider>().enabled=false;flare.name="Heat";
            var r=flare.GetComponent<Renderer>();r.sharedMaterial=fireGlow;r.shadowCastingMode=ShadowCastingMode.Off;
            flare.transform.SetParent(transform,false);
            flare.transform.localPosition=transform.InverseTransformPoint(m.bounds.center)+Vector3.back*.41f;
            plumes.Add(flare.transform);
        }
    }
    float g=jet.Crashed||jet.Fuel<=0||jet.PowerCut||crew.Active?0:jet.Boosting?1:jet.Braking?.15f:.47f;
    fireGlow.color=new Color(1,.38f+.15f*g,.09f+.14f*g,g*.68f);
    foreach(var plume in plumes){
        plume.localScale=Vector3.one*(2.1f+2.2f*g);
        plume.gameObject.SetActive(g>0);
    }
 }
 Transform deck;
 float artFlip,originalFov;
 static Color Hex(string hex){
    ColorUtility.TryParseHtmlString("#"+hex,out var color);return color;
 }
 Material Finish(Material src){
    if(paintsBySource.TryGetValue(src,out Material m))return m;
    string name=src.name;
    m=new Material(src){name=name,enableInstancing=true};
    if(name.StartsWith("Paint")){
        m.shader=Resources.Load<Shader>("Enamel");
        if(name.Length==11)m.color=Hex(name.Substring(5));
        bool terrainMatte=name=="Paint7CB565"||name=="Paint589B57"||name=="Paint98B96B"||name=="Paint8ABE71"||name=="PaintF4DA95"||name=="PaintD8B674"||
            name=="PaintE4EBEC"||name=="PaintD9E2E5"||name=="PaintC7D8E0"||name=="Paint8A8E88"||name=="Paint6E756F"||name=="Paint4D5962"||name=="PaintA48D6A"||
            name=="Paint3A4652"||name=="Paint8C969B"||name=="PaintA7AEAA"||name=="PaintB9B5A9"||name=="PaintD8D4C8"||name=="PaintA8ADB0"||name=="Paint6A7C8C"||
            name=="Paint3D5468"||name=="Paint9E7962"||name=="PaintC6B08B"||name=="Paint4E7D8E"||name=="Paint7D8F9A"||name=="PaintBDB8AC"||name=="Paint556D7C"||
            name=="Paint7C5A44"||name=="Paint3F8FA6"||name=="Paint3A83A1"||name=="Paint4BAFC6"||name=="Paint9EDCE7";
        m.SetFloat("_Tile",terrainMatte?.22f:.88f);
        m.SetFloat("_Glossiness",terrainMatte?.14f:.32f);
        m.SetFloat("_Metallic",terrainMatte?.025f:.20f);
        m.SetFloat("_RimStrength",terrainMatte?.01f:.11f);
        m.SetColor("_RimColor",new Color(.42f,.74f,1f,1));
        if(name=="Paint7CB565")m.color=Hex("5CA36B");
        if(name=="Paint35495A")m.color=Hex("29465E");
        if(name=="Paint789399")m.color=Hex("6C8D99");
        if(name=="PaintFFD37A"||name=="PaintFFC166"||name=="PaintE6F2EE")m.SetColor("_EmissionColor",WindowEmission(name,appliedDayPhase>=0?appliedDayPhase:Mathf.Clamp(world.timeOfDay,0,2)));
    }else{
        if(name.Length==7 && name[0]=='V')m.color=Hex(name.Substring(1));
        bool glass=name=="Glass"||name=="Sky"||name=="V44F3D2";
        bool glow=name=="Hot"||name=="Fire"||name=="VFFF493"||name=="VFFB62C";
        if(glass){
            var tint=m.color;tint.a=1;
            m.shader=Resources.Load<Shader>("JetGlass");
            m.SetColor("_Color",tint*.66f);m.SetColor("_SkyColor",new Color(.46f,.72f,.95f,1));
            m.SetFloat("_Smoothness",.94f);m.SetFloat("_Metallic",.72f);m.SetFloat("_Fresnel",2.6f);m.SetFloat("_Strength",.68f);
        }else{
            m.SetFloat("_Glossiness",glow?.22f:.38f);
            m.SetFloat("_Metallic",glow?.08f:.12f);
        }
        if(glow){
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",m.color*.56f);
        }
    }
    paintsBySource[src]=m;
    return m;
 }
 Transform Kit(string key,Transform parent,Vector3 at){
    var t=new GameObject(key).transform;t.SetParent(parent?parent:activeMapRoot,false);t.localPosition=at;
    t.localScale=new Vector3(artFlip,1,1);
    var src=art[key];t.gameObject.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
    t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials.Select(Finish).ToArray();
    return t;
 }
  void WorldArt(){
    view=Camera.main;originalFov=view.fieldOfView;
    view.allowHDR=true;view.allowMSAA=true;QualitySettings.antiAliasing=4;
    QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowDistance=260;
    QualitySettings.shadowResolution=ShadowResolution.High;QualitySettings.shadowCascades=4;
    foreach(var l in FindObjectsOfType<Light>())if(l.type==LightType.Directional){
        if(!sunLight)sunLight=l;
        l.transform.rotation=Quaternion.LookRotation(new Vector3(-.65f,-.46f,-.66f));
        l.intensity=1.20f;l.color=Hex("FFD6AC");l.shadows=LightShadows.Soft;
        l.shadowStrength=.82f;l.shadowBias=.028f;l.shadowNormalBias=.22f;
    }
    var fill=new GameObject("Sky fill").AddComponent<Light>();fillLight=fill;
    fill.type=LightType.Directional;fill.color=Hex("86B8FF");fill.intensity=.20f;fill.shadows=LightShadows.None;
    fill.transform.rotation=Quaternion.LookRotation(new Vector3(.48f,-.18f,-.86f));
    RenderSettings.ambientMode=AmbientMode.Trilight;
    RenderSettings.ambientSkyColor=Hex("90B7E4");RenderSettings.ambientEquatorColor=Hex("7088B0");
    RenderSettings.ambientGroundColor=Hex("41435B");RenderSettings.fogColor=Hex("C9C9D7");
    RenderSettings.fogStartDistance=700;RenderSettings.fogEndDistance=7800;
    view.clearFlags=CameraClearFlags.Skybox;
    skyMat=new Material(Resources.Load<Shader>("Daybreak"));
    oceanMat=new Material(Resources.Load<Shader>("Tide"));
    RenderSettings.skybox=skyMat;
    GameObject.Find("Lagoon").GetComponent<Renderer>().sharedMaterial=oceanMat;
    foreach(var m in coast.GetComponentsInChildren<MeshRenderer>())art[m.name]=m;
    artFlip=Mathf.Sign(art["Compass"].GetComponent<MeshFilter>().sharedMesh.bounds.center.x);
    var roots=SceneManager.GetActiveScene().GetRootGameObjects();
    mapRoots[0]=new GameObject("Map_Archipelago").transform;
    foreach(var go in roots)if(go.name.StartsWith("Island "))go.transform.SetParent(mapRoots[0],true);
    ScaleArchipelago(mapRoots[0]);
    activeMapRoot=mapRoots[0];
    DressMap(activeMapRoot);
    // The legacy Coast "Pack" was an overlay of floating vest/wing panels
    // sized for the block-man template.  Pilot.prefab now contains the full
    // detailed vest, pack and embroidered crest, so that overlay is retired.
    fireGlow=new Material(Resources.Load<Shader>("Plume"));
    wake=new Material(Shader.Find("Sprites/Default"));
    deck=new GameObject("Breakwater flypast").transform;
    for(int i=0;i<3;i++){
        var t=Instantiate(desk.airframes[new[]{4,0,2}[i]],deck).transform;
        Polish(t);flypast[i]=t;
        if(i>0)for(int s=-1;s<=1;s+=2){
            var stream=new GameObject("Flight stream").AddComponent<LineRenderer>();
            stream.transform.SetParent(t,false);stream.sharedMaterial=wake;stream.useWorldSpace=false;
            stream.positionCount=2;stream.SetPosition(0,new Vector3(s*3.4f,0,-4));stream.SetPosition(1,new Vector3(s*3.4f,0,-41));
            stream.startColor=new Color(1,.98f,.85f,.87f);stream.endColor=new Color(.9f,.95f,1,0);
            stream.startWidth=.16f;stream.endWidth=.9f;
        }
    }
    Flyby();
  }
  // The legacy islands live directly in Sortie.unity. Compact them in memory
  // before DressMap so the procedural airport kit sees the final coordinates.
  // Terrain/runway meshes shrink by half on X/Z; buildings keep their dimensions
  // and original local offsets around each scaled anchor.
  void ScaleArchipelago(Transform root){
    int terrain=0,buildings=0,trees=0,unknown=0;
    foreach(Transform island in root){
      for(int k=island.childCount-1;k>=0;k--){
        Transform c=island.GetChild(k);string n=c.name;Vector3 old=c.position;
        bool isTerrain=n=="Field"||n.StartsWith("Land")||n.StartsWith("Meadow")||n.StartsWith("Clearing");
        bool isBuilding=n=="Depot"||n.StartsWith("Hangar")||n.StartsWith("Tower")||n=="Pump";
        bool isPavement=n.StartsWith("Strip")||n=="Runway"||n=="HostileRunway";
        if(isTerrain){
          c.position=WorldLayout.ScalePoint(old);
          c.localScale=new Vector3(c.localScale.x*WorldLayout.Scale,c.localScale.y,c.localScale.z*WorldLayout.Scale);
          terrain++;
        }else if(n.StartsWith("Tree")){
          c.position=WorldLayout.ScalePoint(old);
          c.localScale*=WorldLayout.Scale;
          trees++;
        }else if(isBuilding){
          Vector2 best=WorldLayout.SourceAnchors[0];float bestD=float.MaxValue;
          foreach(var a in WorldLayout.SourceAnchors){
            float dx=old.x-a.x,dz=old.z-a.y,d=dx*dx+dz*dz;
            if(d<bestD){bestD=d;best=a;}
          }
          Vector2 na=WorldLayout.ScaleAnchor(best);
          c.position=new Vector3(na.x+(old.x-best.x),old.y,na.y+(old.z-best.y));
          buildings++;
        }else if(isPavement){
          // Runways/aprons keep their original footprint just like airport
          // buildings; only their site anchor moves with the compacted island.
          Vector2 best=WorldLayout.SourceAnchors[0];float bestD=float.MaxValue;
          foreach(var a in WorldLayout.SourceAnchors){
            float dx=old.x-a.x,dz=old.z-a.y,d=dx*dx+dz*dz;
            if(d<bestD){bestD=d;best=a;}
          }
          Vector2 na=WorldLayout.ScaleAnchor(best);
          c.position=new Vector3(na.x+(old.x-best.x),old.y,na.y+(old.z-best.y));
        }else{
          unknown++;
          #if JET_QA
          if(unknown<=12)Debug.Log("ARCH_SCALE_UNKNOWN "+n+" "+old);
          #endif
        }
      }
    }
    Debug.Log("ARCH_SCALE terrain="+terrain+" buildings="+buildings+" trees="+trees+" unknown="+unknown);
  }
 void DressMap(Transform root){
    if(!root)return;
    activeMapRoot=root;
    foreach(var t in root.GetComponentsInChildren<MeshRenderer>(true)){
        if(t.name.StartsWith("Tree")){t.shadowCastingMode=ShadowCastingMode.On;continue;}
        if(t.sharedMaterial && t.sharedMaterial.name.StartsWith("Paint"))
            t.sharedMaterials=t.sharedMaterials.Select(Finish).ToArray();
    }
    // The old island FBX stacks a thin decorative Meadow layer only 7-19 mm above Land.
    // Retire it instead of fighting 24-bit depth quantization at range.
    foreach(var t in root.GetComponentsInChildren<MeshRenderer>(true)){
        if(t.name.StartsWith("Land")||t.name.StartsWith("Clearing")||t.name=="MountainTerrain"||t.name=="CityGround"){
            t.shadowCastingMode=ShadowCastingMode.Off;
        }else if(t.name.StartsWith("Meadow")){
            t.enabled=false;
        }
    }
    foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(o=>o.name=="Depot")){
        var mid=t.position+Vector3.right*48;bool main=Mathf.Abs(mid.x)<.1f;
        for(int j=0;j<2;j++){
            var shop=Kit(j==0?"SHOP":"LUCK",null,mid+new Vector3(40,0,j==0?-23:23));
            void Solid(float x,float y,float z,float w,float h,float d){
                var b=shop.gameObject.AddComponent<BoxCollider>();b.center=new Vector3(x*artFlip,y,z);b.size=new Vector3(w,h,d);
            }
            Solid(4,2.65f,0,8.8f,5.3f,15);Solid(2,6.1f,0,14,1.85f,16);Solid(-1.1f,.95f,0,1.64f,1.68f,12.7f);
            for(int k=-1;k<=1;k+=2)Solid(-3.9f,2.75f,6.95f*k,.45f,5.5f,.47f);
        }
        if(main)Kit("Threshold",null,mid-Vector3.up*8);
        Kit("Apron",null,t.position);
        var concrete=new GameObject("Apron surface");concrete.transform.position=t.position+Vector3.right*9;
        var pad=concrete.AddComponent<BoxCollider>();pad.size=new Vector3(18,.24f,13);pad.center=Vector3.up*.12f;
        concrete.name="Field";concrete.transform.SetParent(root,true);
        for(int k=-1;k<=1;k+=2){
            var p=mid+new Vector3(-41,.235f,22*k);
            Kit("Tug",null,p).localEulerAngles=new Vector3(0,90+17*k,0);
            var pole=mid+new Vector3(main?46:35,0,k*(main?560:305));
            Kit("Mast",null,pole);
            vanes.Add(Kit("Sock",null,pole+Vector3.up*10.25f));
        }
    }
 }
 Transform EnsureMap(int id){
    if(id<0||id>2)id=0;
    if(mapRoots[id])return mapRoots[id];
    string key=id==1?"Mountain":"City";
    var prefab=Resources.Load<GameObject>("Maps/"+key);
    if(!prefab)return null;
    var go=Instantiate(prefab);go.name="Map_"+key;
    go.SetActive(false);
    mapRoots[id]=go.transform;
    DressMap(go.transform);
    return mapRoots[id];
 }
 void ApplyWorldMap(){
    int id=Mathf.Clamp(world.map,0,2);
    if(id==appliedMap)return;
    var target=EnsureMap(id);
    if(!target)return;
    for(int i=0;i<mapRoots.Length;i++)if(mapRoots[i])mapRoots[i].gameObject.SetActive(i==id);
    activeMapRoot=target;appliedMap=id;
    #if JET_QA
    Debug.Log("MAP_APPLY "+id+" "+string.Join(" ",Enumerable.Range(0,mapRoots.Length).Select(i=>i+":"+(mapRoots[i]?mapRoots[i].name+"="+mapRoots[i].gameObject.activeSelf:"null"))));
    #endif
    // Keep a canonical runway naming baseline for this theatre, then Begin()
    // flips ownership for a red-side sortie exactly like the original islands.
    foreach(var c in target.GetComponentsInChildren<BoxCollider>(true))if(c.name=="Runway"||c.name=="HostileRunway")
        c.name=c.transform.position.z>7000f?"HostileRunway":"Runway";
    runwaysFlipped=false;
    if(crew){
        crew.armories=target.GetComponentsInChildren<Transform>(true).Where(o=>o.name=="Depot").ToArray();
        if(crew.armories.Length>0&&desk)desk.home=crew.armories.OrderBy(o=>Mathf.Abs(o.position.z)).First();
        if(id!=0)crew.fuelStops=target.GetComponentsInChildren<Transform>(true).Where(o=>o.name=="Pump").ToArray();
    }
 }
 void Polish(Transform root){
    foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){
        if(r.name.StartsWith("Nozzle"))continue;
        r.sharedMaterials=r.sharedMaterials.Select(Finish).ToArray();
    }
    AddAircraftLights(root);
 }
 Material Emissive(Color c){var m=new Material(Resources.Load<Shader>("Tracer"));m.SetColor("_Color",c);return m;}
 void AddAircraftLights(Transform root){
    if(root.Find("NavLights"))return;
    if(!navRed){navRed=Emissive(new Color(3.2f,.23f,.13f,1));navGreen=Emissive(new Color(.16f,3.0f,.8f,1));navWhite=Emissive(new Color(2.4f,2.2f,1.7f,1));}
    Bounds b=new Bounds();bool has=false;
    foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true)){
        var mesh=mf.sharedMesh;if(!mesh)continue;
        var mb=mesh.bounds;
        for(int c=0;c<8;c++){
            var p=new Vector3((c&1)==0?mb.min.x:mb.max.x,(c&2)==0?mb.min.y:mb.max.y,(c&4)==0?mb.min.z:mb.max.z);
            p=root.InverseTransformPoint(mf.transform.TransformPoint(p));
            if(!has){b=new Bounds(p,Vector3.zero);has=true;}else b.Encapsulate(p);
        }
    }
    if(!has)return;
    var holder=new GameObject("NavLights").transform;holder.SetParent(root,false);
    var bulb=new Vector3(Mathf.Clamp(b.size.x*.0065f,.045f,.09f),Mathf.Clamp(b.size.y*.006f,.03f,.065f),Mathf.Clamp(b.size.z*.013f,.11f,.23f));
    void Lamp(string id,Vector3 at,float scale,Material mat){
        var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name=id;Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(holder,false);go.transform.localPosition=at;go.transform.localScale=bulb*scale;
        var mr=go.GetComponent<MeshRenderer>();mr.sharedMaterial=mat;mr.shadowCastingMode=ShadowCastingMode.Off;
    }
    float wy=b.center.y+b.extents.y*.07f,wz=b.center.z-b.extents.z*.08f;
    Lamp("Port",new Vector3(b.center.x-b.extents.x*.992f,wy,wz),1f,navRed);
    Lamp("Starboard",new Vector3(b.center.x+b.extents.x*.992f,wy,wz),1f,navGreen);
    Lamp("Tail",new Vector3(b.center.x,b.center.y+b.extents.y*.78f,b.center.z-b.extents.z*.985f),.72f,navWhite);
 }
 void AnimateAircraftLights(){
    if(!navRed)return;
    float t=Time.time;float breath=.80f+.20f*Mathf.Sin(t*2.05f);
    navRed.SetColor("_Color",new Color(3.2f*breath,.23f*breath,.13f*breath,1));
    navGreen.SetColor("_Color",new Color(.16f*breath,3.0f*breath,.8f*breath,1));
    float a=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2.7f)),28f),b=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2.7f-1.1f)),42f);
    float h=.75f+2.4f*a+1.5f*b;
    navWhite.SetColor("_Color",new Color(2.2f*h,2.0f*h,1.55f*h,1));
 }
 static readonly float[] spans={5.55f,5.02f,6.8f,8.6f,7.65f};
 void Outfit(Transform ship,int i){
    if(!wheels[i]){
        wheels[i]=Kit("Undercarriage",ship,Vector3.zero);
        for(int j=0;j<2;j++){
            var tr=new GameObject("Vapour").AddComponent<TrailRenderer>();
            tr.transform.SetParent(ship,false);
            tr.sharedMaterial=wake;tr.time=.84f;tr.startWidth=.28f;tr.endWidth=.68f;
            tr.startColor=new Color(.8f,.96f,1,.48f);tr.endColor=new Color(.8f,.96f,1,0);
            tr.minVertexDistance=1;tr.emitting=false;tr.shadowCastingMode=ShadowCastingMode.Off;
            vapour[i,j]=tr;
        }
    }
    var a=world.jets[i];bool own=i==Me;
    var t=ship.position;
    bool gear=own?jet.Grounded || (t.y<50 && jet.Speed<85):a.ground || (t.y<50 && a.rot.x<35);
    var scale=wheels[i].localScale;
    scale.y=Mathf.MoveTowards(scale.y,gear?1:.02f,Time.deltaTime*2.4f);
    wheels[i].localScale=scale;wheels[i].gameObject.SetActive(scale.y>.03f && !(own?jet.Crashed:a.dead));
    float span=spans[type[i]];
    for(int j=0;j<2;j++){
        var tr=vapour[i,j];
        tr.transform.localPosition=new Vector3((j*2-1)*span,0,-2.8f);
        bool fastSilk=own&&!jet.Boosting;
        tr.time=fastSilk?.42f:.84f;tr.startWidth=fastSilk?.16f:.28f;tr.endWidth=fastSilk?.36f:.68f;
        tr.startColor=new Color(.8f,.96f,1,fastSilk?.28f:.48f);
        tr.emitting=t.y>55 && (own?!jet.Crashed && (jet.Boosting||Mathf.Abs(Mathf.DeltaAngle(0,ship.eulerAngles.z))>32||jet.Speed>jet.cruise*.94f):!a.dead && !a.ground);
    }
    if(!damageSmoke[i]){
        var smoke=new GameObject("Engine damage smoke").AddComponent<TrailRenderer>();
        smoke.transform.SetParent(ship,false);smoke.transform.localPosition=new Vector3(0,.15f,-4.6f);
        smoke.sharedMaterial=wake;smoke.time=1.15f;smoke.minVertexDistance=.7f;smoke.emitting=false;smoke.shadowCastingMode=ShadowCastingMode.Off;
        damageSmoke[i]=smoke;
    }
    var smokeTrail=damageSmoke[i];int damage=a.engine;
    smokeTrail.emitting=damage>0&&!a.dead&&!(own&&jet.Crashed);
    if(damage>0){
        smokeTrail.startWidth=damage>=2?.85f:.45f;smokeTrail.endWidth=damage>=2?2.8f:1.4f;
        smokeTrail.startColor=damage>=2?new Color(.16f,.18f,.20f,.82f):new Color(.48f,.53f,.57f,.52f);
        smokeTrail.endColor=damage>=2?new Color(.24f,.26f,.28f,0f):new Color(.55f,.58f,.60f,0f);
    }
 }
 void Flyby(){
    float time=Time.timeSinceLevelLoad;
    view.fieldOfView=44;
    float beat=Mathf.Sin(time*.24f);
    Vector3 flyAnchor=WorldLayout.ScalePoint(new Vector3(-1040,0,-1620));
    float cx=flyAnchor.x+200*Mathf.Sin(time*.045f),cz=flyAnchor.z+200*Mathf.Sin(time*.063f),cy=530+45*beat;
    // Mountain terrain rises above the old island's fly-by camera; lift it clear
    // of any collider (terrain, tower, tall city block) without changing the anchors.
    if(Physics.Raycast(new Vector3(cx,1200,cz),Vector3.down,out var floorHit,1300,~0,QueryTriggerInteraction.Ignore))
        cy=Mathf.Max(cy,floorHit.point.y+170);
    view.transform.SetPositionAndRotation(new Vector3(cx,cy,cz),Quaternion.Euler(8+beat,16+beat*3,0));
    for(int i=0;i<3;i++){
        float wobble=Mathf.Sin(time*.62f+i*2);
        var anchor=i==0?new Vector3(5.65f,-.47f,24.8f):i==1?new Vector3(-10,17,72):new Vector3(8,24,97);
        anchor.y+=wobble*(i==0?.21f:1.6f);
        anchor.x*=Mathf.Max(.78f,view.aspect/1.7778f);
        var f=flypast[i];
        f.SetPositionAndRotation(view.transform.TransformPoint(anchor),view.transform.rotation*Quaternion.Euler(17+1.8f*wobble,-128+beat*4,18+wobble*5));
    }
 }
 void ApplyWorldTime(){
    int phase=Mathf.Clamp(world.timeOfDay,0,2);
    if(phase==appliedDayPhase)return;
    if(!skyMat||!oceanMat||!sunLight||!fillLight)return;
    appliedDayPhase=phase;
    Vector3 sunDir,lightForward,fillForward,waterDir;
    Color sunColor,fillColor,ambSky,ambEq,ambGr,fog;
    float sunIntensity,fillIntensity,shadowStrength,fogStart,fogEnd;
    if(phase==0){
        sunDir=new Vector3(.28f,.67f,.68f).normalized;lightForward=-sunDir;fillForward=new Vector3(.48f,-.16f,-.86f).normalized;waterDir=sunDir;
        sunColor=Hex("FFF0D4");sunIntensity=1.22f;shadowStrength=.80f;fillColor=Hex("9BCBFF");fillIntensity=.22f;
        ambSky=Hex("91BFE8");ambEq=Hex("7696B4");ambGr=Hex("506272");
        fog=Hex("C5DDE9");fogStart=1100;fogEnd=9200;
    }else if(phase==2){
        sunDir=new Vector3(-.36f,.20f,.68f).normalized;lightForward=-sunDir;fillForward=new Vector3(.46f,-.14f,-.82f).normalized;waterDir=sunDir;
        sunColor=Hex("C2D5FF");sunIntensity=1.0f;shadowStrength=.58f;fillColor=Hex("708BD8");fillIntensity=.20f;
        ambSky=Hex("506892");ambEq=Hex("394C70");ambGr=Hex("1B263A");
        fog=Hex("2C405D");fogStart=500;fogEnd=5600;
    }else{
        sunDir=new Vector3(.62f,.155f,.72f).normalized;lightForward=new Vector3(-.65f,-.46f,-.66f).normalized;fillForward=new Vector3(.48f,-.18f,-.86f).normalized;waterDir=new Vector3(.65f,.37f,.66f).normalized;
        sunColor=Hex("FFD6AC");sunIntensity=1.20f;shadowStrength=.82f;fillColor=Hex("86B8FF");fillIntensity=.20f;
        ambSky=Hex("90B7E4");ambEq=Hex("7088B0");ambGr=Hex("41435B");
        fog=Hex("C9C9D7");fogStart=700;fogEnd=7800;
    }
    sunLight.transform.rotation=Quaternion.LookRotation(lightForward);
    sunLight.color=sunColor;sunLight.intensity=sunIntensity;sunLight.shadowStrength=shadowStrength;
    fillLight.transform.rotation=Quaternion.LookRotation(fillForward);
    fillLight.color=fillColor;fillLight.intensity=fillIntensity;
    RenderSettings.ambientSkyColor=ambSky;RenderSettings.ambientEquatorColor=ambEq;RenderSettings.ambientGroundColor=ambGr;
    RenderSettings.fogColor=fog;RenderSettings.fogStartDistance=fogStart;RenderSettings.fogEndDistance=fogEnd;
    skyMat.SetFloat("_Phase",phase);skyMat.SetVector("_SunDir",sunDir);
    oceanMat.SetFloat("_Phase",phase);oceanMat.SetVector("_SunDir",waterDir);
    foreach(var mm in paintsBySource.Values)if(mm){
        string nm=mm.name;
        if(nm=="PaintFFD37A"||nm=="PaintFFC166"||nm=="PaintE6F2EE")mm.SetColor("_EmissionColor",WindowEmission(nm,phase));
    }
    if(view){var chase=view.GetComponent<ChaseView>();if(chase)chase.dayPhase=phase;}
 }
 static Color WindowEmission(string name,int phase){
    Color c;ColorUtility.TryParseHtmlString("#"+name.Substring(5),out c);
    float k=(name=="PaintE6F2EE")?(phase==0?.008f:phase==1?.08f:.32f):(phase==0?.02f:phase==1?.28f:1.15f);
    return c*k;
 }
 void Scenery(){
    ApplyWorldMap();
    ApplyWorldTime();
    AnimateAircraftLights();
    if(page<=1)Flyby();
    foreach(var t in vanes)t.localEulerAngles=new Vector3(0,34+8*Mathf.Sin(Time.time*.9f+t.position.x),5*Mathf.Sin(Time.time*2.8f+t.position.z));
    if(page!=2)return;
    Exhaust();
    for(int i=0;i<TotalPilots;i++){
        Transform t=i==Me?transform:visual[i];if(t && type[i]>=0)Outfit(t,i);
    }
 }
}
