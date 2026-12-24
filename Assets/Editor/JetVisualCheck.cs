using UnityEngine;
using UnityEditor.SceneManagement;
using System.Reflection;
public static class JetVisualCheck {
    public static void Test(){
        EditorSceneManager.OpenScene("Assets/Scenes/FlightTest.unity");
        var cam=Camera.main;
        var view=cam.GetComponent<ChaseView>();
        var jet=view.jet;
        jet.Restart();
        view.Follow(.02f,true);
        for(int n=0;n<50;n++){jet.Step(.02f,0,1,false,false);view.Follow(.02f,false);}
        float lag=Quaternion.Angle(jet.Heading,view.Follow(0,false));
        if(lag<2.5f || lag>3.4f || Quaternion.Angle(jet.Heading,view.Follow(1,false))>.1f) throw new System.Exception("follow");
        Debug.Log($"PASS camera lag {lag}");
        jet.Restart();
        int slots=jet.InitOutlets();
        if(slots!=4)throw new System.Exception("outlet count "+slots);
        var nozzle=System.Array.Find(jet.GetComponentsInChildren<MeshRenderer>(),m=>m.name.StartsWith("Nozzle"));
        int index=System.Array.FindIndex(nozzle.sharedMaterials,m=>m.name=="Fire");
        float Read(bool brake,bool boost){
            jet.Step(.02f,0,0,boost,brake);
            jet.UpdateGlow(1);
            var block=new MaterialPropertyBlock();nozzle.GetPropertyBlock(block,index);
            return block.GetColor("_Color").g;
        }
        float low=Read(true,false),normal=Read(false,false),high=Read(false,true);
        if(Mathf.Abs(low-nozzle.sharedMaterials[index].color.g)>.001f || normal<=low || high<=normal)throw new System.Exception("glow");
        Debug.Log($"PASS nozzle {low} {normal} {high}");
        jet.Restart();
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var orbit=typeof(ChaseView).GetField("orbit",flags);
        view.Follow(0,true); orbit.SetValue(view,new Vector2(130,15));
        for(int i=0;i<190;i++)jet.Step(.02f,0,i>130?1:0,false,true);
        var before=view.Follow(0,false);
        var after=view.Follow(.02f,false);
        if(Quaternion.Angle(before,after)<.1f || Quaternion.Angle(after,jet.Heading)<1f)
            throw new System.Exception("low speed follow snapped");
        typeof(ChaseView).GetMethod("LateUpdate",flags).Invoke(view,null);
        if(jet.ControlScale>=1 || ((Vector2)orbit.GetValue(view)).magnitude<1 || Vector3.Dot(cam.transform.forward,jet.transform.forward)>.999f)throw new System.Exception("camera");
        Debug.Log("PASS low speed camera");
        UnityEditor.ShaderUtil.allowAsyncCompilation=false; var tex=new Texture2D(512,512,TextureFormat.RGBA32,false);
        for(int x=0;x<512;x++)for(int y=0;y<512;y++)tex.SetPixel(x,y,(x/3)%2==0?Color.white:Color.black);
        tex.Apply();
        var rt=RenderTexture.GetTemporary(512,512);
        var mat=new Material(Resources.Load<Shader>("SpeedBlur"));
        mat.SetFloat("_Amount",.14f);
        UnityEditor.ShaderUtil.CompilePass(mat,0,true); Graphics.Blit(tex,rt,mat,0);RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,512,512),0,0);
        float contrast(int x)=>Mathf.Abs(tex.GetPixel(x,256).r-tex.GetPixel(x+3,256).r);
        Debug.Log($"Pixels {tex.GetPixel(255,256)} {tex.GetPixel(258,256)}"); Debug.Log($"GPU contrast center={contrast(255)} edge={contrast(495)}");
        if(contrast(255)<.9f || contrast(495)>.5f)throw new System.Exception("blur");
        RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
    }
}





