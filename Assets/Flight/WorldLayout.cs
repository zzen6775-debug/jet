using UnityEngine;

// Horizontal map scale. Terrain footprints and the air-wall extents are halved
// on both axes (area becomes one quarter). Heights, aircraft and building sizes
// stay unchanged; buildings keep their local offsets around the scaled anchors.
public static class WorldLayout {
    public const float Scale=0.5f;
    public const float CenterZ=7000f;
    public const float HalfWidth=2750f,HalfDepth=4750f;
    public const float HomeBlue=3500f,HomeRed=10500f;
    public static Vector2 ScaleAnchor(Vector2 p)=>new Vector2(p.x*Scale,CenterZ+(p.y-CenterZ)*Scale);
    public static Vector2 Scaled(float x,float z)=>ScaleAnchor(new Vector2(x,z));
    public static Vector3 ScalePoint(Vector3 p)=>new Vector3(p.x*Scale,p.y,CenterZ+(p.z-CenterZ)*Scale);
    public static readonly Vector2[] Pads={
        new Vector2(-1650,7000),new Vector2(-550,7000),new Vector2(550,7000),new Vector2(1650,7000),
        new Vector2(-595,5540),new Vector2(595,5540),new Vector2(-595,8460),new Vector2(595,8460)
    };
    public static readonly Vector2[] Mains={new Vector2(0,HomeBlue),new Vector2(0,HomeRed)};
    public static readonly Vector2[] Smalls={Pads[4],Pads[5],Pads[6],Pads[7]};
    public static readonly Vector2[] Fuels={Pads[0],Pads[1],Pads[2],Pads[3]};
    // Pre-scale Archipelago anchors, used only while compacting the legacy scene.
    public static readonly Vector2[] SourceAnchors={
        new Vector2(-3300,7000),new Vector2(-1100,7000),new Vector2(1100,7000),new Vector2(3300,7000),
        new Vector2(-1190,4080),new Vector2(1190,4080),new Vector2(-1190,9920),new Vector2(1190,9920),
        new Vector2(0,0),new Vector2(0,14000)
    };
}
