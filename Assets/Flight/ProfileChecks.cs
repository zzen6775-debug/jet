#if JET_QA
using System;
using System.Collections;
using System.IO;
using UnityEngine;
public partial class Sortie {
 IEnumerator ProfilesTest(){
    PilotStore.TestFolder=Path.Combine(Application.temporaryCachePath,"JetProfileCheck-"+Guid.NewGuid().ToString("N"));
    var secret=Guid.NewGuid().ToString("N").Substring(0,12);
    void Check(bool ok,string item){Debug.Log("PROFILE "+item+" "+ok);}
    IEnumerator Capture(string file){
        yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();
        var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
        view.targetTexture=rt;uiCam.targetTexture=rt;Canvas.ForceUpdateCanvases();
        view.Render();uiCam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);tex.Apply();
        File.WriteAllBytes("D:/Apps/FlightSetup/pilot-"+file+".png",tex.EncodeToPNG());
        view.targetTexture=null;uiCam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);Destroy(tex);
    }
    IEnumerator WaitResult(){
        for(int i=0;i<450 && working;i++)yield return new WaitForSecondsRealtime(.02f);
        if(working)Debug.LogError("PROFILE timeout");
    }
    yield return new WaitForSecondsRealtime(.9f);
    Probe(1160,70);Check(panel==3,"settings");
    yield return Capture("login");
    Probe(310,552);Probe(423,287);callSign.text="蓝翼07";passcode.text=secret;repeat.text=secret;
    yield return Capture("create");
    Check(registering && chosen==2,"choose");
    repeat.text=secret+"a";Probe(842,560);
    Check(!working&&SignedIn==null&&notice!="","mismatch");
    repeat.text=secret;Probe(842,560);yield return WaitResult();
    Check(SignedIn!=null&&guide==0&&Portrait==2,"register");
    if(SignedIn==null){Debug.Log("PROFILE "+notice);Application.Quit();yield break;}
    for(int i=0;i<5;i++){
        yield return Capture("guide"+(i+1));Check(guide==i&&cards[i]!=null,"lesson"+i);
        if(i==1){Probe(790,609);Check(guide==0,"back");Probe(999,609);}
        Probe(999,609);
    }
    Check(guide<0&&SignedIn.briefed,"completed");
    yield return Capture("settings");
    Probe(1073,121);yield return Capture("home");Probe(1160,70);
    Probe(275,556);Check(SignedIn==null,"signout");
    Probe(310,552);callSign.text="蓝翼07";passcode.text=repeat.text=secret;Probe(842,560);
    yield return WaitResult();Check(SignedIn==null&&notice.Contains("注册"),"duplicate");
    Probe(1040,111);callSign.text="蓝翼07";passcode.text=secret+"z";Probe(293,491);
    yield return WaitResult();Check(SignedIn==null&&notice!="","wrong password");
    passcode.text=secret;Probe(293,491);yield return WaitResult();
    Check(SignedIn!=null&&guide<0&&Portrait==2,"repeat login");
    Probe(790,546);Check(guide==0,"replay");Probe(1120,120);Probe(275,556);
    Probe(310,552);callSign.text="海风02";passcode.text=repeat.text=secret;Probe(842,560);yield return WaitResult();
    Check(guide==0&&LocalName=="海风02","second account");
    Probe(1120,120);Check(guide<0&&SignedIn!=null&&SignedIn.briefed,"skip");
    bool clean=true;
    foreach(string path in Directory.GetFiles(PilotStore.TestFolder,"pilot-*.json")){
        if(File.ReadAllText(path).Contains(secret))clean=false;
        File.Delete(path);
    }
    Directory.Delete(PilotStore.TestFolder);
    Check(clean,"storage");
    Probe(1080,111);Probe(205,456);Check(page==1,"lobby");yield return Capture("lobby");
    Probe(975,634);yield return new WaitForSecondsRealtime(1.4f);yield return Capture("ground");
    panel=3;yield return Capture("match");Probe(275,556);Check(SignedIn==null,"match logout");
    Probe(1090,120);Check(panel==0,"return to match");
    Application.Quit();
 }
}
#endif
