using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;

public static class IslandBuild {
    [System.Serializable] class Item { public string name;public float x,y,z,s,w,d;public int id; }
    [System.Serializable] class Layout { public Item[] items,ground; }
    static Dictionary<string,MeshRenderer> models;
    static float flip;
    static Dictionary<Material,Material> inks=new Dictionary<Material,Material>();
    const string dir="Assets/Islands/";
    public const string Scene="Assets/Scenes/Archipelago.unity";
    static GameObject Model(string name,Transform parent,Vector3 pos,float scale=1){
        var r=models[name];var o=new GameObject(name);o.transform.SetParent(parent,false);
        o.transform.localPosition=pos;o.transform.localScale=new Vector3(flip*scale,scale,scale);
        o.AddComponent<MeshFilter>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;
        var mr=o.AddComponent<MeshRenderer>();mr.sharedMaterials=r.sharedMaterials.Select(m=>inks[m]).ToArray();
        return o;
    }
    static BoxCollider Box(Transform parent,string name,Vector3 center,Vector3 size){
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.localPosition=center;
        var c=obj.AddComponent<BoxCollider>();c.size=size;return c;
    }
    static void Water(){
        var o=new GameObject("Lagoon");var mesh=new Mesh();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        int n=420;var v=new Vector3[(n+1)*(n+1)];var tris=new int[n*n*6];int k=0;
        for(int x=0;x<=n;x++)for(int z=0;z<=n;z++){
            int i=x*(n+1)+z;v[i]=new Vector3((x-n/2)*65,0,7000+(z-n/2)*85);
            if(x<n && z<n){
                tris[k++]=i;tris[k++]=i+1;tris[k++]=i+n+1;
                tris[k++]=i+1;tris[k++]=i+n+2;tris[k++]=i+n+1;
            }
        }
        mesh.vertices=v;mesh.triangles=tris;mesh.RecalculateBounds();
        string file=dir+"Ocean.asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(file);
        if(old){EditorUtility.CopySerialized(mesh,old);mesh=old;}else AssetDatabase.CreateAsset(mesh,file);
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Lagoon.mat");
        if(!mat){mat=new Material(Shader.Find("Jet/Lagoon"));AssetDatabase.CreateAsset(mat,dir+"Lagoon.mat");}
        var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    public static void Create(){
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/FlightTest.unity");
        EditorSceneManager.SaveScene(scene,Scene);
        scene=EditorSceneManager.OpenScene(Scene);
        foreach(var o in scene.GetRootGameObjects())if(!o.GetComponent<JetFlight>() && !o.GetComponent<Light>() && !o.GetComponent<Camera>())Object.DestroyImmediate(o);
        var crew=Object.FindObjectOfType<GroundCrew>();
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Archipelago.fbx");
        models=asset.GetComponentsInChildren<MeshRenderer>().ToDictionary(r=>r.name);
        foreach(var m in models.Values.SelectMany(r=>r.sharedMaterials).Distinct()){
            var path=dir+"Paint"+m.name+".mat";
            var copy=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!copy){copy=new Material(m);copy.enableInstancing=true;copy.SetFloat("_Glossiness",.13f);AssetDatabase.CreateAsset(copy,path);}
            inks[m]=copy;
        }
        var axis=models["Axis"].GetComponent<MeshFilter>().sharedMesh.bounds.center;
        Debug.Log("AXIS "+axis+" material "+models["Pump"].sharedMaterial.name);
        flip=Mathf.Sign(axis.x);
        if(Mathf.Abs(axis.y-2)>.01f || Mathf.Abs(axis.z-5)>.01f)throw new System.Exception("axes");
        var layout=JsonUtility.FromJson<Layout>(System.IO.File.ReadAllText(dir+"world.json"));
        var islands=new List<Transform>();var pumps=new List<Transform>();var depots=new List<Transform>();
        foreach(var a in layout.items){
            if(a.name.StartsWith("Land"))islands.Add(new GameObject("Island "+islands.Count).transform);
            int id=islands.Count-1;
            var o=Model(a.name,islands[id],new Vector3(a.x,a.y,a.z),a.s);
            var t=o.transform;
            if(a.name.StartsWith("Tree")){
                o.layer=2;var c=o.AddComponent<CapsuleCollider>();c.center=Vector3.up*6;c.radius=1.65f;c.height=12;
                o.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            } else if(a.name.StartsWith("Strip")){
                Box(islands[id],id==1 || id==4 || id==5?"HostileRunway":"Runway",t.position+Vector3.up*8.25f,new Vector3(id<2?60:44,.5f,id<2?1500:820));
            } else if(a.name=="Pump"){
                if(id!=1 && id!=4 && id!=5)pumps.Add(t);
                Box(t,"Fuel cabinet",new Vector3(0,1.5f,0),new Vector3(1.65f,3,2.3f));
                Box(t,"Canopy",new Vector3(flip,6,0),new Vector3(13,1.3f,14));
                Box(t,"Tank",new Vector3(flip*11,2.5f,0),new Vector3(6,5,11));
                foreach(int sign in new[]{-1,1})Box(t,"Pillar",new Vector3(flip*3,2.7f,5*sign),new Vector3(.9f,5.4f,.9f));
            }else if(a.name=="Depot"){
                if(id==0 || id==2 || id==3)depots.Add(t);
                Box(t,"Warehouse",new Vector3(-flip*10,4,0),new Vector3(21,8,26));
            }else if(a.name.StartsWith("Hangar") || a.name.StartsWith("Tower")){
                var b=o.GetComponent<MeshFilter>().sharedMesh.bounds;
                var c=o.AddComponent<BoxCollider>();c.center=b.center;c.size=b.size;
            }
        }
        // Shared flat collision surface per island, using the same coastline as Blender.
        for(int id=0;id<10;id++){
            var v=new List<Vector3>();var tri=new List<int>();
            foreach(var a in layout.ground.Where(g=>g.id==id)){
                int i=v.Count;
                foreach(var p in new[]{new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)})
                    v.Add(new Vector3(a.x+p.x*a.w/2,8,a.z+p.y*a.d/2));
                tri.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            var m=new Mesh();m.vertices=v.ToArray();m.triangles=tri.ToArray();
            var path=dir+"Ground"+id+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old){EditorUtility.CopySerialized(m,old);m=old;}else AssetDatabase.CreateAsset(m,path);
            var ground=new GameObject("Field");ground.transform.SetParent(islands[id]);
            ground.AddComponent<MeshCollider>().sharedMesh=m;
        }
        crew.fuelStops=pumps.ToArray();crew.armories=depots.ToArray();
        var pilot=new GameObject("PilotArt");pilot.SetActive(false);
        Model("Aviator",pilot.transform,Vector3.zero);
        for(int i=0;i<2;i++){
            int s=2*i-1;
            Model("Boot",pilot.transform,new Vector3(s*.16f,.7f,0)).name="Boot"+i;
            Model("Arm",pilot.transform,new Vector3(s*.4f,1.31f,0)).name="Arm"+i;
        }
        Model("Nozzle",pilot.transform,Vector3.zero);
        crew.pilotArt=pilot.transform;
        Water();
        Camera.main.farClipPlane=10500;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=1400;RenderSettings.fogEndDistance=8200;
        RenderSettings.fogColor=new Color(.58f,.78f,.9f);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.8f,.86f,.96f);
        RenderSettings.ambientEquatorColor=new Color(.58f,.64f,.72f);
        RenderSettings.ambientGroundColor=new Color(.44f,.46f,.48f);
        foreach(var l in Object.FindObjectsOfType<Light>()){l.intensity=1.05f;l.shadowStrength=.6f;}
        Debug.Log("LAYOUT objects "+layout.items.Length+" friendly pumps "+pumps.Count+" depots "+depots.Count);
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
}

