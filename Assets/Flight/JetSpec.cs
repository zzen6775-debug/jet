// Speeds in m/s. Accel is net acceleration at cruise on engaging boost.
// Negative capacity denotes unlimited ammunition; zero means not installed.
public sealed class JetSpec {
    public readonly int cruise,boost,accel,turn,gun,aam,hp,gunDamage,missileDamage;
    JetSpec(int c,int b,int a,int t,int g,int m,int h,int gd,int md){
        cruise=c;boost=b;accel=a;turn=t;gun=g;aam=m;hp=h;gunDamage=gd;missileDamage=md;
    }
    public static readonly JetSpec[] Fleet={
        new JetSpec(90,140,8,20,100,0,80,12,0),
        new JetSpec(106,160,16,34,200,0,100,16,0),
        new JetSpec(112,172,12,28,300,3,125,22,65),
        new JetSpec(94,142,6,20,-1,5,200,30,90),
        new JetSpec(132,196,20,30,-1,-1,300,38,100)
    };
    public static string Capacity(int count)=>count<0?"UNLIMITED":count==0?"NONE":count.ToString();
}
