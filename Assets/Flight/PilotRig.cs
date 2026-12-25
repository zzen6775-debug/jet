using UnityEngine;

/// <summary>
/// Lightweight procedural locomotion rig for the Blender-authored aviator.
/// Every transform reference lives in Pilot.prefab; no Animator controller or
/// extra update loop is needed. GroundCrew and the AI avatar routines call
/// these poses with their own phases and blends.
/// </summary>
public class PilotRig : MonoBehaviour {
    public Transform spine,torso,head,armL,armR,elbowL,elbowR,wristL,wristR,handL,handR;
    public Transform legL,legR,kneeL,kneeR,ankleL,ankleR;
    [System.NonSerialized] Vector3 spineRest;
    [System.NonSerialized] public bool bound;
    const float HipY=.94f,ThighLen=.405f,ShinLen=.395f,AnkleY=.14f;

    public void Bind(){
        spine=Deep("Spine");torso=Deep("Torso");head=Deep("Head");
        armL=Deep("Arm0");armR=Deep("Arm1");elbowL=Deep("Elbow0");elbowR=Deep("Elbow1");
        wristL=Deep("Wrist0");wristR=Deep("Wrist1");handL=wristL;handR=wristR;
        legL=Deep("Boot0");legR=Deep("Boot1");kneeL=Deep("Knee0");kneeR=Deep("Knee1");
        ankleL=Deep("Ankle0");ankleR=Deep("Ankle1");
        if(spine)spineRest=spine.localPosition;
        bound=spine&&head&&armL&&armR&&legL&&legR;
    }
    Transform Deep(string n){
        foreach(var t in GetComponentsInChildren<Transform>(true))if(t.name==n)return t;
        return null;
    }
    void Awake(){if(!bound)Bind();}
    public void ResetPose(){
        if(!bound)Bind();
        if(!spine)return;
        spine.localPosition=spineRest;
        foreach(var t in new[]{spine,head,armL,armR,elbowL,elbowR,wristL,wristR,legL,legR,kneeL,kneeR,ankleL,ankleR})
            if(t)t.localRotation=Quaternion.identity;
    }
    void LegPose(Transform hip,Transform knee,Transform ankle,float hx,float kx,float ax,float hz=0f){
        hip.localRotation=Quaternion.Euler(hx,0,hz);
        knee.localRotation=Quaternion.Euler(kx,0,0);
        ankle.localRotation=Quaternion.Euler(ax,0,0);
    }
    float SoleY(float hx,float kx,float ax){
        float h=hx*Mathf.Deg2Rad,k=kx*Mathf.Deg2Rad,a=ax*Mathf.Deg2Rad;
        float ankleY=HipY-ThighLen*Mathf.Cos(h)-ShinLen*Mathf.Cos(h+k);
        float total=h+k+a;
        float low=float.MaxValue;
        foreach(float z in new[]{-.09f,.225f}){
            float y=-AnkleY;
            low=Mathf.Min(low,ankleY+y*Mathf.Cos(total)-z*Mathf.Sin(total));
        }
        return low;
    }
    float GroundDrop(float hl,float kl,float al,float hr,float kr,float ar){
        float low=Mathf.Min(SoleY(hl,kl,al),SoleY(hr,kr,ar));
        return Mathf.Clamp(-low,-.13f,.12f);
    }
    void CarryRight(float carry){
        if(carry<=.001f)return;
        armR.localRotation=Quaternion.Slerp(armR.localRotation,Quaternion.Euler(-38f,0f,14f),carry);
        elbowR.localRotation=Quaternion.Slerp(elbowR.localRotation,Quaternion.Euler(-72f,0f,0f),carry);
        wristR.localRotation=Quaternion.Slerp(wristR.localRotation,Quaternion.Euler(-8f,0f,0f),carry);
    }

    /// <summary>Walk/run cycle. phase advances with movement, walk/run/carry are 0..1 blends.</summary>
    public float PoseGait(float phase,float walk,float run,float carry,float breath){
        if(!bound)Bind();
        if(!spine)return 0f;
        walk=Mathf.Clamp01(walk);run=Mathf.Clamp01(run);carry=Mathf.Clamp01(carry);
        float stride=Mathf.Lerp(21f,38f,run)*walk;
        float s=Mathf.Sin(phase);
        float hipL=-stride*s,hipR=stride*s;
        float swL=Mathf.Pow(Mathf.Max(0f,-Mathf.Cos(phase)),1.15f);
        float swR=Mathf.Pow(Mathf.Max(0f,Mathf.Cos(phase)),1.15f);
        float kneeBase=Mathf.Lerp(4.5f,8f,run);
        float kneeAmp=Mathf.Lerp(28f,68f,run)*walk;
        float kneeL=kneeBase+kneeAmp*swL,kneeR=kneeBase+kneeAmp*swR;
        float toe=Mathf.Lerp(7f,17f,run)*walk;
        float ankL=-(hipL+kneeL)+toe*swL,ankR=-(hipR+kneeR)+toe*swR;
        LegPose(legL,this.kneeL,ankleL,hipL,kneeL,ankL);
        LegPose(legR,this.kneeR,ankleR,hipR,kneeR,ankR);

        float armAmp=Mathf.Lerp(21f,38f,run)*walk;
        float armLx=armAmp*s,armRx=-armLx;
        float armOut=Mathf.Lerp(4f,8f,run);
        float bendBase=Mathf.Lerp(10f,38f,run);
        float bendAmp=Mathf.Lerp(12f,30f,run)*walk;
        float bendL=-(bendBase+bendAmp*Mathf.Max(0f,-s));
        float bendR=-(bendBase+bendAmp*Mathf.Max(0f,s));
        armL.localRotation=Quaternion.Euler(armLx,0,-armOut);
        armR.localRotation=Quaternion.Euler(armRx,0,armOut);
        elbowL.localRotation=Quaternion.Euler(bendL,0,0);
        elbowR.localRotation=Quaternion.Euler(bendR,0,0);
        wristL.localRotation=Quaternion.Euler(-Mathf.Lerp(0f,8f,run),0,0);
        wristR.localRotation=Quaternion.Euler(-Mathf.Lerp(0f,8f,run),0,0);
        CarryRight(carry);

        float lean=Mathf.Lerp(2f,8.5f,run)*walk;
        float twist=Mathf.Lerp(1.8f,4.8f,run)*walk*s;
        float sway=Mathf.Lerp(.8f,2.2f,run)*walk*s;
        spine.localRotation=Quaternion.Euler(lean+.5f*Mathf.Sin(breath*1.7f)*(1f-walk),twist,sway);
        spine.localPosition=spineRest+Vector3.up*(Mathf.Sin(breath*1.7f)*.0035f*(1f-.55f*walk));
        head.localRotation=Quaternion.Euler(-lean*.42f,-twist*.65f,-sway*.45f);
        return GroundDrop(hipL,kneeL,ankL,hipR,kneeR,ankR);
    }

    /// <summary>Air pose. tuck 0..1, descend 0..1 blends the landing reach.</summary>
    public float PoseAir(float tuck,float descend,float carry){
        if(!bound)Bind();
        if(!spine)return 0f;
        tuck=Mathf.Clamp01(tuck);descend=Mathf.Clamp01(descend);carry=Mathf.Clamp01(carry);
        float hipL=-34f*tuck-8f*descend,hipR=-20f*tuck-10f*descend;
        float kneeL=8f+58f*tuck,kneeR=10f+40f*tuck;
        float ankL=-(hipL+kneeL)+22f*tuck,ankR=-(hipR+kneeR)+18f*tuck;
        LegPose(legL,this.kneeL,ankleL,hipL,kneeL,ankL);
        LegPose(legR,this.kneeR,ankleR,hipR,kneeR,ankR);
        float spread=Mathf.Lerp(8f,36f,Mathf.Max(tuck,descend));
        armL.localRotation=Quaternion.Euler(-26f*tuck+7f*descend-4f,0,-spread);
        armR.localRotation=Quaternion.Euler(-24f*tuck+5f*descend-4f,0,spread);
        elbowL.localRotation=Quaternion.Euler(-(22f+33f*tuck+15f*descend),0,0);
        elbowR.localRotation=Quaternion.Euler(-(22f+33f*tuck+15f*descend),0,0);
        wristL.localRotation=Quaternion.identity;wristR.localRotation=Quaternion.identity;
        CarryRight(carry);
        spine.localPosition=spineRest;
        spine.localRotation=Quaternion.Euler(4f*tuck+2f*descend,0,0);
        head.localRotation=Quaternion.Euler(-3f*tuck,0,0);
        return 0f;
    }

    /// <summary>Symmetric knee/ankle compression on landing; feet stay flat.</summary>
    public float PoseLanding(float amount,float carry){
        if(!bound)Bind();
        if(!spine)return 0f;
        amount=Mathf.Clamp01(amount);carry=Mathf.Clamp01(carry);
        float hip=-30f*amount,knee=5f+60f*amount,ankle=-(hip+knee);
        LegPose(legL,kneeL,ankleL,hip,knee,ankle);
        LegPose(legR,kneeR,ankleR,hip,knee,ankle);
        armL.localRotation=Quaternion.Euler(-18f*amount,0,-(4f+18f*amount));
        armR.localRotation=Quaternion.Euler(-18f*amount,0,4f+18f*amount);
        elbowL.localRotation=Quaternion.Euler(-(10f+35f*amount),0,0);
        elbowR.localRotation=Quaternion.Euler(-(10f+35f*amount),0,0);
        wristL.localRotation=Quaternion.identity;wristR.localRotation=Quaternion.identity;
        CarryRight(carry);
        spine.localPosition=spineRest;
        spine.localRotation=Quaternion.Euler(9f*amount,0,0);
        head.localRotation=Quaternion.Euler(-3f*amount,0,0);
        return GroundDrop(hip,knee,ankle,hip,knee,ankle);
    }

    /// <summary>Surface swimming: front-crawl arms/legs blend to a treading pose when idle.</summary>
    public float PoseSwim(float phase,float moving,float fast,float breath){
        if(!bound)Bind();
        if(!spine)return 0f;
        moving=Mathf.Clamp01(moving);
        float rl=.5f+.5f*Mathf.Cos(phase),rr=.5f+.5f*Mathf.Cos(phase+Mathf.PI);
        Quaternion crawlAL=Quaternion.Euler(Mathf.Lerp(-18f,-154f,rl),0,-Mathf.Lerp(14f,26f,rl));
        Quaternion crawlEL=Quaternion.Euler(-Mathf.Lerp(78f,12f,rl),0,0);
        Quaternion crawlAR=Quaternion.Euler(Mathf.Lerp(-18f,-154f,rr),0,Mathf.Lerp(14f,26f,rr));
        Quaternion crawlER=Quaternion.Euler(-Mathf.Lerp(78f,12f,rr),0,0);
        float sc=Mathf.Sin(phase);
        Quaternion treadAL=Quaternion.Euler(-10f+16f*sc,0,-66f+8f*Mathf.Sin(phase*1.3f));
        Quaternion treadAR=Quaternion.Euler(-10f-16f*sc,0,66f-8f*Mathf.Sin(phase*1.3f));
        Quaternion treadEL=Quaternion.Euler(-42f+18f*Mathf.Cos(phase),0,0);
        Quaternion treadER=Quaternion.Euler(-42f-18f*Mathf.Cos(phase),0,0);
        armL.localRotation=Quaternion.Slerp(treadAL,crawlAL,moving);
        armR.localRotation=Quaternion.Slerp(treadAR,crawlAR,moving);
        elbowL.localRotation=Quaternion.Slerp(treadEL,crawlEL,moving);
        elbowR.localRotation=Quaternion.Slerp(treadER,crawlER,moving);
        wristL.localRotation=Quaternion.Euler(0,0,-8f*moving);
        wristR.localRotation=Quaternion.Euler(0,0,8f*moving);

        float lp=phase*2f;
        float hipL=-12f*Mathf.Sin(lp),hipR=12f*Mathf.Sin(lp);
        float kneeL=8f+16f*Mathf.Max(0f,Mathf.Cos(lp)),kneeR=8f+16f*Mathf.Max(0f,-Mathf.Cos(lp));
        float ankL=-(hipL+kneeL)+18f,ankR=-(hipR+kneeR)+18f;
        float th=-10f+12f*Mathf.Sin(lp);
        float tk=28f+18f*(.5f+.5f*Mathf.Sin(lp));
        legL.localRotation=Quaternion.Slerp(Quaternion.Euler(th,0,-13f),Quaternion.Euler(hipL,0,0),moving);
        legR.localRotation=Quaternion.Slerp(Quaternion.Euler(th,0,13f),Quaternion.Euler(hipR,0,0),moving);
        this.kneeL.localRotation=Quaternion.Slerp(Quaternion.Euler(tk,0,0),Quaternion.Euler(kneeL,0,0),moving);
        this.kneeR.localRotation=Quaternion.Slerp(Quaternion.Euler(tk,0,0),Quaternion.Euler(kneeR,0,0),moving);
        this.ankleL.localRotation=Quaternion.Slerp(Quaternion.Euler(16f,0,0),Quaternion.Euler(ankL,0,0),moving);
        this.ankleR.localRotation=Quaternion.Slerp(Quaternion.Euler(16f,0,0),Quaternion.Euler(ankR,0,0),moving);
        Quaternion walkSpine=Quaternion.Euler(-7f+3f*Mathf.Sin(phase*1.3f),-12f*sc,3f);
        Quaternion treadSpine=Quaternion.Euler(2f+1.5f*Mathf.Sin(phase*.8f),0,4f*Mathf.Sin(phase));
        spine.localRotation=Quaternion.Slerp(treadSpine,walkSpine,moving);
        spine.localPosition=spineRest+Vector3.up*(.008f*Mathf.Sin(breath*2.1f));
        head.localRotation=Quaternion.Euler(Mathf.Lerp(-14f,-36f,moving),0,Mathf.Lerp(0,4f*sc,moving));
        return 0f;
    }

    public void PoseParachute(float bank){
        if(!bound)Bind();
        if(!spine)return;
        float swing=Mathf.Sin(Time.time*2.4f),glide=Mathf.Cos(Time.time*1.7f);
        armL.localRotation=Quaternion.Euler(-12f+swing*2f,-4f,-124f-bank*10f+bank*4f*swing);
        armR.localRotation=Quaternion.Euler(-12f-swing*2f,4f,124f-bank*10f-bank*4f*swing);
        elbowL.localRotation=Quaternion.Euler(-16f,0,0);elbowR.localRotation=Quaternion.Euler(-16f,0,0);
        wristL.localRotation=Quaternion.identity;wristR.localRotation=Quaternion.identity;
        LegPose(legL,kneeL,ankleL,-11f+swing*7f,16f+swing*4f,-5f+swing*2f);
        LegPose(legR,kneeR,ankleR,13f-swing*7f,12f-swing*4f,-5f-swing*2f);
        spine.localPosition=spineRest+Vector3.up*(glide*.015f);
        spine.localRotation=Quaternion.Euler(2f+glide*1.5f,0,-bank*4f+swing*.8f);
        head.localRotation=Quaternion.Euler(glide*1.5f,-bank*8f,0);
    }
}
