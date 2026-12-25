using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the Mountain and City theatre prefabs from Blender-authored FBX
/// libraries (ArtSource/NewMaps/build_maps.py) plus the shared island airport kit.
/// The prefabs stay inactive until Sortie.ApplyWorldMap() selects them.
/// </summary>
public static class NewMapBuild {
    [Serializable] class Item { public string name; public float x,y,z,s; }
    [Serializable] class Layout { public Item[] items; }
    const string Dir="Assets/Islands/";
    const string PrefabDir="Assets/Flight/Resources/Maps/";
    static Dictionary<string,MeshRenderer> arch,local;
    static readonly Dictionary<Material,Material> inks=new Dictionary<Material,Material>();
    static float flip;

    public static void BuildAll(){
        AssetDatabase.Refresh();
        Directory.CreateDirectory(PrefabDir);
        AssetDatabase.Refresh();
        var a=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Archipelago.fbx");
        if(!a)throw new Exception("missing Archipelago.fbx");
        arch=a.GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r=>r.name);
        var axis=arch["Axis"].GetComponent<MeshFilter>().sharedMesh.bounds.center;
        flip=Mathf.Sign(axis.x);
        Debug.Log("NEWMAP axis "+axis+" flip "+flip);
        Build("Mountain");
        Build("City");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("NEW_MAP_BUILD_OK");
    }

    static void Build(string map){
        inks.Clear();
        local=new Dictionary<string,MeshRenderer>();
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+map+".fbx");
        if(!asset)throw new Exception("missing "+map+".fbx");
        foreach(var r in asset.GetComponentsInChildren<MeshRenderer>(true))local[r.name]=r;
        var layout=JsonUtility.FromJson<Layout>(File.ReadAllText(Dir+map+".json"));
        var root=new GameObject("Map_"+map);
        var fields=new List<GameObject>();
        foreach(var it in layout.items){
            MeshRenderer template;
            if(it.name=="StripBlue"||it.name=="StripRed")template=arch["Strip2"];
            else if(it.name.StartsWith("Tree")||it.name=="Depot"||it.name=="Pump"||
                    it.name.StartsWith("Hangar")||it.name.StartsWith("Tower"))template=arch[it.name];
            else if(local.TryGetValue(it.name,out var lr))template=lr;
            else if(arch.TryGetValue(it.name,out var ar))template=ar;
            else throw new Exception("map "+map+" has unknown item "+it.name);
            var o=new GameObject(it.name);
            o.transform.SetParent(root.transform,false);
            o.transform.localPosition=new Vector3(it.x,it.y,it.z);
            o.transform.localScale=new Vector3(flip*it.s,it.s,it.s);
            o.AddComponent<MeshFilter>().sharedMesh=template.GetComponent<MeshFilter>().sharedMesh;
            var mr=o.AddComponent<MeshRenderer>();
            mr.sharedMaterials=template.sharedMaterials.Select(Ink).ToArray();
            if(it.name=="MountainTerrain"||it.name=="CityGround")mr.shadowCastingMode=ShadowCastingMode.Off;
            if(it.name.StartsWith("Tree")){
                o.layer=2;
                var c=o.AddComponent<CapsuleCollider>();
                c.center=Vector3.up*6;c.radius=1.65f;c.height=12;
                mr.shadowCastingMode=ShadowCastingMode.Off;
            }else if(it.name=="StripBlue"||it.name=="StripRed"){
                Box(root.transform,it.name=="StripBlue"?"Runway":"HostileRunway",
                    new Vector3(it.x,it.y+8.25f,it.z),new Vector3(60,.5f,1500));
            }else if(it.name=="Pump"){
                Box(o.transform,"Fuel cabinet",new Vector3(0,1.5f,0),new Vector3(1.65f,3,2.3f));
                Box(o.transform,"Canopy",new Vector3(flip,6,0),new Vector3(13,1.3f,14));
                Box(o.transform,"Tank",new Vector3(flip*11,2.5f,0),new Vector3(6,5,11));
                foreach(int sign in new[]{-1,1})Box(o.transform,"Pillar",new Vector3(flip*3,2.7f,sign*5),new Vector3(.9f,5.4f,.9f));
            }else if(it.name=="Depot"){
                Box(o.transform,"Warehouse",new Vector3(-flip*10,4,0),new Vector3(21,8,26));
            }else if(it.name.StartsWith("Hangar")||it.name.StartsWith("Tower")||
                     it.name=="Outpost"||it.name=="SummitTower"||it.name=="AlpineStation"||it.name=="Chalet"){
                var b=o.GetComponent<MeshFilter>().sharedMesh.bounds;
                var c=o.AddComponent<BoxCollider>();c.center=b.center;c.size=b.size;
            }
            if(it.name=="MountainTerrain"||it.name=="CityGround")fields.Add(o);
        }
        foreach(var o in fields){
            var ground=new GameObject("Field");
            ground.transform.SetParent(o.transform,false);
            var col=ground.AddComponent<MeshCollider>();
            col.sharedMesh=o.GetComponent<MeshFilter>().sharedMesh;
        }
        var buildings=root.transform.Find("CityBuildings");
        if(buildings){
            var col=buildings.gameObject.AddComponent<MeshCollider>();
            col.sharedMesh=buildings.GetComponent<MeshFilter>().sharedMesh;
        }
        Directory.CreateDirectory(PrefabDir);
        string path=PrefabDir+map+".prefab";
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
        UnityEngine.Object.DestroyImmediate(root);
        if(!prefab)throw new Exception("prefab save failed "+path);
        Debug.Log("NEWMAP "+map+" items="+layout.items.Length+" prefab="+path);
    }

    static Material Ink(Material m){
        if(inks.TryGetValue(m,out var found))return found;
        string key=m.name;
        if(key.StartsWith("Paint"))key=key.Substring(5);
        string path=Dir+"Paint"+key+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){
            mat=new Material(m){name="Paint"+key,enableInstancing=true};
            AssetDatabase.CreateAsset(mat,path);
        }
        inks[m]=mat;
        return mat;
    }

    static BoxCollider Box(Transform parent,string name,Vector3 center,Vector3 size){
        var o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.localPosition=center;
        var c=o.AddComponent<BoxCollider>();c.size=size;return c;
    }
}
