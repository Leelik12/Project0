using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
public static class F61ArchitectureAudit
{
 public static void Run()
 {
  var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/HighFloor.unity");
  var roots=scene.GetRootGameObjects();
  using var f=new StreamWriter("Logs/LevelOverhaul/F61ArchitectureInventory.tsv",false);
  string PathOf(Transform t)=> t.parent?PathOf(t.parent)+"/"+t.name:t.name;
  string N(Vector3 p)=> $"{p.x:F4}\t{p.y:F4}\t{p.z:F4}";
  f.WriteLine("path\tcenterX\tcenterY\tcenterZ\tsizeX\tsizeY\tsizeZ\tmaterials\tmesh\tasset\tcollider");
  foreach(var r in roots.SelectMany(x=>x.GetComponentsInChildren<MeshRenderer>(true)).Where(x=>x.enabled&&x.gameObject.activeInHierarchy))
  {
   var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh)continue;
   f.WriteLine($"{PathOf(r.transform)}\t{N(r.bounds.center)}\t{N(r.bounds.size)}\t{string.Join("+",r.sharedMaterials.Select(m=>m?m.name:"null"))}\t{mf.sharedMesh.name}\t{AssetDatabase.GetAssetPath(mf.sharedMesh)}\t{r.GetComponents<Collider>().Length}");
  }
  using var log=new StreamWriter("Logs/LevelOverhaul/F61ArchitectureGameplay.txt",false);
  foreach(var root in roots)log.WriteLine($"R {root.name}: {root.transform.position:F2}");
  foreach(var p in roots.SelectMany(x=>x.GetComponentsInChildren<PlayerHealth>(true)))log.WriteLine($"P {p.transform.position:F2} heading {p.transform.forward:F2}");
  foreach(var p in roots.SelectMany(x=>x.GetComponentsInChildren<EnemyStateManager>(true)))log.WriteLine($"E {p.name} {p.transform.position:F2}");
  foreach(var p in roots.SelectMany(x=>x.GetComponentsInChildren<NavMeshSurface>(true)))log.WriteLine($"NAV {p.name} {p.transform.position:F2} hasData {p.navMeshData!=null}");
  Debug.Log("F61 architecture read-only inventory complete.");
 }
}
