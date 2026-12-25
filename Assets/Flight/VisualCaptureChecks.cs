#if JET_QA
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class Sortie {
    string VisualDir(){
        string d=System.Environment.GetEnvironmentVariable("JET_CAPTURE_DIR");
        if(string.IsNullOrEmpty(d))d=Path.Combine(Application.temporaryCachePath,"jet-visual");
        Directory.CreateDirectory(d);return d;
    }
    IEnumerator VisualShot(string name){
        yield return new WaitForEndOfFrame();
        string path=Path.Combine(VisualDir(),name+".png");
        ScreenCapture.CaptureScreenshot(path,1);
        yield return new WaitForSecondsRealtime(.28f);
        Debug.Log("VISUAL_SHOT "+path);
    }
    IEnumerator VisualCapture(){
        world.timeOfDay=1;world.map=0;
        yield return new WaitForSecondsRealtime(2.2f);
        yield return VisualShot("01-title");
        page=0;panel=3;yield return new WaitForSecondsRealtime(.45f);yield return VisualShot("02-settings");
        HideLogin();page=0;panel=0;page=1;yield return new WaitForSecondsRealtime(.8f);yield return VisualShot("03-lobby");
        guide=0;page=0;panel=3;yield return new WaitForSecondsRealtime(.35f);yield return VisualShot("03b-guide");
        guide=-1;HideLogin();page=1;panel=0;yield return new WaitForSecondsRealtime(.35f);
        Begin();yield return new WaitForSecondsRealtime(1.45f);yield return VisualShot("04-ground");
        panel=1;yield return new WaitForSecondsRealtime(.3f);yield return VisualShot("04b-workshop");
        panel=2;yield return new WaitForSecondsRealtime(.3f);yield return VisualShot("04c-wheel");
        panel=0;
        desk.Preview();yield return new WaitForSecondsRealtime(.4f);yield return VisualShot("05-hangar");desk.Close();
        w.Score=100000;
        for(int i=1;i<5;i++)desk.Equip(i);
        crew.FlyCheck();yield return null;
        jet.transform.position=WorldLayout.ScalePoint(new Vector3(40,420,1600));
        yield return new WaitForSecondsRealtime(.8f);yield return VisualShot("06-flight-jet05");
        int life=world.jets[Me].life;
        ApplyDamage(75,false,25,life,1,2,1,1);
        yield return VisualShot("39-damage-flash");
        yield return new WaitForSecondsRealtime(.7f);yield return VisualShot("07-flight-damaged");
        world.time=Duration-176f;
        yield return new WaitForSecondsRealtime(.25f);yield return VisualShot("08-final-three");
        End();yield return new WaitForSecondsRealtime(.45f);yield return VisualShot("09-results");
        Debug.Log("VISUAL_CAPTURE_DONE "+VisualDir());
        Application.Quit(0);
    }
    IEnumerator FlickerCapture(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.85f);
        crew.FlyCheck();yield return null;
        jet.transform.position=WorldLayout.ScalePoint(new Vector3(40,420,1600));
        yield return new WaitForSecondsRealtime(.8f);
        var cam=Camera.main;float oldNear=cam.nearClipPlane;
        Time.timeScale=0f;yield return null;yield return null;
        cam.nearClipPlane=.3f;yield return new WaitForSecondsRealtime(.15f);yield return VisualShot("fix-near03");
        cam.nearClipPlane=.8f;yield return new WaitForSecondsRealtime(.15f);yield return VisualShot("fix-near08");
        var meadowParts=FindObjectsOfType<MeshRenderer>().Where(r=>r.name.StartsWith("Meadow")).ToArray();
        // Re-enable the retired overlay to capture the original z-fighting for an A/B.
        foreach(var r in meadowParts)r.enabled=true;
        cam.nearClipPlane=.3f;yield return new WaitForSecondsRealtime(.15f);yield return VisualShot("legacy-near03");
        cam.nearClipPlane=.8f;yield return new WaitForSecondsRealtime(.15f);yield return VisualShot("legacy-near08");
        foreach(var r in meadowParts)r.enabled=false;
        cam.nearClipPlane=oldNear;Time.timeScale=1f;
        Debug.Log("FLICKER_CAPTURE_DONE");Application.Quit(0);
    }
    IEnumerator TimeCapture(){
        int oldTime=PlayerPrefs.GetInt("JET_TimeOfDay",1);
        yield return new WaitForSecondsRealtime(.80f);
        string[] names={"day","dusk","night"};
        for(int i=0;i<3;i++){
            world.timeOfDay=i;yield return new WaitForSecondsRealtime(.60f);
            yield return VisualShot("1"+(0+i)+"-title-"+names[i]);
        }
        page=1;yield return new WaitForSecondsRealtime(.45f);
        Probe(900,60);yield return null;Debug.Log("TIME_UI day "+world.timeOfDay);
        Probe(1010,60);yield return null;Debug.Log("TIME_UI dusk "+world.timeOfDay);
        Probe(1120,60);yield return null;Debug.Log("TIME_UI night "+world.timeOfDay);
        Begin();yield return new WaitForSecondsRealtime(.85f);
        crew.FlyCheck();yield return null;
        jet.transform.position=WorldLayout.ScalePoint(new Vector3(40,420,1600));
        yield return new WaitForSecondsRealtime(.75f);
        for(int i=0;i<3;i++){
            world.timeOfDay=i;yield return new WaitForSecondsRealtime(.65f);
            yield return VisualShot("1"+(3+i)+"-flight-"+names[i]);
        }
        PlayerPrefs.SetInt("JET_TimeOfDay",oldTime);PlayerPrefs.Save();
        Debug.Log("TIME_CAPTURE_DONE "+VisualDir());Application.Quit(0);
    }
    IEnumerator MapCapture(){
        int oldMap=PlayerPrefs.GetInt("JET_Map",0),oldTime=PlayerPrefs.GetInt("JET_TimeOfDay",1);
        yield return new WaitForSecondsRealtime(.80f);
        page=1;yield return new WaitForSecondsRealtime(.55f);
        Probe(630,60);yield return new WaitForSecondsRealtime(.9f);Debug.Log("MAP_UI archipelago "+world.map+" applied "+appliedMap);
        Probe(720,60);yield return new WaitForSecondsRealtime(1.0f);Debug.Log("MAP_UI mountain "+world.map+" applied "+appliedMap);
        Probe(810,60);yield return new WaitForSecondsRealtime(1.0f);Debug.Log("MAP_UI city "+world.map+" applied "+appliedMap);
        Probe(630,60);yield return new WaitForSecondsRealtime(.9f);
        string[] names={"archipelago","mountain","city"};
        page=0;panel=0;yield return new WaitForSecondsRealtime(.35f);
        for(int i=0;i<3;i++){
            world.map=i;world.timeOfDay=1;
            yield return new WaitForSecondsRealtime(1.0f);
            yield return VisualShot((16+i)+"-title-"+names[i]);
        }
        world.map=0;page=1;yield return new WaitForSecondsRealtime(.75f);
        Begin();yield return new WaitForSecondsRealtime(1.0f);
        w.Score=100000;for(int i=1;i<5;i++)desk.Equip(i);
        crew.FlyCheck();yield return null;
        jet.transform.position=WorldLayout.ScalePoint(new Vector3(40,420,1600));
        for(int i=0;i<3;i++){
            world.map=i;yield return new WaitForSecondsRealtime(1.05f);
            jet.transform.position=WorldLayout.ScalePoint(new Vector3(40,420,1600));
            yield return new WaitForSecondsRealtime(.35f);
            yield return VisualShot((19+i)+"-flight-"+names[i]);
        }
        // New theatres deserve a day/night proof as well (lit city windows, moonlit ridges).
        for(int i=1;i<=2;i++){
            world.map=i;
            for(int j=0;j<2;j++){
                world.timeOfDay=j==0?0:2;
                yield return new WaitForSecondsRealtime(1.05f);
        jet.transform.position=WorldLayout.ScalePoint(new Vector3(40,420,1600));
                yield return new WaitForSecondsRealtime(.30f);
                yield return VisualShot((22+(i-1)*2+j)+"-flight-"+names[i]+(j==0?"-day":"-night"));
            }
        }
        PlayerPrefs.SetInt("JET_Map",oldMap);PlayerPrefs.SetInt("JET_TimeOfDay",oldTime);PlayerPrefs.Save();
        Debug.Log("MAP_CAPTURE_DONE "+VisualDir());Application.Quit(0);
    }
    IEnumerator MapBeautyCapture(){
        yield return new WaitForSecondsRealtime(.80f);
        page=1;world.map=1;world.timeOfDay=0;
        yield return new WaitForSecondsRealtime(1.2f);
        Begin();yield return new WaitForSecondsRealtime(.9f);
        crew.FlyCheck();yield return null;
        Time.timeScale=0f;
        var chase=Camera.main.GetComponent<ChaseView>();chase.externalView=true;
        uiCam.enabled=false;
        void Vista(Vector3 pos,Vector3 aim,float fov){
            if(Physics.Raycast(new Vector3(pos.x,1500,pos.z),Vector3.down,out var hit,1700,~0,QueryTriggerInteraction.Ignore))
                pos.y=Mathf.Max(pos.y,hit.point.y+220);
            chase.externalPos=pos;chase.externalRot=Quaternion.LookRotation((aim-pos).normalized);view.fieldOfView=fov;
        }
        Vista(WorldLayout.ScalePoint(new Vector3(320,640,2300)),WorldLayout.ScalePoint(new Vector3(0,90,6400)),60);
        yield return new WaitForSecondsRealtime(.65f);yield return VisualShot("26-showcase-mountain-day");
        world.timeOfDay=1;yield return new WaitForSecondsRealtime(.65f);yield return VisualShot("27-showcase-mountain-dusk");
        world.timeOfDay=0;Vista(WorldLayout.ScalePoint(new Vector3(380,320,4700)),WorldLayout.ScalePoint(new Vector3(0,68,7000)),52);
        yield return new WaitForSecondsRealtime(.65f);yield return VisualShot("26b-showcase-mountain-station");
        world.map=2;world.timeOfDay=0;yield return new WaitForSecondsRealtime(1.0f);
        Vista(WorldLayout.ScalePoint(new Vector3(1250,640,2250)),WorldLayout.ScalePoint(new Vector3(0,150,6450)),58);
        yield return new WaitForSecondsRealtime(.65f);yield return VisualShot("28-showcase-city-day");
        world.timeOfDay=2;yield return new WaitForSecondsRealtime(.65f);yield return VisualShot("29-showcase-city-night");
        world.timeOfDay=0;Vista(WorldLayout.ScalePoint(new Vector3(3050,430,8150)),WorldLayout.ScalePoint(new Vector3(4180,35,7000)),54);
        yield return new WaitForSecondsRealtime(.65f);yield return VisualShot("28b-showcase-city-harbor");
        uiCam.enabled=true;chase.externalView=false;Time.timeScale=1f;
        Debug.Log("MAP_BEAUTY_DONE "+VisualDir());Application.Quit(0);
    }
    IEnumerator UiAuditCapture(){
        yield return new WaitForSecondsRealtime(.8f);
        page=1;yield return new WaitForSecondsRealtime(.45f);
        world.seats[1]=77;world.names[1]="LONG_MIDNIGHT_PILOT";
        yield return new WaitForSecondsRealtime(.25f);yield return VisualShot("ui-audit-lobby-longname");
        world.seats[1]=0;world.names[1]="";
        page=0;panel=3;guide=0;yield return new WaitForSecondsRealtime(.35f);
        for(int g=0;g<5;g++){guide=g;yield return new WaitForSecondsRealtime(.16f);yield return VisualShot("ui-audit-guide-"+(g+1));}
        guide=-1;HideLogin();panel=0;page=1;yield return new WaitForSecondsRealtime(.30f);
        Begin();yield return new WaitForSecondsRealtime(1.4f);
        crew.FlyCheck();yield return null;world.time=12f;
        panel=3;yield return new WaitForSecondsRealtime(.30f);yield return VisualShot("ui-audit-settings-match");
        panel=0;world.seats[1]=77;world.names[1]="LONG_MIDNIGHT_PILOT";
        auditTab=true;yield return new WaitForSecondsRealtime(.25f);yield return VisualShot("ui-audit-results-tab-longname");
        auditTab=false;
        Debug.Log("UI_AUDIT_DONE "+VisualDir());Application.Quit(0);
    }
    IEnumerator MinimapCapture(){
        int oldMap=PlayerPrefs.GetInt("JET_Map",0),oldTime=PlayerPrefs.GetInt("JET_TimeOfDay",1);
        yield return new WaitForSecondsRealtime(.8f);
        page=1;world.map=0;world.timeOfDay=1;yield return new WaitForSecondsRealtime(1.0f);
        Begin();yield return new WaitForSecondsRealtime(1.0f);
        w.Score=100000;for(int i=1;i<5;i++)desk.Equip(i);
        crew.FlyCheck();yield return null;
        world.time=24f;
        Time.timeScale=0f;yield return null;
        string[] names={"archipelago","mountain","city"};
        Vector3[] spots={WorldLayout.ScalePoint(new Vector3(-780,420,5400)),WorldLayout.ScalePoint(new Vector3(180,420,8400)),WorldLayout.ScalePoint(new Vector3(560,420,11200))};
        Vector3[][] allies={
            new[]{WorldLayout.ScalePoint(new Vector3(-2350,420,7550)),WorldLayout.ScalePoint(new Vector3(1450,420,5200)),WorldLayout.ScalePoint(new Vector3(2280,420,10350)),WorldLayout.ScalePoint(new Vector3(-2700,420,11450))},
            new[]{WorldLayout.ScalePoint(new Vector3(-1800,420,5600)),WorldLayout.ScalePoint(new Vector3(1850,420,6800)),WorldLayout.ScalePoint(new Vector3(-1350,420,10800)),WorldLayout.ScalePoint(new Vector3(2300,420,8650))},
            new[]{WorldLayout.ScalePoint(new Vector3(-2300,420,11300)),WorldLayout.ScalePoint(new Vector3(1750,420,12600)),WorldLayout.ScalePoint(new Vector3(-500,420,6500)),WorldLayout.ScalePoint(new Vector3(2200,420,5200))}
        };
        for(int i=0;i<3;i++){
            world.map=i;yield return new WaitForSecondsRealtime(1.05f);
            jet.transform.position=spots[i];jet.transform.rotation=Quaternion.Euler(0,i==1?28:338,0);
            for(int j=1;j<TeamSize;j++){
        var a=world.jets[j];a.p=allies[i][j-1];a.rot=new Vector3(0,j*48,0);a.dead=false;a.ground=false;a.foot=false;a.hp=MaxHpOf(a.model);
                bots[j].duty=Duty.Patrol;bots[j].airTime=12f;bots[j].speed=JetSpec.Fleet[0].cruise;bots[j].gun=100;bots[j].missiles=0;bots[j].fuel=1f;
            }
            yield return new WaitForSecondsRealtime(.25f);
            minimapOpen=true;yield return new WaitForSecondsRealtime(.25f);
            yield return VisualShot((30+i)+"-minimap-"+names[i]);
            minimapOpen=false;yield return new WaitForSecondsRealtime(.20f);
        }
        Time.timeScale=1f;PlayerPrefs.SetInt("JET_Map",oldMap);PlayerPrefs.SetInt("JET_TimeOfDay",oldTime);PlayerPrefs.Save();
        Debug.Log("MINIMAP_CAPTURE_DONE "+VisualDir());Application.Quit(0);
    }
}
#endif
