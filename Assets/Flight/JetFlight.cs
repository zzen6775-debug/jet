using UnityEngine;

public class JetFlight : MonoBehaviour
{
    public float cruise = 100, maximum = 175;
    public float pitchRate = 37, turnRate = 32;
    float baseLimit=163.3f;
    public float BoostLimit=>baseLimit*(1+.02f*Sortie.Level(0));
    public void HitBy(int amount,bool fatal){if(Crashed)return; Health=Mathf.Max(0,Health-amount);if(fatal||Health<=0)Explode();}
    float boostAccel=10;
    public void Tune(JetSpec spec){
        float fraction=MaxHealth>0?Mathf.Clamp01(Health/MaxHealth):1f;
        MaxHealth=spec.hp;Health=fraction*MaxHealth;
        cruise=spec.cruise;baseLimit=spec.boost;maximum=baseLimit+12;
        boostAccel=spec.accel;turnRate=spec.turn*1.5f;pitchRate=turnRate*37f/32f;
    }
    public float Speed {get; private set;}
    public float Fuel {get; private set;}
    [Min(1)] public float fullControlKmh=270;
    public float ControlScale => Mathf.Clamp01(Speed*3.6f/Mathf.Max(1,fullControlKmh));
    public bool Crashed {get; private set;}
    public bool TurningBack {get;private set;}
    public bool PowerCut {get;private set;}
    float returnYaw;
    public bool Boosting {get; private set;}
    public bool Braking {get; private set;}
    public Quaternion Heading => Quaternion.Euler(pitch,yaw,0);
    float pitch,yaw,bank;
    Vector3 direction;
 static readonly Vector3 spawn = WorldLayout.ScalePoint(new Vector3(0,230,-1050));

    // Only change the hot core and flame slots, never the shared wing paint.
    readonly System.Collections.Generic.List<(Renderer mesh,int slot,Color original,bool core)> outlets
        = new System.Collections.Generic.List<(Renderer,int,Color,bool)>();
    MaterialPropertyBlock tint;
    float glow=1;
    void Awake(){ Restart(); InitOutlets(); }
    public int InitOutlets()
    {
        outlets.Clear();
        tint=new MaterialPropertyBlock();
        foreach(var mesh in GetComponentsInChildren<MeshRenderer>()){
            if(!mesh.name.StartsWith("Nozzle"))continue;
            var slots=mesh.sharedMaterials;
            for(int i=0;i<slots.Length;i++){
                var m=slots[i];
                if(m.name=="Hot" || m.name=="Fire")
                    outlets.Add((mesh,i,m.color,m.name=="Hot"));
            }
        }
        return outlets.Count;
    }
    void LateUpdate() => UpdateGlow(Time.deltaTime);
    public void UpdateGlow(float dt)
    {
        float target=Crashed || PowerCut || Fuel<=0 ? -1 : Braking ? 0 : Boosting ? 2 : 1;
        glow=Mathf.MoveTowards(glow,target,dt*6);
        foreach(var o in outlets){
            var gain=o.core?new Color(.75f,.54f,.42f,0):new Color(.48f,.29f,.055f,0);
            var c=glow<0?Color.Lerp(o.original,new Color(.12f,.095f,.09f),-glow):
                o.original+gain*glow+new Color(0,.06f,.25f,0)*Mathf.Max(0,glow-1);
            tint.SetColor("_Color",c);
            o.mesh.SetPropertyBlock(tint,o.slot);
        }
    }
    [Header("Handling")]
    public float rampSeconds=.85f;
    float pitchInput,turnInput;
    float Ramp(float value,float command,float dt){
        float duration=command==0 || command*value<0 ? .24f : rampSeconds;
        return Mathf.MoveTowards(value,command,dt/Mathf.Max(.01f,duration));
    }
    [Header("Landing")]
    public float safeKmh=270, safeAngle=8, damagePerKmh=.45f, damagePerDegree=3;
    public float takeoffKmh=216;
    const float Clearance=1.65f;
    public float Health {get;private set;}=100f;
    public float MaxHealth {get;private set;}=100f;
    public int WingDamage {get;private set;}
    public int EngineDamage {get;private set;}
    public int TankDamage {get;private set;}
    public int LastHitModule {get;private set;}=-1;
    public const float TankLightLeak=.0015f,TankHeavyLeak=.0045f;
    public float EngineFactor => EngineDamage>=2?.55f:EngineDamage==1?.80f:1f;
    public float WingAuthority => WingDamage>=2?.65f:WingDamage==1?.82f:1f;
    public float LandingLoss {get;private set;}
    public float LandingAngle => Mathf.Asin(Mathf.Clamp01(-direction.y))*Mathf.Rad2Deg;
    public bool Grounded {get;private set;}
    public bool OnRunway {get;private set;}
    public bool Parked => OnRunway && Speed<.01f;
    public bool LiftReady => Grounded && Speed*3.6f>=takeoffKmh;
    public float Damage(float kmh,float degrees){
        return Mathf.Max(0,kmh-safeKmh)*damagePerKmh+Mathf.Max(0,degrees-safeAngle)*damagePerDegree;
    }
    public void SyncDamage(float hp,bool fatal,int wing,int engine,int tank,int lastModule){
        if(Crashed)return;
        WingDamage=Mathf.Clamp(wing,0,2);EngineDamage=Mathf.Clamp(engine,0,2);TankDamage=Mathf.Clamp(tank,0,2);LastHitModule=lastModule;
        Health=Mathf.Clamp(hp,0,MaxHealth);
        if(fatal||Health<=0){Health=0;Explode();}
    }
    public void SyncHealth(float hp,bool fatal)=>SyncDamage(hp,fatal,WingDamage,EngineDamage,TankDamage,LastHitModule);
    public void RepairAtField(){
        if(Crashed)return;
        Health=MaxHealth;WingDamage=EngineDamage=TankDamage=0;LastHitModule=-1;LandingLoss=0;
    }
    public void EjectWreck(){
        if(Crashed)return;
        Health=0;Crashed=true;Speed=0;Grounded=OnRunway=Boosting=Braking=false;
        if(Application.isPlaying){
            GetComponent<JetWeapons>()?.Explosion();
            transform.GetChild(0).gameObject.SetActive(false);
        }
    }
    public void ParkAt(Vector3 pos,float facing){
        Restart();Grounded=true;OnRunway=true;Speed=0;yaw=facing;
        direction=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));
    }
#if JET_QA
    public void SetGroundedForTest(Vector3 pos,bool onRunway){Grounded=true;OnRunway=onRunway;Speed=0;transform.position=pos;}
    public void SetFuelForTest(float value){Fuel=Mathf.Clamp01(value);}
#endif
    static bool Surface(RaycastHit hit){
        if(hit.normal.y<.95f)return false;
        switch(hit.collider.name){
            case "Runway": case "Field": case "Beach": case "Terrace": return true;
            default:return false;
        }
    }
    void Explode(){
        Crashed=true; Health=Speed=0;
        Grounded=OnRunway=Boosting=Braking=false;
        if(Application.isPlaying){
            GetComponent<JetWeapons>()?.Explosion();
            transform.GetChild(0).gameObject.SetActive(false);
        }
    }
    public void WorldDamage(float amount,bool lethal=false){
        if(Crashed)return;
        bool dies=lethal||(amount>0&&amount>=Health);
        if(amount<=0&&!dies)return;
        Health=Mathf.Max(0,Health-amount);
        if(dies){Health=0;Explode();}
        if(Sortie.Live&&Sortie.Instance)Sortie.Instance.ReportEnvironmentLoss(Mathf.Max(0,amount),dies);
    }
    void Contact(RaycastHit hit){
        LandingLoss=Damage(Speed*3.6f,LandingAngle);
        if(LandingLoss>0)WorldDamage(LandingLoss,LandingLoss>=Health);
        if(Crashed)return;
        Grounded=true;OnRunway=hit.collider.name=="Runway";
        pitch=bank=turnInput=pitchInput=0;
        transform.SetPositionAndRotation(hit.point+Vector3.up*Clearance,Heading);
        direction=transform.forward;
        if(Sortie.Live&&Sortie.Instance)Sortie.Instance.OnLocalTouchdown();
    }
    readonly Collider[] branches=new Collider[24];
    public float TreeDamage(float speed)=>speed*.58f;
    void CheckTrees(Vector3 p){
        if(p.y>38 || Speed<=0)return;
        var count=Physics.OverlapBoxNonAlloc(p,new Vector3(wingHalfSpan,1.4f,3.4f),branches,transform.rotation,1<<2);
        for(int i=0;i<count;i++){
            var tree=branches[i];
            if(!tree.name.StartsWith("Tree"))continue;
            tree.gameObject.SetActive(false);
            WorldDamage(TreeDamage(Speed));
            if(Crashed)return;
        }
    }
    void GroundStep(float dt,float nose,float steer,bool boost,bool brake){
        if(Sortie.Live && Speed<.01f && Sortie.Instance.Holding)boost=false;
        Braking=brake;
        Boosting=boost && !brake && Fuel>0 && EngineDamage<2;
        Fuel=Mathf.Max(0,Fuel-dt*(1-.06f*Sortie.Level(3))/(Boosting?180:1200));
        if(TankDamage>0)Fuel=Mathf.Max(0,Fuel-dt*(TankDamage>=2?TankHeavyLeak:TankLightLeak));
        Speed=Mathf.Clamp(Speed+dt*(brake?-22*(1+.08f*Sortie.Level(4)):Boosting?(boostAccel+5)*EngineFactor:-2),0,maximum+BoostLimit-baseLimit);
        turnInput=Ramp(turnInput,steer,dt);
        yaw+=turnInput*Mathf.Min(Speed*5,32)*dt*Mathf.Lerp(1,.28f,Speed/65);
        direction=Heading*Vector3.forward;
        transform.rotation=Heading;
        if(LiftReady && nose<0 && !brake){
            Grounded=OnRunway=false;
            pitch=-3;pitchInput=-.15f;turnInput=0;
            transform.rotation=Heading;direction=transform.forward;
            transform.position+=direction*Speed*dt;
            return;
        }
        var p=transform.position+direction*Speed*dt;
        CheckTrees(p);if(Crashed)return;
        if(Speed>0 && Physics.SphereCast(transform.position,.95f,direction,out var obstacle,Speed*dt+1.5f)
             && !Surface(obstacle)){WorldDamage(0,true);return;}
        if(!Physics.Raycast(p+Vector3.up,Vector3.down,out var floor,Clearance+1.8f) || !Surface(floor)){
            WorldDamage(0,true);return;
        }
        p.y=floor.point.y+Clearance;
        transform.position=p;OnRunway=floor.collider.name=="Runway";
    }
    public float wingHalfSpan=5.8f;
    public void ParkHome(){
        Restart();Grounded=OnRunway=true;Speed=0;
        yaw=Sortie.BaseZ<WorldLayout.CenterZ?0:180;
        transform.SetPositionAndRotation(Sortie.Live?Sortie.Instance.MyParking:new Vector3(-16,10.15f,WorldLayout.HomeBlue-3.7f),Heading);
        direction=transform.forward;
    }
    public bool OnFoot {get; set;}
    public void Refuel(float dt){
        if(OnFoot && Grounded && Speed<.01f)Fuel=Mathf.Clamp01(Fuel+dt/12);
    }
    public void GroundTest(){
        Restart();Grounded=OnRunway=true;Fuel=.35f;Speed=0;
        transform.position=new Vector3(20,10.15f,WorldLayout.HomeBlue-4f);
    }
    public void Restart()
    {
        PowerCut=TurningBack=false;
        Grounded=OnRunway=false;Health=MaxHealth;WingDamage=EngineDamage=TankDamage=0;LastHitModule=-1;LandingLoss=turnInput=pitchInput=0;
        if(Application.isPlaying)transform.GetChild(0).gameObject.SetActive(true);
        transform.SetPositionAndRotation(spawn,Quaternion.identity);
        Speed=cruise; Fuel=1; Braking=Crashed=Boosting=false;
        yaw=pitch=bank=0; direction=Vector3.forward;
    }
    void Update()
    {
        if(Sortie.Block)return;
        if(!Sortie.Instance && Input.GetKeyDown(KeyCode.R)) Restart();
        if(!Sortie.Instance && Input.GetKeyDown(KeyCode.Escape) && GetComponent<FleetDesk>()?.Open!=true) Application.Quit();
    }
    static float Key(KeyCode key) => Input.GetKey(key)?1:0;
    void FixedUpdate()
    {
        #if JET_QA
        if(Sortie.Live && Sortie.Instance.ReviewFlight){Step(Time.fixedDeltaTime,0,0,true,false);return;}
        #endif
        if(Sortie.InMenu){Step(Time.fixedDeltaTime,0,0,false,false);return;}
        if(Sortie.Block)return;
        Step(Time.fixedDeltaTime,Key(KeyCode.S)-Key(KeyCode.W),Key(KeyCode.D)-Key(KeyCode.A),
            Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift),Input.GetKey(KeyCode.Space));
    }
    public void Step(float dt,float nose,float steer,bool boost,bool brake)
    {
        if(Crashed || OnFoot) return;
        if(Grounded){GroundStep(dt,nose,steer,boost,brake);return;}
        if(transform.position.y>=Airspace.Ceiling)PowerCut=true;
        if(transform.position.y<=Airspace.RestartHeight)PowerCut=false;
        Braking=brake;
        Boosting=!PowerCut && boost && !brake && Fuel>0 && EngineDamage<2;
        if(!PowerCut)Fuel=Mathf.Max(0,Fuel-dt*(1-.06f*Sortie.Level(3))/(Boosting?180f:300f));
        if(TankDamage>0)Fuel=Mathf.Max(0,Fuel-dt*(TankDamage>=2?TankHeavyLeak:TankLightLeak));
        float thrust=(PowerCut||Fuel<=0?0:Boosting?6+boostAccel:6)*EngineFactor;
        float drag=6*Mathf.Pow(Speed/cruise,2)+Mathf.Abs(bank)*.026f;
        if(Boosting && Speed>cruise){
            float fraction=(Speed*Speed-cruise*cruise)/(BoostLimit*BoostLimit-cruise*cruise);
            drag=6+boostAccel*fraction+Mathf.Abs(bank)*.026f;
        }
        // Pilot authority is continuous. Neither pitch nor yaw is forced at low speed.
        float control=ControlScale*WingAuthority;
        turnInput=Ramp(turnInput,steer,dt);
        pitchInput=Ramp(pitchInput,nose,dt);
        bank=Mathf.MoveTowards(bank,-turnInput*58*control,dt*110);
        if(!TurningBack)yaw+=turnInput*turnRate*(2f/3)*(1+.04f*Sortie.Level(2))*dt*control*Mathf.Min(1,120/Mathf.Max(1,Speed));
        if(!PowerCut)pitch=Mathf.Clamp(pitch+dt*pitchInput*pitchRate*(2f/3)*(1+.04f*Sortie.Level(2))*control,-80,80);
        if(TurningBack){
            turnInput=0;
            yaw=Mathf.MoveTowardsAngle(yaw,returnYaw,145*dt);
            TurningBack=Mathf.Abs(Mathf.DeltaAngle(yaw,returnYaw))>.01f;
            var horizontal=Vector3.ProjectOnPlane(direction,Vector3.up).magnitude;
            direction=Quaternion.Euler(0,yaw,0)*new Vector3(0,direction.y,horizontal);
        }
        if(PowerCut){
            pitchInput=0;
            pitch=Mathf.MoveTowards(pitch,Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(direction.y,-1,0))*Mathf.Rad2Deg+8,12,80),65*dt);
        }
        transform.rotation=Heading*Quaternion.Euler(0,0,bank);

        // Lift offsets gravity perpendicular to the flight path. The parallel
        // component still trades airspeed for altitude in climbs and dives.
        float lift=PowerCut?0:Mathf.Clamp01(Mathf.Pow(Speed*3.6f/Mathf.Max(1,takeoffKmh),2));
        direction=Vector3.Slerp(direction,transform.forward,1-Mathf.Exp(-6*lift*dt));
        Vector3 gravity=Vector3.down*9.81f;
        Vector3 acceleration=gravity-lift*Vector3.ProjectOnPlane(gravity,direction);
        float airBrake=brake?23*(1+.08f*Sortie.Level(4))*Mathf.Clamp01(Speed*Speed/(48*48)):0;
        acceleration+=Vector3.Lerp(transform.forward,direction,lift)*thrust-direction*(drag+airBrake);
        Vector3 velocity=direction*Speed+acceleration*dt;
        Speed=Mathf.Min(velocity.magnitude,maximum+BoostLimit-baseLimit);
        if(Speed>.0001f)direction=velocity.normalized;
        Vector3 move=direction*Speed*dt;
        CheckTrees(transform.position+move);if(Crashed)return;
        if(Physics.SphereCast(transform.position,Clearance,direction,out var hit,move.magnitude)){
            if(direction.y<=0 && Surface(hit))Contact(hit);
            else WorldDamage(0,true);
            return;
        }
        if(transform.position.y+move.y<=Clearance){WorldDamage(0,true);return;}
        var next=transform.position+move;
        if(next.y>=Airspace.Ceiling){
            next.y=Airspace.Ceiling;
            PowerCut=true;Boosting=false;
            direction=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        }
        if(Airspace.Limit(ref next,out var inward) && !TurningBack){
            returnYaw=inward;TurningBack=true;
        }
        transform.position=next;
    }
}
