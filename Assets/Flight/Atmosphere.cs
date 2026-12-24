using UnityEngine;
public partial class Sortie {
 public static bool InMenu=>Instance && Instance.page==2 && Instance.panel==3;
 public static float Mouse=>Instance?Instance.sensitivity:1;
 float sensitivity=1,master=1;
 AudioSource motorTone;
 AudioClip engine,stepFX,landFX;
 float strideAt;
 bool jumped;
 void LoadOptions(){
    master=PlayerPrefs.GetFloat(PilotStore.Preference("Volume"),.8f);
    sensitivity=PlayerPrefs.GetFloat(PilotStore.Preference("Mouse"),1);
    AudioListener.volume=master;
 }
 void StartSound(){
    LoadOptions();
    motorTone=gameObject.AddComponent<AudioSource>();motorTone.loop=true;motorTone.volume=0;
    var rng=new System.Random(86);
    AudioClip Noise(string title,float seconds,float low,bool loop){
        const int hz=22050;
        int n=Mathf.RoundToInt(hz*seconds);
        var data=new float[n];float v=0;
        for(int i=0;i<n;i++){
            float t=i/(float)hz;
            v=Mathf.Lerp(v,(float)rng.NextDouble()*2-1,low);
            float edge=Mathf.Min(1,Mathf.Min(i,n-1-i)/96f);
            float note=loop?.022f*Mathf.Sin(t*2*Mathf.PI*545)+.052f*Mathf.Sin(2*Mathf.PI*t*81):.23f*Mathf.Sin(t*6.283f*102);
            data[i]=edge*(note+v*.96f)*(loop?1:Mathf.Exp(-5*t/seconds));
        }
        var clip=AudioClip.Create(title,n,1,hz,false);clip.SetData(data,0);return clip;
    }
    stepFX=Noise("Footfall",.12f,.35f,false);landFX=Noise("Touchdown",.33f,.115f,false);
    engine=Noise("Turbine",3,.14f,true);motorTone.clip=engine;motorTone.Play();
 }
 void Soundscape(){
    float speed=Mathf.Clamp01(jet.Speed/jet.BoostLimit);
    bool power=page==2 && !crew.Active && !jet.Crashed && !jet.PowerCut && jet.Fuel>0;
    float gain=power?.068f+speed*.22f+(jet.Boosting?.075f:0):page==0?.064f:0;
    motorTone.volume=Mathf.MoveTowards(motorTone.volume,gain,Time.deltaTime*.35f);
    motorTone.pitch=Mathf.Lerp(motorTone.pitch,.63f+speed*.76f+(jet.Boosting?.085f:0),1-Mathf.Exp(-Time.deltaTime*3));
    if(page!=2 || !crew.Active || panel!=0 || desk.Open){jumped=false;return;}
    if(jumped && !crew.Airborne)fx.PlayOneShot(landFX,.37f);
    jumped=crew.Airborne;
    if(crew.Position.y>0 && !jumped && Time.time>strideAt &&
       (Input.GetAxisRaw("Horizontal")!=0||Input.GetAxisRaw("Vertical")!=0)){
        fx.PlayOneShot(stepFX,.19f);
        strideAt=Time.time+(Input.GetKey(KeyCode.LeftShift)?.245f:.353f);
    }
 }
 void CleanUp(){
    foreach(var tex in faces)if(tex)Destroy(tex);
    foreach(var tex in emblems)if(tex)Destroy(tex);
    foreach(var m in paintsBySource.Values)if(m)Destroy(m);
    foreach(Object o in new Object[]{engine,stepFX,landFX,tickUI,confirm,logo,shade,vertical,wheel,wake,fireGlow,font})if(o)Destroy(o);
 }
}
