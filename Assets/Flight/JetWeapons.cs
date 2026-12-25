using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(50)]
public class JetWeapons : MonoBehaviour
{
    public const int MaxFlares=5;
    public const float OverheatRecovery=.15f;
    public const float UnlimitedMissileCooldown=3f;
    // Guided AAM balance. Heading rate is missileTurnAccel/missileSpeed.
    // Legacy: 190 m/s, 25 turn coefficient. Fleet V2 first raised tracking to
    // x4 (150 at 285 m/s, about 30.16 deg/s). Current missile update doubles
    // speed again to 570 m/s (scale x3 over the 190 m/s legacy baseline) and
    // strengthens the turn coefficient to 25 * 3 * 6 = 450, giving about
    // 45.23 deg/s: six times the legacy angular rate and 1.5x the previous one.
    public const float BaseMissileSpeed=190f,BaseMissileTurnAccel=25f;
    public const float MissileSpeedScale=3f,MissileTurnRateScale=6f;
    public const float TunedMissileSpeed=BaseMissileSpeed*MissileSpeedScale;
    public const float TunedMissileTurnAccel=BaseMissileTurnAccel*MissileTurnRateScale*MissileSpeedScale;
    // Tracer/gun bullets were 830 m/s; the current balance doubles them to
    // 1660 m/s while keeping the same per-hit damage and tracer lifetime.
    public const float BaseGunBulletSpeed=830f,GunBulletSpeedScale=2f,GunBulletSpeed=BaseGunBulletSpeed*GunBulletSpeedScale;
    // Predictive lead applies only while the seeker is tracking the real
    // aircraft. Once a flare becomes the goal the missile returns to pure
    // pursuit, so countermeasure decoys keep working as before.
    public const float MissileLeadGain=1f;
    public static float GunHeatRate(int model)=>model==3?.22f:model==4?.30f:0f;
    public static float GunCoolRate(int model)=>model==3?.22f:model==4?.26f:.24f;
    public int MaxMissiles {get;private set;}=3;
    public int MaxGun {get;private set;}=-1;
    public int Gun {get;private set;}=-1;
    public bool Empty => Gun==0 || (MaxMissiles>0 && Missiles==0) || Flares==0;
    public string GunLabel=>Gun<0?"UNLIMITED":Gun+" / "+MaxGun;
    public string MissileLabel=>MaxMissiles<=0?JetSpec.Capacity(MaxMissiles):Missiles+" / "+MaxMissiles;
    public float Heat {get;private set;}
    public bool Overheated {get;private set;}
    public float MissileCooldown {get;private set;}
    readonly Dictionary<int,(int gun,int missiles)> saved=new Dictionary<int,(int,int)>();
    int active=-1,railCursor;
    public void Configure(int index){
        if(active>=0)saved[active]=(Gun,Missiles);
        active=index;
        var s=JetSpec.Fleet[index];
        MaxGun=s.gun;MaxMissiles=s.aam;
        Gun=MaxGun;Missiles=MaxMissiles;
        if(saved.TryGetValue(index,out var left)){Gun=left.gun;Missiles=left.missiles;}
        Target=null;Lock=0;railCursor=0;
        BindRails();
    }
    public float RearmProgress {get;private set;}
    public bool Full => Gun==MaxGun && Missiles==MaxMissiles && Flares==MaxFlares;
    bool rightGun;
    public int Missiles {get;private set;}
    public int Kills {get;private set;}
    public float Lock {get;private set;}
    public Transform Target {get;private set;}
    public float Hit {get;private set;}
    public float KillFlash {get;private set;}
    public float lockSeconds=1.2f, lockRange=900, lockCone=9;
    public float missileSpeed=TunedMissileSpeed, missileTurnAccel=TunedMissileTurnAccel, missileLifetime=14;
    public float MissileTurnRateDegrees=>missileTurnAccel/Mathf.Max(1f,missileSpeed)*Mathf.Rad2Deg;
    [Range(0,1)] public float flareChance=.65f;
    public int Flares {get;private set;}
    public bool Incoming => threat!=null && threat.goal==transform;
    public bool Diverted => threat!=null && threat.goal && threat.goal!=transform;
    public string Defense {get;private set;}
    float flareWait,alarm,notice;
    Shot threat;
    class Decoy {
        public Transform body;
        public Vector3 velocity;
        public float age,trail;
    }
    readonly List<Decoy> decoys=new List<Decoy>();
    public const float SightRange=320;
    JetFlight jet;
    float cooldown,beep;
    readonly List<MeshRenderer> rails=new List<MeshRenderer>();
    readonly List<Transform> targets=new List<Transform>();
    readonly Dictionary<Transform,int> health=new Dictionary<Transform,int>();
    class Shot {
        public Transform body,goal;
        public float age,puff;
        public bool guided;
        public Vector3 lastGoal,targetVelocity;
        public bool hasLast,lead=true;
    }
    readonly List<Shot> shots=new List<Shot>();
    readonly List<Material> paints=new List<Material>();
    Transform range;
    AudioSource sound;
    AudioClip gun,launch,bang,tick,ready;
    Material tracer,flame,smoke;
    bool tap;
#if JET_QA
    public bool TriggerQueuedForTest=>tap;
    public void ArmTriggerForTest(){tap=true;}
    int qaGunShots,qaLaunches;
    public int GunShotsForTest=>qaGunShots;
    public int LaunchesForTest=>qaLaunches;
    public void LaunchForTest()=>Launch();
#endif
    Material Ink(Color c){
        var m=new Material(Resources.Load<Shader>("Tracer"));m.color=c;paints.Add(m);return m;
    }
    public void Setup(){
        // Scenes/prefabs serialized the legacy balance values; enforce the tuned
        // numbers so player, AI and practice-range missiles all use them.
        missileSpeed=TunedMissileSpeed;missileTurnAccel=TunedMissileTurnAccel;
        jet=GetComponent<JetFlight>();
        BindRails();
        FillStores();
        tracer=Ink(new Color(1,.89f,.32f));flame=Ink(new Color(1,.32f,.055f));smoke=Ink(new Color(.83f,.87f,.89f));
        if(Application.isPlaying){
            sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;
            gun=Tone(100,.105f,.7f);launch=Tone(170,.57f,.82f);bang=Tone(68,.75f,.65f);
            tick=Tone(700,.09f,0);ready=Tone(1140,.23f,0);
        }
        ResetRange();
    }
    public int Score {get;set;}
    bool awaitingFlight;
    public void BindRails(){
        rails.Clear();
        foreach(var m in GetComponentsInChildren<MeshRenderer>())
            if(m.name.StartsWith("Missile"))rails.Add(m);
        // Third round on the centreline, fired before the two wing stores.
        if(MaxMissiles==5 && rails.Count==2){
            for(int k=0;k<2;k++){
                var rail=rails[k];
                var extra=Instantiate(rail,rail.transform.parent);
                extra.name="Missile.Outer"+k;
                var point=transform.InverseTransformPoint(rail.transform.position);
                point.x+=Mathf.Sign(point.x)*2.4f;point.z-=.7f;
                extra.transform.position=transform.TransformPoint(point);
                rails.Add(extra);
                foreach(var p in transform.GetChild(0).GetComponentsInChildren<MeshRenderer>()){
                    if(!p.name.StartsWith("Pylon.") || Mathf.Sign(transform.InverseTransformPoint(p.transform.position).x)!=Mathf.Sign(point.x))continue;
                    var mount=Instantiate(p,p.transform.parent);
                    mount.name="OuterMount";mount.transform.position+=extra.transform.position-rail.transform.position;break;
                }
            }
        }
        if(rails.Count==2 || rails.Count==4){
            var center=Instantiate(rails[0],rails[0].transform.parent);
            center.name="Missile.Center";
            center.transform.position=transform.TransformPoint(0,-1.16f,0);
            rails.Add(center);
        }
        foreach(var m in transform.GetChild(0).GetComponentsInChildren<MeshRenderer>())
            if(m.name.StartsWith("Pylon"))m.enabled=MaxMissiles!=0;
        RefreshRails();
    }
    void RefreshRails(){
        for(int i=0;i<rails.Count;i++)rails[i].enabled=Missiles<0 || i<Missiles;
    }
    void Start(){Setup();}
    static AudioClip Tone(float freq,float time,float noise){
        int count=(int)(time*22050);var samples=new float[count];var random=new System.Random(21);
        float rumble=0;
        for(int i=0;i<count;i++){
            float t=i/22050f,u=t/time;
            rumble=.68f*rumble+.32f*((float)random.NextDouble()*2-1);
            samples[i]=Mathf.Lerp(Mathf.Sin(t*freq*6.283f*(1-u*noise*.5f)),rumble,noise)*Mathf.Exp(-4*u)*Mathf.Min(1,t*800);
        }
        var clip=AudioClip.Create("JetFX",count,1,22050,false);clip.SetData(samples,0);return clip;
    }
    void Play(AudioClip clip,float volume){if(sound && clip)sound.PlayOneShot(clip,volume);}
    static void Remove(Object obj){
        if(!obj)return;
        if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);
    }
    void OnDestroy(){
        Remove(range?range.gameObject:null);
        foreach(var m in paints)Remove(m);
        foreach(var c in new[]{gun,launch,bang,tick,ready})Remove(c);
    }
    void FillStores(){
        Flares=MaxFlares;Missiles=MaxMissiles;Gun=MaxGun;
        Heat=0;Overheated=false;MissileCooldown=0;
        RefreshRails();
        RearmProgress=0;
    }
    public void Service(float dt,bool held){
        if(!jet.OnFoot || !GetComponent<GroundCrew>().AtDepot || !held || Full){RearmProgress=0;return;}
        RearmProgress+=dt/2f;
        if(RearmProgress>=1){FillStores();Play(ready,.14f);}
    }
    public void ClearRange(){ResetRange(true);if(Sortie.Live)FillStores();}
    public void ResetRange(bool wait=false){
        if(range){range.gameObject.SetActive(false);Remove(range.gameObject);}
        range=new GameObject("Gunnery range").transform;
        RearmProgress=0;flareWait=alarm=notice=0;Defense="";threat=null;decoys.Clear();
        shots.Clear();targets.Clear();health.Clear();
        Kills=0;Target=null;Lock=Hit=KillFlash=cooldown=beep=0;tap=false;
        Heat=0;Overheated=false;MissileCooldown=0;
        if(Sortie.Instance){awaitingFlight=false;return;}
        awaitingFlight=wait || jet.Grounded;
        if(awaitingFlight)return;
        for(int i=0;i<3;i++){
            var t=Instantiate(transform.GetChild(0),range,false);
            t.rotation=Quaternion.Euler(0,jet.Heading.eulerAngles.y,0);
            t.position=transform.position+t.rotation*new[]{new Vector3(0,0,295),new Vector3(-56,24,470),new Vector3(86,-15,540)}[i];
            if(transform.position.y<80)t.position+=Vector3.up*55;
            foreach(var mesh in t.GetComponentsInChildren<MeshRenderer>()){
                if(!mesh.name.StartsWith("Missile") && !mesh.name.StartsWith("Pylon"))mesh.enabled=true;
                var slots=mesh.sharedMaterials;
                for(int k=0;k<slots.Length;k++){
                    var key=slots[k].name;
                    if(key!="Blue" && key!="Snow" && key!="Fire")continue;
                    var block=new MaterialPropertyBlock();
                    block.SetColor("_Color",key=="Snow"?new Color(.36f,.4f,.47f):new Color(.95f,.065f,.025f));
                    mesh.SetPropertyBlock(block,k);
                }
            }
            targets.Add(t);health[t]=100;
        }
    }
    Transform Cube(Vector3 pos,Vector3 size,Material m){
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.GetComponent<Collider>().enabled=false;
        o.GetComponent<Renderer>().sharedMaterial=m;
        o.transform.SetParent(range,false);o.transform.position=pos;o.transform.localScale=size;return o.transform;
    }
    void Spark(Vector3 p,bool kill){
        if(!Application.isPlaying)return;
        for(int n=0;n<(kill?26:4);n++){
            var o=Cube(p+Random.insideUnitSphere*(kill?6:1),Vector3.one*Random.Range(.7f,kill?4:.95f),n%2==0?tracer:flame);
            var rb=o.gameObject.AddComponent<Rigidbody>();rb.velocity=Random.insideUnitSphere*(kill?23:10);
            Destroy(o.gameObject,Random.Range(.15f,kill?.82f:.28f));
        }
    }
    public void DistantExplosion(Vector3 point){Spark(point,true);}
    public void Explosion(){
        Spark(transform.position,true);Play(bang,.85f);
        Target=null;Lock=0;
    }
    void Fire(){
        if(Gun==0)return;
        if(Gun>0)Gun--;
#if JET_QA
        qaGunShots++;
#endif
        rightGun=!rightGun; Play(gun,.38f);
        var p=transform.position+transform.forward*7+transform.right*(rightGun?.85f:-.85f);
        var b=Cube(p,new Vector3(.23f,.23f,9),tracer);
        b.forward=(transform.position+transform.forward*SightRange-p).normalized;
        shots.Add(new Shot{body=b});
    }
    void Launch(){
        if(Missiles==0 || rails.Count==0)return;
        if(MaxMissiles<0 && MissileCooldown>0)return;
        var rail=Missiles<0?rails[railCursor++%rails.Count]:rails[--Missiles];
        if(Missiles>=0)rail.enabled=false;
        var b=Instantiate(rail.gameObject,rail.transform.position,rail.transform.rotation,range);
        b.GetComponent<MeshRenderer>().enabled=true;
        var carrier=new GameObject("AAM").transform;carrier.SetParent(range);
        carrier.SetPositionAndRotation(b.transform.position,transform.rotation);
        b.transform.localScale=rail.transform.lossyScale;b.transform.SetParent(carrier,true);
        var exhaust=Cube(carrier.position-carrier.forward*2,Vector3.one*.68f,flame);exhaust.SetParent(carrier,true);
#if JET_QA
        qaLaunches++;
#endif
        if(MaxMissiles<0)MissileCooldown=UnlimitedMissileCooldown;
        shots.Add(new Shot{body=carrier,goal=Target,guided=true});Play(launch,.58f);
    }
    bool Visible(Transform t,out float angle){
        Vector3 delta=t.position-transform.position;
        angle=Vector3.Angle(transform.forward,delta);
        return delta.sqrMagnitude<lockRange*lockRange && angle<=lockCone && !Physics.Linecast(transform.position,t.position);
    }
    void Track(float dt,bool held,bool released){
        if(jet.Grounded || jet.Crashed || Missiles==0 || (!held && !released)){
            Target=null;Lock=0;return;
        }
        if(!Target || !health.ContainsKey(Target) || !Visible(Target,out _)){
            Target=null;Lock=beep=0;
            float best=float.MaxValue;
            foreach(var t in targets)if(health.ContainsKey(t) && (!Sortie.Live || Sortie.Instance.Enemy(t)) && Visible(t,out float angle) && angle<best){
                Target=t;best=angle;
            }
        }
        if(released){
            if(Target && Lock>=1)Launch();
            Target=null;Lock=0;return;
        }
        if(!Target)return;
        float old=Lock;Lock=Mathf.Clamp01(Lock+dt/lockSeconds);
        if(old<1 && Lock==1)Play(ready,.14f);
        else if(Lock<1 && (beep-=dt)<=0){Play(tick,.1f);beep=.32f-.2f*Lock;}
    }
    // Optional rear attack in the practice range. Shares the live missile flight model.
    public void Practice(){
        if(threat!=null || jet.Crashed || jet.Grounded)return;
        Vector3 p=transform.position-transform.forward*220;
        if(p.y<2 || Physics.Linecast(p,transform.position)){Message("PATH BLOCKED");return;}
        var body=Cube(p,new Vector3(.55f,.55f,3.4f),smoke);
        body.rotation=transform.rotation;
        var tail=Cube(p-transform.forward*1.9f,Vector3.one*.65f,flame);tail.SetParent(body,true);
        threat=new Shot{body=body,goal=transform,guided=true};
        shots.Add(threat);alarm=0;notice=0;Defense="";
    }
    void Message(string text){Defense=text;notice=1.8f;}
    public void DropFlares(){
        if(Flares==0 || flareWait>0 || jet.Crashed || jet.Grounded)return;
        if(Sortie.Live)Sortie.Instance.Burst();
        Flares--;flareWait=.65f;Play(launch,.23f);
        int side=Random.value<.5f?-1:1;
        Transform lure=null;
        for(int i=-1;i<=1;i+=2){
            var p=transform.TransformPoint(i*2,-1,-6);
            var o=Cube(p,Vector3.one*.65f,tracer);
            decoys.Add(new Decoy{body=o,velocity=transform.forward*(jet.Speed*.55f)+transform.right*(i*24)-transform.up*9});
            if(i==side)lure=o;
        }
        // One roll per missile per burst. Never roll again on subsequent frames.
        foreach(var s in shots){
            if(!s.guided || s.goal!=transform)continue;
            if(flareChance>=1 || Random.value<flareChance+.04f*Sortie.Level(5)){s.goal=lure;s.lead=false;}
        }
    }
    public void RemoteBurst(Transform t,int level){
        if(!t)return;
        var flare=Cube(t.position-t.forward*6,Vector3.one*.7f,tracer);
        decoys.Add(new Decoy{body=flare,velocity=t.forward*50+t.right*20});
        foreach(var s in shots)if(s.guided && s.goal==t && Random.value<flareChance+.04f*level){s.goal=flare;s.lead=false;}
    }
    float warning;
    public void Warn(){warning=.32f;}
    public bool RemoteWarning=>warning>0;
    public int attacker=-1;
    public void BotLaunch(int i,Vector3 origin){
        if(threat!=null||jet.Crashed||jet.Grounded)return;
        var body=Cube(origin,new Vector3(.55f,.55f,3.4f),smoke);
        body.forward=transform.position-origin;
        var tail=Cube(origin-body.forward*1.9f,Vector3.one*.65f,flame);tail.SetParent(body,true);
        threat=new Shot{body=body,goal=transform,guided=true};
        shots.Add(threat);attacker=i;alarm=notice=0;Defense="";
    }
    public void Tracer(Vector3 start,Vector3 end){
        var delta=end-start;
        var o=Cube(start+delta*.5f,new Vector3(.3f,.3f,delta.magnitude),tracer);
        o.forward=delta;Destroy(o.gameObject,.06f);
    }
    void Countermeasures(float dt){
        flareWait-=dt;warning-=dt;
        if((notice-=dt)<=0)Defense="";
        if(Incoming && (alarm-=dt)<=0){
            alarm=Mathf.Lerp(.11f,.38f,Vector3.Distance(threat.body.position,transform.position)/220);
            Play(tick,.25f);
        }
        for(int i=decoys.Count-1;i>=0;i--){
            var d=decoys[i];d.age+=dt;
            d.velocity+=dt*(Vector3.down*9.81f-d.velocity*.8f);
            d.body.position+=d.velocity*dt;
            d.body.localScale=Vector3.one*Mathf.Lerp(.8f,.15f,d.age/3);
            if(Application.isPlaying && (d.trail-=dt)<=0){
                d.trail=.035f;
                var ember=Cube(d.body.position,Vector3.one*.33f,flame);
                Destroy(ember.gameObject,.28f);
            }
            if(d.age>3 || d.body.position.y<0){
                foreach(var s in shots)if(s.goal==d.body)s.goal=null;
                Remove(d.body.gameObject);decoys.RemoveAt(i);
            }
        }
    }
    public void Register(Transform t,bool active){
        if(!targets.Contains(t))targets.Add(t);
        if(active)health[t]=100;else health.Remove(t);
    }
    public bool IsGuidedAt(Transform t){
        foreach(var s in shots)if(s.guided&&s.goal==t&&s.age<4f)return true;
        return false;
    }
#if JET_QA
    public void LaunchAtForTest(Transform goal){Target=goal;Launch();}
#endif
    public void Forget(Transform t){targets.Remove(t);health.Remove(t);}
    void FlyShots(float dt){
        for(int i=shots.Count-1;i>=0;i--){
            var s=shots[i];var b=s.body;s.age+=dt;
            if(s.guided){
                if(s.goal && s.goal.gameObject.activeInHierarchy){
                    if(Sortie.Live && s!=threat)Sortie.Instance.Alert(s.goal);
                    Vector3 goalPos=s.goal.position;
                    if(s.lead){
                        if(s.hasLast&&dt>0f)s.targetVelocity=Vector3.ClampMagnitude((goalPos-s.lastGoal)/dt,360f);
                        s.lastGoal=goalPos;s.hasLast=true;
                    }
                    Vector3 intercept=goalPos;
                    if(s.lead){
                        float flight=Mathf.Clamp(Vector3.Distance(goalPos,b.position)/Mathf.Max(1f,missileSpeed),0f,1.2f);
                        intercept+=s.targetVelocity*(flight*MissileLeadGain);
                    }
                    var aim=intercept-b.position;
                    if(Vector3.Angle(b.forward,aim)>55)s.goal=null;
                    else b.forward=Vector3.RotateTowards(b.forward,aim.normalized,dt*missileTurnAccel/missileSpeed,0);
                }
                if(Application.isPlaying && (s.puff-=dt)<=0){
                    s.puff=.017f;
                    var puff=Cube(b.position-b.forward*2.3f,Vector3.one*.7f,smoke);
                    Destroy(puff.gameObject,.38f);
                }
            }
            if(!s.guided && Sortie.Level(1)>0){
                float best=3;Vector3 aim=b.forward;
                foreach(var t in targets)if(health.ContainsKey(t) && Sortie.Instance.Enemy(t)){
                    var offset=t.position-b.position;
                    float angle=Vector3.Angle(b.forward,offset);
                    if(angle<best){aim=offset.normalized;best=angle;}
                }
                b.forward=Vector3.RotateTowards(b.forward,aim,.8f*Sortie.Level(1)*Mathf.Deg2Rad*dt,0);
            }
            float step=dt*(s.guided?missileSpeed:GunBulletSpeed);
            bool wall=Physics.Raycast(b.position,b.forward,out var hit,step);
            float nearest=wall?hit.distance:step;
            if(s==threat){
                bool Near(Vector3 point,float radius){
                    var delta=point-b.position;
                    float along=Vector3.Dot(delta,b.forward);
                    if(wall && along>nearest)return false;
                    return (delta-b.forward*Mathf.Clamp(along,0,nearest)).sqrMagnitude<=radius*radius;
                }
                bool hitJet=Near(transform.position,6);
                bool hitFlare=Diverted && Near(s.goal.position,4);
                b.position+=b.forward*nearest;
                if(hitJet || hitFlare || wall || b.position.y<0 || s.age>missileLifetime || !s.goal){
                    if(hitJet || hitFlare){Spark(b.position,true);Play(bang,.5f);}
                    if(hitJet && Sortie.Live)Sortie.Instance.BotHit(attacker);
                    Message(hitJet?(Sortie.Live?"MISSILE HIT":"TRAINING HIT"):hitFlare?"FLARE HIT":"EVADED");
                    Remove(b.gameObject);shots.RemoveAt(i);threat=null;
                }
                continue;
            }
            Transform victim=null;
            foreach(var t in targets){
                if(!health.ContainsKey(t))continue;
                var gap=t.position-b.position;
                float along=Mathf.Clamp(Vector3.Dot(gap,b.forward),0,nearest);
                if((gap-b.forward*along).sqrMagnitude>(s.guided?36:16))continue;
                if(wall && Vector3.Dot(gap,b.forward)>hit.distance)continue;
                victim=t;nearest=along;
            }
            b.position+=b.forward*nearest;
            if(victim && Sortie.Live){var fs=JetSpec.Fleet[Mathf.Clamp(active,0,JetSpec.Fleet.Length-1)];Sortie.Instance.Impact(victim,s.guided?fs.missileDamage:fs.gunDamage,s.guided?"missile":"gun");Hit=.15f;Spark(b.position,s.guided);}
            else if(victim){
                health[victim]-=s.guided?100:20;Hit=.15f;
                if(health[victim]<=0){
                    Kills++;Score+=100;KillFlash=1.1f;health.Remove(victim);victim.gameObject.SetActive(false);
                    Spark(victim.position,true);Play(bang,.65f);
                }else Spark(b.position,false);
            }
            if(wall || victim || b.position.y<0 || s.age>(s.guided?missileLifetime:1.35f)){
                Remove(b.gameObject);shots.RemoveAt(i);
            }
        }
    }
    void Update(){
        if(Sortie.Block)return;
        if(!Sortie.Instance && Input.GetKeyDown(KeyCode.R)){ResetRange();return;}
        if(!Sortie.Instance && Input.GetKeyDown(KeyCode.G))Practice();
        if(Input.GetKeyDown(KeyCode.C))DropFlares();
        if(Input.GetMouseButtonDown(0))tap=true;
        Track(Time.deltaTime,Input.GetMouseButton(1),Input.GetMouseButtonUp(1));
    }
    void FixedUpdate(){
        if(Sortie.InMenu){Tick(Time.fixedDeltaTime,false);tap=false;return;}
        if(Sortie.Block)return;

        Tick(Time.fixedDeltaTime,tap || Input.GetMouseButton(0));tap=false;
    }
    public void Tick(float dt,bool trigger){
        if(awaitingFlight && !jet.Grounded && !jet.Crashed && !jet.OnFoot)ResetRange();
        Hit=Mathf.Max(0,Hit-dt);KillFlash=Mathf.Max(0,KillFlash-dt);
        for(int i=0;i<targets.Count;i++){
            var t=targets[i];if(!health.ContainsKey(t))continue;
            if(!Sortie.Instance)t.position+=t.forward*(82+i*4)*dt;
        }
        cooldown=Mathf.Max(0,cooldown-dt);
        MissileCooldown=Mathf.Max(0,MissileCooldown-dt);
        bool wants=trigger && Gun!=0 && !jet.Crashed && !jet.Grounded && !jet.OnFoot;
        float rate=GunHeatRate(active),cool=GunCoolRate(active);
        if(rate>0){
            if(Overheated){
                Heat=Mathf.Max(0,Heat-cool*dt);
                if(Heat<=OverheatRecovery)Overheated=false;
            }else if(wants){
                Heat=Mathf.Min(1,Heat+rate*dt);
                if(Heat>=1)Overheated=true;
            }else Heat=Mathf.Max(0,Heat-cool*dt);
        }else{
            Heat=Mathf.Max(0,Heat-cool*dt);
            if(Overheated&&Heat<=OverheatRecovery)Overheated=false;
        }
        if(wants && cooldown<=0 && !(MaxGun<0&&Overheated)){Fire();cooldown=.06f;}
        Countermeasures(dt);
        FlyShots(dt);
    }
#if UNITY_EDITOR
    public void AimTest(float dt,bool held,bool released)=>Track(dt,held,released);
#endif
}
