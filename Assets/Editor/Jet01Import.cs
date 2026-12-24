using UnityEngine;
using UnityEditor;
using System.Linq;
public static class Jet01Import {
 public static void Build() {
  var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Aircraft/Jet01.fbx");
  var root=new GameObject("Jet01");
  var art=(GameObject)PrefabUtility.InstantiatePrefab(model);
  art.transform.SetParent(root.transform,false);
  var meshes=art.GetComponentsInChildren<MeshRenderer>();
  Vector3 Center(string part) => meshes.First(m=>m.name.StartsWith(part)).bounds.center;
  if(Center("Cockpit").z<Center("Nozzle").z) art.transform.Rotate(0,180,0,Space.World);
  var b=meshes[0].bounds;
  foreach(var m in meshes) b.Encapsulate(m.bounds);
  var materials=meshes.SelectMany(m=>m.sharedMaterials).Distinct().ToArray();
  Debug.Log($"JET_CHECK parts={meshes.Length} materials={materials.Length} size={b.size} nose={Center("Cockpit")} rear={Center("Nozzle")}");
  if(b.size.z<13 || b.size.z>14 || Center("Cockpit").z<=0 || Center("Fin").y<1 || materials.Length<8) throw new System.Exception("Check FBX axes or materials");
  PrefabUtility.SaveAsPrefabAsset(root,"Assets/Aircraft/Jet01.prefab",out bool ok);
  if(!ok) throw new System.Exception("Prefab failed");
 }
}
