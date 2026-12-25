using UnityEngine;

public static class Airspace {
    public const float Ceiling=1800, RestartHeight=1600;
 public const float HalfWidth=WorldLayout.HalfWidth, HalfDepth=WorldLayout.HalfDepth;
    public static float Margin(Vector3 p)=>Mathf.Min(HalfWidth-Mathf.Abs(p.x),HalfDepth-Mathf.Abs(p.z-7000));
    public static bool Limit(ref Vector3 p,out float heading){
        Vector3 inward=Vector3.zero;
        if(Mathf.Abs(p.x)>HalfWidth)inward.x=-Mathf.Sign(p.x);
        if(Mathf.Abs(p.z-7000)>HalfDepth)inward.z=-Mathf.Sign(p.z-7000);
        heading=0;
        if(inward==Vector3.zero)return false;
        p.x=Mathf.Clamp(p.x,-HalfWidth,HalfWidth);
        p.z=Mathf.Clamp(p.z,7000-HalfDepth,7000+HalfDepth);
        // Include a nearby second wall to avoid bouncing between faces at corners.
        if(Mathf.Abs(p.x)>HalfWidth-50)inward.x=-Mathf.Sign(p.x);
        if(Mathf.Abs(p.z-7000)>HalfDepth-50)inward.z=-Mathf.Sign(p.z-7000);
        heading=Mathf.Atan2(inward.x,inward.z)*Mathf.Rad2Deg;
        return true;
    }
}
