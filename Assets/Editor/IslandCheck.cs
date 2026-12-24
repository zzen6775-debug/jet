using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using UnityEditor.Build.Reporting;
public static class IslandCheck {
    static void Ok(bool pass,string tag){
        if(!pass)throw new System.Exception(tag);
        Debug.Log("TEST "+tag);
    }
    public static void All(){IslandBuild.Create();Preview();Build();}
    public static void Preview(){
        EditorSceneManager.OpenScene(IslandBuild.Scene);
        ShaderUtil.allowAsyncCompilation=false;
        var jet=Object.FindObjectOfType<JetFlight>();var w=jet.GetComponent<JetWeapons>();var crew=jet.GetComponent<GroundCrew>();
        jet.Restart();w.Setup();crew.Setup();crew.GroundTest();Physics.SyncTransforms();
        var camera=Camera.main;camera.aspect=16f/9;
        var rt=RenderTexture.GetTemporary(1120,630,24);
        var image=new Texture2D(1120,630,TextureFormat.RGB24,false);
        camera.targetTexture=rt;
        void Capture(string name){
            Physics.SyncTransforms();camera.Render();RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,1120,630),0,0);image.Apply();
            System.IO.File.WriteAllBytes("D:/Apps/FlightSetup/"+name+".png",image.EncodeToPNG());
        }
        void Shot(string name,Vector3 pos,Vector3 point){
            camera.transform.position=pos;camera.transform.LookAt(point);Capture(name);
        }
        Shot("island",new Vector3(1150,1600,-2080),new Vector3(0,0,80));
        Shot("airbase",new Vector3(115,125,-207),new Vector3(-34,0,-24));
        Shot("lagoon",new Vector3(-1400,460,6560),new Vector3(-1000,30,7460));
        crew.Exit();Physics.SyncTransforms();crew.View(camera.transform);Capture("station");
        for(int i=0;i<89;i++)crew.Walk(Vector2.up,true,.02f);
        crew.Interact(true,true,false,.02f);
        for(int i=0;i<118;i++)crew.Walk(Vector2.down,true,.02f);
        crew.Interact(false,true,false,.5f);
        Debug.Log("TEST refuel "+crew.Position+" "+crew.Hint+" "+crew.Fueling);
        Shot("connection",new Vector3(24,11,-3.8f),new Vector3(21.5f,9.8f,-.3f));
        Shot("depot",new Vector3(-26,4+8,-15),new Vector3(-50,11,0));
        camera.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
    }
    public static void Build(){
        EditorSceneManager.OpenScene(IslandBuild.Scene);
        var jet=Object.FindObjectOfType<JetFlight>();var w=jet.GetComponent<JetWeapons>();var crew=jet.GetComponent<GroundCrew>();
        jet.Restart();w.Setup();crew.Setup();Physics.SyncTransforms();
        Ok(GameObject.Find("Island 9") && GameObject.FindObjectsOfType<Transform>().Count(t=>t.name=="Pump")==14 && crew.armories.Length==3,"ten islands and stations");
        crew.GroundTest();Physics.SyncTransforms();
        Ok(crew.Exit(),"exit");var pos=crew.Position;
        for(int i=0;i<89;i++)crew.Walk(Vector2.up,true,.02f);
        crew.Interact(true,true,false,.02f);
        Ok(crew.Carrying,"fuel pickup");
        for(int i=0;i<89;i++)crew.Walk(Vector2.down,true,.02f);
        crew.Interact(false,true,false,2);
        Ok(!crew.AtPort && !crew.Fueling && jet.Fuel==.35f,"no remote refuel");
        for(int i=0;i<29;i++)crew.Walk(Vector2.down,true,.02f);
        crew.Interact(false,true,false,3);
        Ok(crew.AtPort && crew.Fueling && jet.Fuel>.59f && jet.Fuel<.61f,"skin contact transfer");
        crew.Interact(false,false,true,0);
        Ok(crew.TryBoard(),"board");
        jet.Restart();w.ResetRange();w.DropFlares();
        crew.GroundTest();Physics.SyncTransforms();w.Service(3,true);
        Ok(!w.Full,"no cockpit rearm");
        Physics.SyncTransforms();crew.Exit();
        crew.Interact(false,true,false,3);Ok(!w.Full,"no remote rearm");
        for(int i=0;i<27;i++)crew.Walk(Vector2.left,true,.02f);
        for(int i=0;i<504;i++)crew.Walk(Vector2.down,true,.02f);
        Debug.Log("TEST depot walk "+crew.Position+" "+crew.Hint);
        crew.Interact(false,true,false,2.1f);
        Ok(crew.AtDepot && w.Full,"depot only refill");
        crew.GroundTest();Physics.SyncTransforms();
        var tree=GameObject.FindObjectsOfType<CapsuleCollider>().First(t=>t.name.StartsWith("Tree") && t.transform.position.z<1000);
        for(int i=0;i<60;i++)jet.Step(.02f,0,0,true,false);
        jet.transform.position=tree.transform.position+Vector3.up*1.65f;
        jet.Step(.02f,0,0,true,false);float hp=jet.Health;
        Ok(!tree.gameObject.activeSelf && hp<100 && hp>0,"tree damage");
        jet.Step(.02f,0,0,false,true);Ok(jet.Health==hp && jet.TreeDamage(80)>jet.TreeDamage(30),"speed damage and no repeat");
        crew.GroundTest();Physics.SyncTransforms();
        for(int i=0;i<225;i++)jet.Step(.02f,-1,0,true,false);
        Ok(!jet.Grounded && !jet.Crashed,"takeoff");
        EditorSceneManager.OpenScene(IslandBuild.Scene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(IslandBuild.Scene,true)};
        var r=BuildPipeline.BuildPlayer(new[]{IslandBuild.Scene},"Builds/Archipelago/jet.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        Ok(r.summary.result==BuildResult.Succeeded,"Windows build");
    }
}


