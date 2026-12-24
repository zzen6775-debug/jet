using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Linq;

public partial class Sortie {
 public GameObject coast;
 readonly Dictionary<string,MeshRenderer> art=new Dictionary<string,MeshRenderer>();
 readonly Dictionary<Material,Material> paintsBySource=new Dictionary<Material,Material>();
 readonly List<Transform> vanes=new List<Transform>();
 readonly Transform[] wheels=new Transform[6],flypast=new Transform[3];
 readonly TrailRenderer[,] vapour=new TrailRenderer[6,2];
 Material wake,fireGlow;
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
    fireGlow.color=new Color(1,.33f+.15f*g,.075f+.14f*g,g*.87f);
    foreach(var plume in plumes){
        plume.localScale=Vector3.one*(2.4f+2.7f*g);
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
        m.SetFloat("_Tile",name=="Paint7CB565"?.22f:.88f);
        m.SetFloat("_Glossiness",.09f);
        if(name=="Paint7CB565")m.color=Hex("70AA62");
        if(name=="Paint35495A")m.color=Hex("29394B");
        if(name=="Paint789399")m.color=Hex("657F88");
    }else{
        if(name.Length==7 && name[0]=='V')m.color=Hex(name.Substring(1));
        bool glass=name=="Glass"||name=="Sky"||name=="V44F3D2";
        bool glow=name=="Hot"||name=="Fire"||name=="VFFF493"||name=="VFFB62C";
        m.SetFloat("_Glossiness",glass?.81f:glow?.17f:.31f);
        m.SetFloat("_Metallic",glass?.24f:.06f);
        if(glass || glow){
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",m.color*(glass?.34f:.46f));
        }
    }
    paintsBySource[src]=m;
    return m;
 }
 Transform Kit(string key,Transform parent,Vector3 at){
    var t=new GameObject(key).transform;t.SetParent(parent,false);t.localPosition=at;
    t.localScale=new Vector3(artFlip,1,1);
    var src=art[key];t.gameObject.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
    t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials.Select(Finish).ToArray();
    return t;
 }
 void WorldArt(){
    view=Camera.main;originalFov=view.fieldOfView;
    view.allowMSAA=true;QualitySettings.antiAliasing=4;
    QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowDistance=225;
    QualitySettings.shadowResolution=ShadowResolution.High;QualitySettings.shadowCascades=4;
    foreach(var l in FindObjectsOfType<Light>())if(l.type==LightType.Directional){
        l.transform.rotation=Quaternion.LookRotation(new Vector3(-.65f,-.52f,-.66f));
        l.intensity=1.38f;l.color=Hex("FFE3C3");l.shadows=LightShadows.Soft;
        l.shadowStrength=.8f;l.shadowBias=.028f;l.shadowNormalBias=.22f;
    }
    RenderSettings.ambientMode=AmbientMode.Trilight;
    RenderSettings.ambientSkyColor=Hex("C0E0FF");RenderSettings.ambientEquatorColor=Hex("96ABC6");
    RenderSettings.ambientGroundColor=Hex("818094");RenderSettings.fogColor=Hex("C4E6F1");
    RenderSettings.fogStartDistance=650;RenderSettings.fogEndDistance=8300;
    view.clearFlags=CameraClearFlags.Skybox;
    RenderSettings.skybox=new Material(Resources.Load<Shader>("Daybreak"));
    GameObject.Find("Lagoon").GetComponent<Renderer>().sharedMaterial=new Material(Resources.Load<Shader>("Tide"));
    foreach(var m in coast.GetComponentsInChildren<MeshRenderer>())art[m.name]=m;
    artFlip=Mathf.Sign(art["Compass"].GetComponent<MeshFilter>().sharedMesh.bounds.center.x);
    foreach(var t in FindObjectsOfType<MeshRenderer>()){
        if(t.name.StartsWith("Tree")){t.shadowCastingMode=ShadowCastingMode.On;continue;}
        if(t.sharedMaterial && t.sharedMaterial.name.StartsWith("Paint"))
            t.sharedMaterials=t.sharedMaterials.Select(Finish).ToArray();
    }
    Kit("Pack",crew.Body,Vector3.zero);
    Kit("Pack",crew.pilotArt,Vector3.zero);
    foreach(var t in FindObjectsOfType<Transform>().Where(o=>o.name=="Depot")){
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
        concrete.name="Field";
        for(int k=-1;k<=1;k+=2){
            var p=mid+new Vector3(-41,.235f,22*k);
            Kit("Tug",null,p).localEulerAngles=new Vector3(0,90+17*k,0);
            var pole=mid+new Vector3(main?46:35,0,k*(main?560:305));
            Kit("Mast",null,pole);
            vanes.Add(Kit("Sock",null,pole+Vector3.up*10.25f));
        }
    }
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
 void Polish(Transform root){
    foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){
        if(r.name.StartsWith("Nozzle"))continue;
        r.sharedMaterials=r.sharedMaterials.Select(Finish).ToArray();
    }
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
        tr.emitting=t.y>55 && (own?!jet.Crashed && (jet.Boosting||Mathf.Abs(Mathf.DeltaAngle(0,ship.eulerAngles.z))>32):!a.dead && !a.ground);
    }
 }
 void Flyby(){
    float time=Time.timeSinceLevelLoad;
    view.fieldOfView=44;
    float beat=Mathf.Sin(time*.24f);
    view.transform.SetPositionAndRotation(new Vector3(-1040+400*Mathf.Sin(time*.045f),530+45*beat,-1620+400*Mathf.Sin(time*.063f)),Quaternion.Euler(11+beat,21+beat*4,0));
    for(int i=0;i<3;i++){
        float wobble=Mathf.Sin(time*.62f+i*2);
        var anchor=i==0?new Vector3(5.65f,-.47f,24.8f):i==1?new Vector3(-10,17,72):new Vector3(8,24,97);
        anchor.y+=wobble*(i==0?.21f:1.6f);
        anchor.x*=Mathf.Max(.78f,view.aspect/1.7778f);
        var f=flypast[i];
        f.SetPositionAndRotation(view.transform.TransformPoint(anchor),view.transform.rotation*Quaternion.Euler(17+1.8f*wobble,-128+beat*4,18+wobble*5));
    }
 }
 void Scenery(){
    if(page<=1)Flyby();
    foreach(var t in vanes)t.localEulerAngles=new Vector3(0,34+8*Mathf.Sin(Time.time*.9f+t.position.x),5*Mathf.Sin(Time.time*2.8f+t.position.z));
    if(page!=2)return;
    Exhaust();
    for(int i=0;i<6;i++){
        Transform t=i==Me?transform:visual[i];if(t && type[i]>=0)Outfit(t,i);
    }
 }
}
