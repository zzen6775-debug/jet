using UnityEngine;
using UnityEditor.SceneManagement;
public static class GroundPreview {
 public static void Test(){
    EditorSceneManager.OpenScene("Assets/Scenes/FlightTest.unity");
    UnityEditor.ShaderUtil.allowAsyncCompilation=false;
    var pilot=Object.FindObjectOfType<GroundCrew>();
    var jet=pilot.GetComponent<JetFlight>();
    jet.Restart();pilot.Setup();pilot.GetComponent<JetWeapons>().Setup();
    pilot.GroundTest();Physics.SyncTransforms();pilot.Exit();Physics.SyncTransforms();
    var camera=Camera.main;
    var rt=RenderTexture.GetTemporary(960,540,24);
    var image=new Texture2D(960,540,TextureFormat.RGB24,false);
    camera.targetTexture=rt;
    void Capture(string name){
      Physics.SyncTransforms();pilot.View(camera.transform);Debug.Log($"GROUND {name} pos {pilot.Position} cam {camera.transform.position} facing {camera.transform.forward} {pilot.Hint}");camera.Render();RenderTexture.active=rt;
      image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();
      System.IO.File.WriteAllBytes("D:/Apps/FlightSetup/"+name+".png",image.EncodeToPNG());
    }
    Capture("walk");
    for(int i=0;i<89;i++)pilot.Walk(Vector2.up,true,.02f);
    pilot.Interact(true,true,false,.02f);
    pilot.Walk(Vector2.zero,false,.02f);
    Capture("pump");
    camera.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
 }
}

