using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.Collections.Generic;

public static class FlightTestBuilder
{
    const string path="Assets/Scenes/FlightTest.unity";
    static Dictionary<string,Material> paints=new Dictionary<string,Material>();
    static GameObject Box(string name,Vector3 pos,Vector3 size,string hex,bool solid=true)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=name;obj.transform.position=pos;obj.transform.localScale=size;obj.isStatic=true;
        if(!paints.TryGetValue(hex,out var m)){
            string p="Assets/Flight/"+hex+".mat";
            m=AssetDatabase.LoadAssetAtPath<Material>(p);
            if(!m){
                m=new Material(Shader.Find("Standard"));
                ColorUtility.TryParseHtmlString("#"+hex,out var color); m.color=color;
                m.SetFloat("_Glossiness",0);AssetDatabase.CreateAsset(m,p);
            }
            paints[hex]=m;
        }
        obj.GetComponent<Renderer>().sharedMaterial=m;
        if(!solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }
    static void Island(int x,int z,int r,int n)
    {
        for(int i=0;i<n;i++){
            float a=r*(1-.12f*i);
            Box("Terrace",new Vector3(x+i*12,i*24-12,z-i*9),new Vector3(a,34,a*.82f),
                i==0?"E9CB89":i==1?"82B95E":i<4?"459864":"2C7763");
        }
    }
    public static void Create()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=550;RenderSettings.fogEndDistance=4600;
        RenderSettings.fogColor=new Color(.72f,.86f,.95f);
        var sun=Object.FindObjectOfType<Light>();sun.transform.rotation=Quaternion.Euler(48,-32,0);sun.intensity=1.25f;
        Box("Ocean",new Vector3(0,-5,0),new Vector3(60000,10,60000),"168BB0",false);
        Island(-740,650,620,6);Island(920,340,760,5);Island(410,1670,640,4);
        Island(-1040,-1150,550,4);Island(1290,-1410,680,6);
        Island(-180,2770,1040,7);Island(-1580,1850,810,5);
        Box("Beach",new Vector3(0,0,0),new Vector3(400,8,1070),"E9CB89");
        Box("Field",new Vector3(0,4,0),new Vector3(340,8,1010),"70AC59");
        Box("Runway",new Vector3(0,8,0),new Vector3(58,1,940),"374654");
        for(int i=-10;i<=10;i++) Box("Line",new Vector3(0,8.6f,i*40),new Vector3(2,.2f,21),"FFFFFF",false);
        foreach(int side in new[]{-1,1}){
            Box("Edge",new Vector3(side*27,8.6f,0),new Vector3(1,.2f,930),"FFFFFF",false);
            for(int i=-3;i<=3;i++)Box("Threshold",new Vector3(i*6,8.6f,side*439),new Vector3(3,.2f,30),"FFFFFF",false);
        }
        for(int i=0;i<4;i++){
            Box("Hangar",new Vector3(-101,18,90*i-110),new Vector3(61,24,60),"CBD9DE");
            Box("Roof",new Vector3(-101,31,90*i-110),new Vector3(64,3,63),"26688F");
        }
        for(int i=0;i<7;i++)Box("Tower",new Vector3(-92,12+i*8,-212),new Vector3(15,8,15),i%2==0?"E14C32":"FFFFFF");
        Box("Cab",new Vector3(-92,69,-212),new Vector3(26,10,26),"203B51");
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Aircraft/Jet01.prefab"));
        var j=go.AddComponent<JetFlight>();j.Restart();
        var camera=Camera.main;camera.farClipPlane=6000;camera.fieldOfView=60;
        camera.transform.SetPositionAndRotation(go.transform.position+new Vector3(0,7,-25),Quaternion.identity);
        camera.gameObject.AddComponent<ChaseView>().jet=j;
        EditorSceneManager.SaveScene(scene,path);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        AssetDatabase.SaveAssets();
        VerifyAndBuild();
    }
    public static void VerifyAndBuild()
    {
        EditorSceneManager.OpenScene(path);
        var j=Object.FindObjectOfType<JetFlight>();
        var go=j.gameObject;
        j.Restart();
        Physics.SyncTransforms();
        void Run(int steps,float nose=0,float steer=0,bool boost=false,bool brake=false){
            for(int i=0;i<steps;i++)j.Step(.02f,nose,steer,boost,brake);
        }
        void Check(bool result,string name){
            if(!result)throw new System.Exception("Failed "+name);
            Debug.Log("PASS "+name);
        }
        Run(10,1,1);float startAngle=Vector3.Angle(Vector3.forward,go.transform.forward);
        Run(40,1,1);float p=go.transform.eulerAngles.x,y=go.transform.eulerAngles.y;
        Run(10,1,1);
        float pitchSpeed=Mathf.DeltaAngle(p,go.transform.eulerAngles.x)*5;
        float yawSpeed=Mathf.DeltaAngle(y,go.transform.eulerAngles.y)*5;
        Check(startAngle<1.1f && Mathf.Abs(pitchSpeed-24.67f)<.15f && Mathf.Abs(yawSpeed-21.33f)<.15f,"progressive controls");
        j.Restart();
        Run(500);Check(!j.Crashed && Mathf.Abs(j.Fuel-.96667f)<.001f && Mathf.Abs(go.transform.position.z+50)<1,"cruise");
        Run(100,0,1,true);Check(j.Speed>110 && go.transform.forward.x>.5f,"boost turn");
        j.Restart();Run(100,-1);Check(j.Speed<100 && go.transform.position.y>260,"climb");
        j.Restart();Run(100,1);Check(j.Speed>100 && go.transform.position.y<200,"dive");
        Run(300,1);Check(j.Crashed,"impact");
        j.Restart();Run(160,0,0,false,true);
        Check(j.Speed<48 && go.transform.position.y<230 && Mathf.Abs(go.transform.forward.y)<.001f,"low speed sink without nose override");
        Run(48,-1,1,false,true);
        float oldYaw=go.transform.eulerAngles.y,oldPitch=go.transform.eulerAngles.x;
        float scale=j.Speed*3.6f/270f;
        Run(1,-1,1,false,true);
        float slowYaw=Mathf.DeltaAngle(oldYaw,go.transform.eulerAngles.y)*50;
        float slowPitch=Mathf.DeltaAngle(go.transform.eulerAngles.x,oldPitch)*50;
        Debug.Log($"CONTROL speed fraction={scale} yaw={slowYaw} pitch={slowPitch}");
        Check(scale>0 && scale<1 && Mathf.Abs(slowYaw-scale*21.3333f)<.04f && Mathf.Abs(slowPitch-scale*24.6667f)<.04f,"proportional yaw and pitch");
        Run(230,0,0,true);
        Check(!j.Crashed && j.ControlScale==1 && go.transform.forward.y>0,"continuous control recovery");
        j.Restart();Run(400,0,1,true);Check(j.ControlScale==1 && j.Speed>120,"control cap");
        Check(Resources.Load<Shader>("SpeedBlur")!=null,"blur asset");
        j.Restart();Run(15050);Check(j.Fuel==0 && !j.Crashed && j.Speed<100,"fuel");
        j.Restart();Check(!j.Crashed && j.Fuel==1,"reset");
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        string output=System.Environment.GetEnvironmentVariable("JET_BUILD_PATH") ?? "Builds/FlightTest/jet.exe";
        var report=BuildPipeline.BuildPlayer(new[]{path},output,BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("JET_BUILD "+report.summary.result);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
    }
}




