using UnityEngine;

public partial class Sortie {
 const int StartingCash=200;
 static int PartPrice(int level)=>50+25*level;
 static int Sign(int i)=>i<3?1:-1;
 static float Base(int i)=>i<3?0:14000;
 Vector3 Stand(int i)=>new Vector3(-44.3f,8.25f,Base(i)+Sign(i)*world.formation[i]*1.98f);
 Vector3 Parking(int i)=>new Vector3(-18*world.formation[i],10.15f,Base(i)+Sign(i)*(world.formation[i]*38-3.7f));
 public Vector3 MyParking=>Parking(Me);
 public float MyOffset=>Stand(Me).z-Base(Me);
 bool OnApron(int i,Vector3 p)=>Mathf.Abs(p.z-Base(i))<75 && Mathf.Abs(p.x)<30;
 public bool Holding=>Live && !jet.OnFoot && jet.Grounded && jet.Speed<.01f &&
    OnApron(Me,transform.position) && world.cleared[Me/3]!=Me;

 enum Duty { Depot,Shop,Board,Queue,Roll,Climb,Patrol,Approach,Land,Taxi,Disembark }
 sealed class Pilot {
    public int cash=StartingCash,tier,gun,missiles,visits;
    public readonly int[] parts=new int[6];
    public float speed,delay,airTime,progress,duration;
    public Duty duty;
    public bool fromShop;
    public Vector3 start,bend;
    public int NextPart(int i){
        int best=-1;
        for(int n=0;n<3;n++){
            int k=(n+i)%3;
            if(parts[k]<5 && (best<0 || parts[k]<parts[best]))best=k;
        }
        return best;
    }
    public bool CanShop(int i){
        int k=NextPart(i);
        return k>=0 && cash>=PartPrice(parts[k]);
    }
    public bool CanBuy=>tier+1<JetSpec.Fleet.Length && cash>=FleetDesk.cost[tier+1];
 }
 readonly Pilot[] bots=new Pilot[6];
 readonly float[] releaseAt=new float[2],expiry=new float[2],skipUntil=new float[6];
 void LineUp(){
    for(int team=0;team<2;team++){
        int first=team*3;
        int center=first;
        for(int k=first;k<first+3;k++)if(world.seats[k]>0){center=k;break;}
        world.formation[center]=0;
        world.formation[first+(center-first+1)%3]=1;
        world.formation[first+(center-first+2)%3]=-1;
        for(int k=first;k<first+3;k++)Spawn(k);
    }
 }
 void Spawn(int i){
    botCut[i]=false;
    var b=bots[i]??(bots[i]=new Pilot());
    b.fromShop=false;b.duty=Duty.Depot;b.delay=2;b.airTime=b.speed=0;
    world.jets[i]=new Plane{p=Parking(i),person=Stand(i),face=90,foot=true,ground=true,
        rot=new Vector3(0,i<3?0:180,0),model=b.tier,life=world.jets[i].life+1};
 }
 // Only the host grants a takeoff slot. An idle pilot can be passed in the adjacent lane.
 void Dispatch(){
    for(int team=0;team<2;team++){
        int active=world.cleared[team];
        if(active>=0){
            var a=world.jets[active];
            if(!a.dead && a.ground && !a.foot && OnApron(active,a.p) && world.time<expiry[team])continue;
            if(world.time>=expiry[team])skipUntil[active]=world.time+3;
            world.cleared[team]=-1;
            releaseAt[team]=world.time+1.5f;
        }
        if(world.time<releaseAt[team])continue;
        int pick=-1;
        for(int i=team*3;i<team*3+3;i++){
            var a=world.jets[i];
            if(a.foot || a.dead || !a.ground || !OnApron(i,a.p) || world.time<skipUntil[i])continue;
            if(world.seats[i]==0 && bots[i].duty!=Duty.Queue)continue;
            if(world.time<10 && world.formation[i]<1)continue;
            if(world.time<13 && world.formation[i]<0)continue;
            if(pick<0 || world.formation[i]>world.formation[pick])pick=i;
        }
        if(pick>=0){world.cleared[team]=pick;expiry[team]=world.time+8;}
    }
 }
 static void AnimatePilot(Transform body,Plane a){
    body.gameObject.SetActive(a.foot && !a.dead);
    if(!a.foot)return;
    body.SetPositionAndRotation(a.person,Quaternion.Euler(0,a.face,0));
    float stride=a.jump?-41:a.walking?36*Mathf.Sin(Time.time*13):0;
    body.Find("Boot0").localRotation=body.Find("Arm1").localRotation=Quaternion.Euler(stride,0,0);
    body.Find("Boot1").localRotation=body.Find("Arm0").localRotation=Quaternion.Euler(-stride,0,0);
 }
 static bool WalkTo(Plane a,Vector3 dest,float dt){
    var delta=dest-a.person;
    if(delta.sqrMagnitude<.04f){a.walking=false;return true;}
    a.walking=true;a.face=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
    a.person=Vector3.MoveTowards(a.person,dest,7*dt);
    a.person.y=a.person.x>=-30 && a.person.x<=30?8.55f:a.person.x< -30?8.25f:8.15f;
    return (a.person-dest).sqrMagnitude<.05f;
 }
 bool GroundDuty(int i,Plane a,float dt){
    var b=bots[i];
    var spec=JetSpec.Fleet[b.tier];
    Vector3 forward=Vector3.forward*Sign(i),park=Parking(i);
    Vector3 door=park+new Vector3(b.fromShop?5:-5,-1.6f,0);
    a.walking=false;
    if(b.delay>0){b.delay-=dt;return true;}
    switch(b.duty){
        case Duty.Depot:
            if(!WalkTo(a,Stand(i),dt))break;
            if(b.CanBuy){
                b.cash-=FleetDesk.cost[++b.tier];a.model=b.tier;
                b.delay=1;break;
            }
            b.visits++;
            // The forward aircraft launches first. Other pilots spend spare credits on the way.
            b.duty=b.CanShop(i) && (world.formation[i]!=1 || b.visits>1)?Duty.Shop:Duty.Board;
            b.delay=.5f;break;
        case Duty.Shop:
            if(!WalkTo(a,new Vector3(37,8.15f,Base(i)-23+2.2f*world.formation[i]),dt))break;
            int k=b.NextPart(i);
            if(b.CanShop(i)){b.cash-=PartPrice(b.parts[k]);b.parts[k]++;}
            b.fromShop=true;b.duty=Duty.Board;b.delay=1.2f;break;
        case Duty.Board:
            if(!WalkTo(a,door,dt))break;
            a.foot=false;a.walking=false;b.fromShop=false;b.duty=Duty.Queue;
            b.gun=spec.gun;b.missiles=spec.aam;
            break;
        case Duty.Queue:
            if(world.cleared[i/3]==i)b.duty=Duty.Roll;
            break;
        case Duty.Roll:
            b.speed+=(spec.accel+5)*dt;
            a.p+=forward*b.speed*dt;
            if(b.speed*3.6f>=jet.takeoffKmh){a.ground=false;b.duty=Duty.Climb;}
            break;
        case Duty.Climb:
            b.speed=Mathf.MoveTowards(b.speed,spec.cruise,dt*spec.accel);
            a.rot.x=Mathf.MoveTowards(a.rot.x,-15,dt*25);
            a.p+=Quaternion.Euler(a.rot)*Vector3.forward*b.speed*dt;
            if(a.p.y>175)b.duty=Duty.Patrol;
            break;
        case Duty.Patrol:
            b.airTime+=dt;
            if(botCut[i] || (b.gun!=0 && b.airTime<160 && !(b.airTime>55 && b.CanBuy)))return false;
            b.duty=Duty.Approach;b.start=a.p;b.progress=0;
            b.bend=a.p+Quaternion.Euler(a.rot)*Vector3.forward*350;
            b.bend.y=Mathf.Clamp(b.bend.y,180,Airspace.Ceiling-20);
            Airspace.Limit(ref b.bend,out _);
            b.duration=Mathf.Max(10,Vector3.Distance(a.p,park-forward*1600)/spec.cruise);
            break;
        case Duty.Approach:
            b.progress=Mathf.Min(1,b.progress+dt/b.duration);
            float t=b.progress,u=1-t;
            var entry=park-forward*1450+Vector3.up*120;
            var next=u*u*u*b.start+3*u*u*t*b.bend+3*u*t*t*(entry-forward*450)+t*t*t*entry;
            if((next-a.p).sqrMagnitude>.0001f)a.rot=Quaternion.LookRotation(next-a.p).eulerAngles;
            a.p=next;
            if(t>=1){b.duty=Duty.Land;b.speed=55;}
            break;
        case Duty.Land:
            var touchdown=park-forward*480;
            a.rot=Quaternion.LookRotation(touchdown-a.p).eulerAngles;
            a.p=Vector3.MoveTowards(a.p,touchdown,b.speed*dt);
            if(a.p==touchdown){a.ground=true;a.rot=Quaternion.LookRotation(forward).eulerAngles;b.duty=Duty.Taxi;}
            break;
        case Duty.Taxi:
            b.speed=Mathf.Min(b.speed,Mathf.Sqrt(2*3.2f*Vector3.Distance(a.p,park)));
            a.p=Vector3.MoveTowards(a.p,park,b.speed*dt);
            if(a.p==park){a.foot=true;a.person=door;b.duty=Duty.Disembark;b.delay=.6f;b.speed=b.airTime=0;}
            break;
        case Duty.Disembark:
            if(WalkTo(a,Stand(i),dt)){b.duty=Duty.Depot;b.delay=1;}
            break;
    }
    return true;
 }

 #if JET_QA
 void CheckSquad(){
    bool lineup=true;
    for(int i=0;i<6;i++){
        if(i==Me)continue;
        var a=world.jets[i];
        if(!a.foot || !a.ground || Vector3.Distance(a.p,Parking(i))>.2f)lineup=false;
    }
    Debug.Log("TEST formation "+lineup+" local "+crew.Position+" aircraft "+transform.position);
    if(!Host)return;
    int front=-1,rear=-1;
    for(int i=0;i<6;i++)if(world.seats[i]==0){
        if(world.formation[i]==1)front=i;
        if(world.formation[i]==-1)rear=i;
    }
    for(int n=0;n<900;n++){
        world.time+=.05f;Dispatch();
        for(int i=0;i<6;i++)if(world.seats[i]==0)GroundDuty(i,world.jets[i],.05f);
    }
    bool airborne=true;
    for(int i=0;i<6;i++)if(world.seats[i]==0){
        var b=bots[i];
        Debug.Log("TEST aircraft "+i+" "+b.duty+" tier "+b.tier+" cash "+b.cash);
        if(b.duty!=Duty.Patrol || b.tier!=1 || b.missiles!=0 || b.gun!=200)airborne=false;
    }
    Debug.Log("TEST departures "+airborne+" shop "+(bots[rear].cash==0&&bots[rear].parts[rear%3]==1));
    Event(front,"pay",250);bots[front].airTime=60;
    for(int n=0;n<2700;n++){
        world.time+=.05f;Dispatch();
        GroundDuty(front,world.jets[front],.05f);
        if(bots[front].tier==2 && bots[front].duty==Duty.Patrol)break;
    }
    var pilot=bots[front];
    Debug.Log("TEST return and purchase "+(pilot.tier==2&&pilot.cash==0&&pilot.missiles==3&&pilot.duty==Duty.Patrol)+" "+pilot.duty);
    Spawn(front);
    Debug.Log("TEST retained "+(bots[front].tier==2&&bots[front].cash==0&&world.jets[front].model==2));
 }
 #endif
}
