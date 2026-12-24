using UnityEngine;
using UnityEditor.SceneManagement;
using System;
public static class WeaponCheck
{
    public static void Build(){
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/FlightTest.unity");
        var jet=UnityEngine.Object.FindObjectOfType<JetFlight>();
        var w=jet.GetComponent<JetWeapons>();
        if(!w){w=jet.gameObject.AddComponent<JetWeapons>();EditorSceneManager.SaveScene(scene);}
        var crew=jet.GetComponent<GroundCrew>();
        if(!crew){crew=jet.gameObject.AddComponent<GroundCrew>();EditorSceneManager.SaveScene(scene);}
        jet.Restart();w.Setup();Physics.SyncTransforms();
        void Check(bool pass,string test){if(!pass)throw new Exception("WEAPON "+test);Debug.Log("PASS "+test);}
        void Run(int n,bool gun=false){for(int i=0;i<n;i++){jet.Step(.02f,0,0,false,false);w.Tick(.02f,gun);}}
        void Hold(int n){for(int i=0;i<n;i++){Run(1);w.AimTest(.02f,true,false);}}
        void Release()=>w.AimTest(.02f,false,true);
        Check(w.Missiles==3 && w.Flares==5,"loadout "+w.Missiles);
        Hold(20);Release();Check(w.Missiles==3,"early release");
        Hold(65);Check(w.Lock>=1,"lock");
        jet.transform.rotation=Quaternion.Euler(0,90,0);Release();Check(w.Missiles==3,"lost lock");
        jet.Restart();w.ResetRange();Run(28,true);Run(40);Check(w.Kills==1,"gun kill");
        Hold(65);Release();Check(w.Missiles==2,"launch");Run(240);Check(w.Kills==2,"missile kill");
        jet.Restart();w.ResetRange();Hold(65);Release();Run(155);Check(w.Kills==1,"direct launch");
        w.ResetRange();Check(w.Kills==0 && w.Missiles==1 && w.Flares==5,"reset preserves ammo");
        void StartThreat(){
            jet.Restart();w.ResetRange();w.Practice();
        }
        void Defend(float steer,bool boost){
            for(int i=0;i<750 && w.Defense=="";i++){
                jet.Step(.02f,0,steer,boost,false);w.Tick(.02f,false);
            }
        }
        StartThreat();Defend(0,true);
        Check(w.Defense=="TRAINING HIT","boosted straight pursuit");
        StartThreat();Defend(1,true);
        Check(w.Defense=="EVADED","hard turn breaks pursuit");
        StartThreat();w.flareChance=0;w.DropFlares();w.DropFlares();
        Check(w.Flares==4 && w.Incoming,"flare cooldown and failed roll");
        Defend(0,false);Check(w.Defense=="TRAINING HIT","no reroll");
        StartThreat();w.flareChance=1;w.DropFlares();
        Check(w.Diverted && !w.Incoming,"actual flare target");
        Defend(0,false);Check(w.Defense=="FLARE HIT" || w.Defense=="EVADED","decoy escape");
        StartThreat();w.ResetRange();Check(!w.Incoming && w.Flares==3,"defense reset");
        jet.Restart();w.ResetRange();Hold(65);Release();Check(w.Missiles==0,"last missile");
        Hold(65);Release();Check(w.Missiles==0 && w.Lock==0,"empty rack");
        for(int n=0;n<5;n++){w.DropFlares();Run(36);}
        Check(w.Flares==0,"empty flares");
        w.Service(3,true);Check(!w.Full,"no midair refill");
        jet.Restart();w.ResetRange();Run(1250,true);
        Check(w.Missiles==0 && w.Flares==0,"unlimited gun independent of stores");
        jet.Restart();w.ResetRange();jet.transform.position=new Vector3(4,40,-410);
        jet.Step(.02f,0,0,false,true);Check(!jet.Grounded,"brake no auto landing");
        void Touch(float x,int brakeSteps,int diveSteps){
            jet.Restart();jet.transform.position=new Vector3(x,80,-410);
            for(int i=0;i<brakeSteps;i++)jet.Step(.02f,0,0,false,true);
            for(int i=0;i<diveSteps;i++)jet.Step(.02f,1,0,false,false);
            jet.transform.position=new Vector3(x,11,-300);
            for(int i=0;i<40 && !jet.Grounded && !jet.Crashed;i++)jet.Step(.02f,0,0,false,false);
            Debug.Log($"TOUCH HP={jet.Health} damage={jet.LandingLoss} speed={jet.Speed*3.6f}");
        }
        Check(jet.Damage(270,8)==0 && Mathf.Abs(jet.Damage(290,10)-15)<.01f,"combined landing formula");
        Touch(0,0,95);Check(jet.Crashed && jet.Health==0,"fatal landing");
        Touch(0,0,20);Check(jet.OnRunway && jet.Health<100 && jet.Health>0,"damaged touchdown");
        Touch(55,77,20);Check(jet.Grounded && !jet.OnRunway,"field touchdown");
        Touch(4,77,20);Check(jet.OnRunway && jet.Health==100 && !jet.Parked,"safe rolling touchdown");
        w.Service(3,true);Check(!w.Full,"cannot service while rolling");
        for(int i=0;i<220;i++)jet.Step(.02f,0,0,false,true);
        Check(jet.Parked && jet.Speed==0,"manual braking");
        w.Service(1,true);w.Service(.1f,false);Check(!w.Full && w.RearmProgress==0,"interrupted service");
        w.Service(2,true);Check(w.Full && w.Missiles==3 && w.Flares==5,"runway refill");
        for(int i=0;i<210;i++)jet.Step(.02f,0,0,true,false);
        Check(jet.Grounded && jet.LiftReady,"no automatic liftoff");
        for(int i=0;i<40;i++)jet.Step(.02f,-1,0,true,false);
        Check(!jet.Grounded && !jet.Crashed && jet.transform.position.y>13,"manual takeoff");
        crew.Setup();Physics.SyncTransforms();
        Check(!crew.Exit(),"no airborne exit");
        crew.GroundTest();Physics.SyncTransforms();
        Check(crew.Exit() && crew.NearJet,"parked exit");
        var parked=jet.transform.position;
        jet.Step(.5f,-1,0,true,false);
        Check(parked==jet.transform.position && jet.Fuel==.35f,"pilot away lock");
        for(int i=0;i<89;i++)crew.Walk(Vector2.up,true,.02f);
        Debug.Log("PILOT "+crew.Position+" "+crew.Hint);
        crew.Interact(true,true,false,.02f);
        Check(crew.Carrying && !crew.Fueling && crew.Stamina<100,"pump pickup");
        for(int i=0;i<89;i++)crew.Walk(Vector2.down,true,.02f);
        Debug.Log("PILOT "+crew.Position+" "+crew.Hint);
        crew.Interact(false,true,false,3);
        Check(crew.Fueling && jet.Fuel>.59f && jet.Fuel<.61f,"fuel transfer");
        Check(!crew.TryBoard(),"no boarding with nozzle");
        crew.Interact(false,true,false,9);crew.Interact(false,false,true,.02f);
        Check(!crew.Carrying && jet.Fuel==1,"full tank");
        Check(crew.TryBoard() && !jet.OnFoot,"board after refueling");
        for(int i=0;i<225;i++)jet.Step(.02f,-1,0,true,false);
        Check(!jet.Crashed && !jet.Grounded && jet.Speed>60,"post-service takeoff");
        UnityEngine.Object.DestroyImmediate(w);
        FlightTestBuilder.VerifyAndBuild();
    }
}







