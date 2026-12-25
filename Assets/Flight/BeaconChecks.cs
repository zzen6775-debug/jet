#if JET_QA
using UnityEngine;
using System.Collections;
public partial class Sortie {
 IEnumerator BeaconTest(){
    yield return new WaitForSecondsRealtime(.9f);
    Probe(205,455);Probe(975,634);
    yield return new WaitForSecondsRealtime(.8f);
    Debug.Log("BEACON initial "+(page==2 && !orb[0] && !orb[1]));
    world.time=60;Balls();
    var gold=world.balls[0];var purple=world.balls[1];
    Debug.Log("BEACON spawn "+(orb[0] && orb[1])+" "+gold+" "+purple);
    yield return new WaitForEndOfFrame();
    var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
    var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
    view.targetTexture=rt;
    void Shot(string file,Vector3 eye,Vector3 focus){
        view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        view.Render();RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);tex.Apply();
        System.IO.File.WriteAllBytes("D:/Apps/FlightSetup/beacon-"+file+".png",tex.EncodeToPNG());
        RenderTexture.active=null;
    }
    Shot("air",gold+new Vector3(650,540,-1700),gold+Vector3.up*130);
        Shot("far",WorldLayout.ScalePoint(new Vector3(0,410,0)),WorldLayout.ScalePoint(new Vector3(0,160,6400)));
    Shot("ground",purple+new Vector3(0,.4f,-8),purple+Vector3.up*1.2f);
    Shot("dive",purple+new Vector3(18,950,-145),purple);
    view.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(tex);
    world.jets[Me].foot=true;world.jets[Me].person=gold;Pick(Me,0);
    Debug.Log("BEACON pickup "+(!orb[0].gameObject.activeSelf && orb[1].gameObject.activeSelf));
    world.time=121;Balls();
    Debug.Log("BEACON expiry "+(!orb[0].gameObject.activeSelf && !orb[1].gameObject.activeSelf));
    world.time=212;Balls();
    Debug.Log("BEACON respawn "+(orb[0].gameObject.activeSelf && orb[1].gameObject.activeSelf && Vector3.Distance(world.balls[0],orb[0].position)<.3f));
    End();Debug.Log("BEACON end "+(!orb[0].gameObject.activeSelf && !orb[1].gameObject.activeSelf));
    Application.Quit();
 }
}
#endif
