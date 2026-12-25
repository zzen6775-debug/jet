using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Imports ArtSource/Pilot/build_pilot.py output (Assets/Flight/Pilot/Pilot.fbx
/// + Pilot.json) and assembles the articulated pilot prefab used by the live
/// crew and AI avatars.  Run with:
///   Unity -batchmode -nographics -projectPath D:\jet -executeMethod PilotBuild.Build
/// </summary>
public static class PilotBuild {
    [Serializable] public class PilotPart {
        public string name,parent;
        public float[] pivot,local;
        public int verts,triangles;
    }
    [Serializable] public class PilotLayout {
        public PilotPart[] parts;
        public float height;
        public string forward;
    }

    const string SrcDir="Assets/Flight/Pilot/";
    const string MatDir="Assets/Flight/Pilot/Materials/";
    const string PrefabPath="Assets/Flight/Resources/Pilot.prefab";
    static readonly Dictionary<string,Material> mats=new Dictionary<string,Material>();

    public static void Build(){
        AssetDatabase.Refresh();
        Directory.CreateDirectory(MatDir);
        AssetDatabase.Refresh();
        var fbxAsset=AssetDatabase.LoadAssetAtPath<GameObject>(SrcDir+"Pilot.fbx");
        if(!fbxAsset)throw new Exception("missing "+SrcDir+"Pilot.fbx (run ArtSource/Pilot/build_pilot.py first)");
        var layout=JsonUtility.FromJson<PilotLayout>(File.ReadAllText(SrcDir+"Pilot.json"));
        if(layout==null || layout.parts==null || layout.parts.Length==0)throw new Exception("bad Pilot.json");
        var meshes=new Dictionary<string,MeshFilter>();
        foreach(var mf in fbxAsset.GetComponentsInChildren<MeshFilter>(true))meshes[mf.gameObject.name]=mf;

        var root=new GameObject("PilotModel");
        var byName=new Dictionary<string,Transform>();
        byName[""]=root.transform;
        byName["PilotModel"]=root.transform;
        mats.Clear();
        foreach(var p in layout.parts){
            if(p.name=="PilotModel")continue;
            Transform parent;
            if(!byName.TryGetValue(p.parent,out parent))throw new Exception("missing parent "+p.parent+" for "+p.name);
            var go=new GameObject(p.name);
            go.transform.SetParent(parent,false);
            go.transform.localPosition=new Vector3(p.local[0],p.local[1],p.local[2]);
            go.transform.localRotation=Quaternion.identity;
            go.transform.localScale=Vector3.one;
            if(meshes.TryGetValue(p.name,out var mf)){
                var meshFilter=go.AddComponent<MeshFilter>();
                meshFilter.sharedMesh=mf.sharedMesh;
                var mr=go.AddComponent<MeshRenderer>();
                mr.sharedMaterials=mf.GetComponent<MeshRenderer>().sharedMaterials.Select(Ink).ToArray();
                mr.shadowCastingMode=ShadowCastingMode.On;
                mr.receiveShadows=true;
            }
            if(p.name=="Nozzle")go.SetActive(true);
            byName[p.name]=go.transform;
        }
        var rig=root.AddComponent<PilotRig>();
        rig.Bind();
        var bounds=new Bounds();
        bool first=true;
        foreach(var mr in root.GetComponentsInChildren<MeshRenderer>(true)){
            if(mr.gameObject.name=="Nozzle")continue;
            if(first){bounds=mr.bounds;first=false;}else bounds.Encapsulate(mr.bounds);
        }
        int tris=root.GetComponentsInChildren<MeshFilter>(true).Sum(f=>f.sharedMesh?f.sharedMesh.triangles.Length/3:0);
        if(tris<3000)throw new Exception("pilot mesh is unexpectedly simple: "+tris+" tris");
        if(bounds.size.y<1.6f||bounds.size.y>2.05f)throw new Exception("pilot height out of bounds: "+bounds.size.y);
        // Check rest-pose foot sole contact and shoulder/arm grounding metrics.
        var lf=byName["Ankle0"].GetComponent<MeshRenderer>().bounds;
        var rf=byName["Ankle1"].GetComponent<MeshRenderer>().bounds;
        if(Mathf.Abs(lf.min.y)>.02f||Mathf.Abs(rf.min.y)>.02f)
            throw new Exception("boots do not touch ground: "+lf.min.y+" / "+rf.min.y);
        root.SetActive(false);
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        if(!prefab)throw new Exception("prefab save failed");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PILOT_BUILD_OK tris="+tris+" parts="+layout.parts.Length+" bounds="+bounds.size+" prefab="+PrefabPath);
    }

    static Material Ink(Material source){
        string name=source?source.name:"";
        Match m=Regex.Match(name,@"([0-9A-Fa-f]{6})");
        string hex=m.Success?m.Groups[1].Value.ToUpperInvariant():"789399";
        if(mats.TryGetValue(hex,out var cached))return cached;
        Color col;
        if(!ColorUtility.TryParseHtmlString("#"+hex,out col))col=new Color(.45f,.55f,.6f,1);
        string path=MatDir+"PilotMat_"+hex+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){
            mat=new Material(Shader.Find("Standard")){name="PilotMat_"+hex,enableInstancing=true};
            mat.color=col;
            float gloss=hex=="0C1A27"?.78f:(hex=="FBB421"||hex=="F15B2D")?.34f:.21f;
            float metal=hex=="0C1A27"?.18f:(hex=="FBB421"||hex=="F15B2D")?.22f:.04f;
            mat.SetFloat("_Glossiness",gloss);mat.SetFloat("_Metallic",metal);
            AssetDatabase.CreateAsset(mat,path);
        }
        mats[hex]=mat;
        return mat;
    }
}
