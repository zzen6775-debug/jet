using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public class FleetPreview {
    public static void Check(){
        EditorSceneManager.OpenScene("Assets/Scenes/Fleet.unity");
        ShaderUtil.allowAsyncCompilation=false;
        var desk=Object.FindObjectOfType<FleetDesk>();
        var crew=desk.GetComponent<GroundCrew>();
        desk.GetComponent<JetFlight>().Restart();desk.GetComponent<JetWeapons>().Setup();crew.Setup();
        desk.Begin(true);Physics.SyncTransforms();
        var camera=Camera.main; camera.aspect=16f/9;
        var rt=RenderTexture.GetTemporary(960,540,24);
        var image=new Texture2D(960,540,TextureFormat.RGB24,false);camera.targetTexture=rt;
        crew.View(camera.transform);
        foreach(var n in new[]{0,4}){
            desk.Equip(n);camera.Render();RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();
            System.IO.File.WriteAllBytes("D:/Apps/FlightSetup/opening"+n+".png",image.EncodeToPNG());
        }
        camera.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
    }
}
