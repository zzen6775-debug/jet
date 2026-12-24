using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.Linq;
public static class FleetBuild {
    const string scenePath="Assets/Scenes/Fleet.unity";
    static void Check(bool ok,string name){if(!ok)throw new System.Exception(name);Debug.Log("FLEET "+name);}
    public static void Build(){
        var scene=EditorSceneManager.OpenScene(IslandBuild.Scene);
        EditorSceneManager.SaveScene(scene,scenePath,true);
        scene=EditorSceneManager.OpenScene(scenePath);
        var jet=Object.FindObjectOfType<JetFlight>();
        if(PrefabUtility.IsPartOfPrefabInstance(jet.gameObject))
            PrefabUtility.UnpackPrefabInstance(jet.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        var w=jet.GetComponent<JetWeapons>();var crew=jet.GetComponent<GroundCrew>();
        var desk=jet.gameObject.AddComponent<FleetDesk>();
        desk.home=crew.armories.OrderBy(x=>x.position.sqrMagnitude).First();
        desk.airframes=new GameObject[5];desk.previews=new Texture2D[5];
        for(int i=0;i<5;i++){
            string id="Jet0"+(i+1);
            desk.previews[i]=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Fleet/"+id+".png");
            var art=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Aircraft/"+id+".fbx");
            Check(desk.previews[i] && art,id+" assets");
            desk.airframes[i]=art;
            if(i!=0){
                var root=new GameObject(id);
                var child=(GameObject)PrefabUtility.InstantiatePrefab(art);
                child.transform.SetParent(root.transform,false);
                PrefabUtility.SaveAsPrefabAsset(root,"Assets/Aircraft/"+id+".prefab");
                Object.DestroyImmediate(root);
            }
        }
        jet.transform.position=new Vector3(-16,10.15f,-3.7f);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        jet.Restart();w.Setup();crew.Setup();desk.Begin(false);Physics.SyncTransforms();
        Check(crew.Active && desk.Available && jet.Parked && !desk.Equip(1),"start and lock");
        Check(Vector3.Distance(crew.Position,desk.home.position)<4,"pilot at home");
        desk.Begin(true);
        for(int i=1;i<=5;i++){
            int index=i%5;
            Check(desk.Equip(index),"equip "+index);
            var meshes=jet.transform.GetChild(0).GetComponentsInChildren<MeshRenderer>();
            var b=meshes[0].bounds;foreach(var m in meshes)b.Encapsulate(m.bounds);
            var nose=meshes.First(m=>m.name.StartsWith("Cockpit")).bounds.center;
            var tail=meshes.First(m=>m.name.StartsWith("Nozzle")).bounds.center;
            Check(nose.z>tail.z && b.min.y>8.5f && b.size.z>13 && b.size.z<19,"dimensions "+b.size);
            Check(meshes.Count(m=>m.name.StartsWith("Missile") && m.enabled)==new int[]{0,0,3,5,3}[index] && jet.InitOutlets()>=2,"rails and exhaust");
        }
        int[] guns={100,200,300,-1,-1},missiles={0,0,3,5,-1};
        for(int i=0;i<5;i++){
            desk.ReturnHome();Check(desk.Equip(i) && w.Gun==guns[i] && w.Missiles==missiles[i] && w.Full,"initial loadout "+i);
            for(int n=0;n<190;n++)crew.Walk(Vector2.up,true,.02f);
            Check(!desk.Available && !desk.Equip((i+1)%5) && crew.TryBoard(),"board");
            for(int n=0;n<255;n++)jet.Step(.02f,-1,0,true,false);
            Check(!jet.Grounded && !jet.Crashed,"takeoff");
            var profile=JetSpec.Fleet[i];
            jet.Restart();jet.Step(.02f,0,0,false,false);
            float cruise=jet.Speed;
            jet.Step(.02f,0,0,true,false);float accel=(jet.Speed-cruise)*50;
            for(int n=0;n<2000;n++)jet.Step(.02f,0,0,true,false);
            float top=jet.Speed;
            jet.Restart();for(int n=0;n<55;n++)jet.Step(.02f,0,1,false,false);
            float a=jet.Heading.eulerAngles.y;jet.Step(.02f,0,1,false,false);
            float rate=Mathf.DeltaAngle(a,jet.Heading.eulerAngles.y)*50;
            Debug.Log($"PROFILE {i+1} cruise={cruise*3.6f:F0} boost={top*3.6f:F1} accel={accel:F2} turn={rate:F1}");
            Check(Mathf.Abs(cruise-profile.cruise)<.1f && Mathf.Abs(top-profile.boost)<.15f &&
                Mathf.Abs(accel-profile.accel)<.1f && Mathf.Abs(rate-profile.turn)<.1f,"flight performance");
            jet.Restart();w.ResetRange();
            for(int j=0;j<7;j++){
                for(int n=0;n<66;n++)w.AimTest(.02f,true,false);
                if(i<2)Check(w.Lock==0 && !w.Target,"lock disabled");
                w.AimTest(.02f,false,true);
                Check(w.Missiles==(i==4?-1:Mathf.Max(0,missiles[i]-j-1)),"launch count");
            }
            for(int n=0;n<1030;n++)w.Tick(.02f,true);
            Check(w.Gun==(i<3?0:-1) && w.Missiles==(i==4?-1:0),"depletion "+i);
            desk.ReturnHome();
            int score=w.Score;
            desk.Equip((i+1)%5);desk.Equip(i);
            Check(w.Gun==(i<3?0:-1) && w.Missiles==(i==4?-1:0) && w.Score==score,"swap retained");
            w.Service(2.1f,true);
            Check(w.Full && w.Gun==guns[i] && w.Missiles==missiles[i],"depot "+i);
        }        EditorSceneManager.OpenScene(scenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};

        EditorSceneManager.OpenScene(scenePath);
        var result=BuildPipeline.BuildPlayer(new[]{scenePath},"Builds/FlightBalance/jet.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        Check(result.summary.result==BuildResult.Succeeded,"Windows build");
    }
}


