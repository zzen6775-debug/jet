// Speeds in m/s. Accel is net acceleration at cruise on engaging boost.
// Negative capacity denotes unlimited ammunition; zero means not installed.
public sealed class JetSpec {
    public readonly int cruise,boost,accel,turn,gun,aam;
    JetSpec(int c,int b,int a,int t,int g,int m){
        cruise=c;boost=b;accel=a;turn=t;gun=g;aam=m;
    }
    public static readonly JetSpec[] Fleet={
        new JetSpec(90,140,8,19,100,0),
        new JetSpec(105,155,12,26,200,0),
        new JetSpec(110,160,11,22,300,3),
        new JetSpec(100,150,9,17,-1,5),
        new JetSpec(120,170,14,24,-1,-1)
    };
    public static string Capacity(int count)=>count<0?"UNLIMITED":count==0?"NONE":count.ToString();
}
