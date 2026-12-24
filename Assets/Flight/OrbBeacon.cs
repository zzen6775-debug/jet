using UnityEngine;

// Both quads share the orb's lifetime. The shader faces them toward each camera.
public sealed class OrbBeacon : MonoBehaviour {
    Mesh mesh;
    Material beam, ball;

    public void Init(int kind, Material orbMaterial){
        ball=orbMaterial;
        var child=new GameObject(kind==0?"Credit beacon":"Upgrade beacon");
        child.transform.SetParent(transform,false);
        beam=new Material(Resources.Load<Shader>("OrbBeacon"));
        beam.color=kind==0?new Color(1,.64f,.025f):new Color(.66f,.16f,1);
        beam.SetFloat("_Upgrade",kind);
        // XY stores quad coordinates, Z selects the beam or its diamond.
        mesh=new Mesh{name="Orb beacon"};
        mesh.vertices=new[]{
            new Vector3(-1,0,0),new Vector3(1,0,0),new Vector3(1,1,0),new Vector3(-1,1,0),
            new Vector3(-1,-1,1),new Vector3(1,-1,1),new Vector3(1,1,1),new Vector3(-1,1,1)
        };
        mesh.triangles=new[]{0,1,2,0,2,3,4,5,6,4,6,7};
        // Allow for shader expansion at the 10.5 km far clip plane.
        mesh.bounds=new Bounds(Vector3.up*200,new Vector3(640,680,640));
        child.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=child.AddComponent<MeshRenderer>();
        r.sharedMaterial=beam;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows=false;
    }
    void OnDestroy(){
        Destroy(beam);Destroy(mesh);Destroy(ball);
    }
}
