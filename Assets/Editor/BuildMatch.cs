using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
public static class BuildMatch {
 public static void Build(){
    for(int b=0;b<4;b++){
        int sum=0;for(int i=1;i<=10;i++)sum+=Sortie.Odds(b,3,7,i);
        if(sum!=10)throw new System.Exception("odds");
    }
    var w=new Sortie.World();
    foreach(int t in new[]{59,60,119,120,209,210}){
        w.time=t;Sortie.OrbClock(w,0,Vector3.one);
        if((w.balls[0]!=Vector3.zero)!=(t==60||t==119||t==210))throw new System.Exception("clock");
    }
    Debug.Log("TEST wheel and orb clock passed");
    if(Sortie.Duration!=1200)throw new System.Exception("match length");
    foreach(int x in new[]{-1,0,1})foreach(int z in new[]{-1,0,1}){
        if(x==0&&z==0)continue;
        var p=new Vector3(x*6000,800,7000+z*10000);
        if(!Airspace.Limit(ref p,out float yaw)||Airspace.Margin(p)<0 ||
           Airspace.Margin(p+Quaternion.Euler(0,yaw,0)*Vector3.forward*50)<30)throw new System.Exception("wall");
    }
    var dummy=new GameObject("flight checks");
    var flight=dummy.AddComponent<JetFlight>();
    flight.Restart();dummy.transform.position=new Vector3(0,300,16499);
    for(int j=0;j<110;j++){
        flight.Step(.02f,0,1,true,false);
        if(Airspace.Margin(dummy.transform.position)<0)throw new System.Exception("outside");
    }
    if(flight.TurningBack||dummy.transform.forward.z>-.8f||dummy.transform.position.z>16450)throw new System.Exception("turn");
    flight.Restart();dummy.transform.position=new Vector3(0,Airspace.Ceiling,7000);
    for(int j=0;j<180;j++)flight.Step(.02f,-1,0,true,false);
    if(!flight.PowerCut||flight.Boosting||flight.Fuel<1||dummy.transform.position.y>1770)throw new System.Exception("cut");
    for(int j=0;j<400 && flight.PowerCut;j++)flight.Step(.02f,-1,0,true,false);
    if(flight.PowerCut||!flight.Boosting||dummy.transform.position.y>Airspace.RestartHeight)throw new System.Exception("recovery");
    Object.DestroyImmediate(dummy);
    Debug.Log("TEST 20 min, 4 walls, 4 corners, forced return, engine cut, recovery passed");
    string path="Assets/Scenes/Sortie.unity";
    var scene=EditorSceneManager.OpenScene("Assets/Scenes/Fleet.unity");
    Object.FindObjectOfType<JetFlight>().gameObject.AddComponent<Sortie>().coast=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Islands/Coast.fbx");
    if(!EditorSceneManager.SaveScene(scene,path,true))throw new System.Exception("scene");
    EditorSceneManager.OpenScene(path);
    EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
    bool qa=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-qaMatch")>=0;
    var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
        scenes=new[]{path},locationPathName=qa?"Builds/SortieQA/jet.exe":"Builds/Sortie/jet.exe",
        target=BuildTarget.StandaloneWindows64,options=BuildOptions.None,
        extraScriptingDefines=qa?new[]{"JET_QA"}:new string[0]
    });
    if(r.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
 }
}
