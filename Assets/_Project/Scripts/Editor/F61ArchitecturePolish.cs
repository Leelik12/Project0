using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;
public static class F61ArchitecturePolish
{
 const string Art="Assets/_Project/Art/LevelOverhaul/HighFloor/";
 public static void ApplyAndReview()
 {
  var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/HighFloor.unity");
  var roots=scene.GetRootGameObjects();
  var stage=roots.Single(r=>r.name=="F61 / Architecture Surface Pass").transform;
  var before=roots.SelectMany(r=>r.GetComponentsInChildren<Collider>(true)).Count();
  if(stage.Cast<Transform>().Any(x=>x.name=="Night route / integrated practicals"))throw new InvalidOperationException("Already polished");
  var rig=new GameObject("Night route / integrated practicals").transform;
  rig.SetParent(stage,false);
  var dark=AssetDatabase.LoadAssetAtPath<Material>(Art+"F61_Arch_SignBacking.mat");
  var cyan=AssetDatabase.LoadAssetAtPath<Material>(Art+"F61_Arch_Cyan.mat");
  var amber=AssetDatabase.LoadAssetAtPath<Material>(Art+"F61_Arch_Amber.mat");
  GameObject Shape(Transform p,string name,Vector3 centre,Vector3 dimensions,Material m)
  {
      var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
      UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
      go.name=name;go.transform.SetParent(p,false);go.transform.localPosition=centre;go.transform.localScale=dimensions;
      var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;
      return go;
  }
  void Practical(string name,Vector3 face,Vector3 toward,Color c,Material diffuser,float intensity,bool ceiling=false)
  {
      var anchor=new GameObject(name).transform;
      anchor.SetParent(rig,false);anchor.SetPositionAndRotation(face,Quaternion.LookRotation(toward,ceiling?Vector3.forward:Vector3.up));
      Shape(anchor,"Finished channel housing",Vector3.zero,new Vector3(.80f,.074f,.048f),dark);
      Shape(anchor,"Recessed diffuser",new Vector3(0,0,.0255f),new Vector3(.71f,.032f,.005f),diffuser);
      var spot=new GameObject("Localized spill / no shadow").AddComponent<Light>();
      spot.transform.SetParent(anchor,false);
      spot.transform.position=face+toward*(ceiling?.18f:.34f);
      var target=ceiling?face+toward*1.25f+Vector3.right*.42f:face+toward*.09f+Vector3.down*.83f;
      spot.transform.rotation=Quaternion.LookRotation(target-spot.transform.position,Vector3.up);
      spot.type=LightType.Spot;spot.spotAngle=108;spot.innerSpotAngle=66;spot.intensity=intensity;spot.range=3.65f;
      spot.color=c;spot.shadows=LightShadows.None;
  }
  Practical("Corpo north wall / cold task light",new Vector3(-125.04f,710.57f,37.078f),Vector3.forward,new Color(.36f,.81f,1f),cyan,5.3f);
  Practical("West return / amber wall wash",new Vector3(-139.814f,710.605f,22.18f),Vector3.right,new Color(1f,.64f,.30f),amber,6.6f);
  Practical("Service bend / amber wall wash",new Vector3(-134.905f,710.59f,33.005f),Vector3.back,new Color(1f,.70f,.40f),amber,5.6f);
  Practical("Exit landing / cyan wash",new Vector3(-113.14f,710.56f,19.147f),Vector3.back,new Color(.39f,.79f,1f),cyan,5.8f);
  Practical("Conference high fascia / cool indirect",new Vector3(-114.97f,712.07f,28.164f),Vector3.back,new Color(.41f,.68f,1f),cyan,7.3f);
  var board=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="F61 / Route board");
  var labels=board.GetComponentsInChildren<TMP_Text>(true);
  if(labels.Length!=2)throw new InvalidOperationException("Expected two original route-board lines");
  var p0=new GameObject("Route board / backed on corridor wall").transform;
  p0.SetParent(rig,false);p0.SetPositionAndRotation(new Vector3(-124.97f,710.24f,37.106f),Quaternion.identity);
  Shape(p0,"Surface channel",Vector3.zero,new Vector3(1.56f,.31f,.035f),dark);
  Shape(p0,"Bottom line",new Vector3(0,-.139f,.022f),new Vector3(1.43f,.011f,.006f),cyan);
  foreach(var t in labels)
  {
    bool title=t.text.Contains("ACCESS");
    t.transform.SetParent(p0,false);
    t.transform.localPosition=new Vector3(0,title?.084f:-.040f,.020f);
    t.transform.localRotation=Quaternion.Euler(0,180,0);
    t.rectTransform.sizeDelta=new Vector2(1.43f,.22f);
    t.fontSize=title?.43f:.28f;t.lineSpacing=3;
  }

  long trisBefore=0,trisAfter=0;
  foreach(var filter in stage.GetComponentsInChildren<MeshFilter>(true).Where(x=>x.name.StartsWith("Floor_",StringComparison.Ordinal)))
  {
    var m=filter.sharedMesh; var v=m.vertices; var idx=m.GetIndices(0);
    trisBefore+=idx.Length/3;
    var filtered=new List<int>(idx.Length);
    for(int q=0;q<idx.Length;q+=3)
    {
       var normal=Vector3.Cross(v[idx[q+1]]-v[idx[q]],v[idx[q+2]]-v[idx[q]]);
       if(normal.y < -.06f*normal.magnitude)continue; // underside only, impossible to see from the walkable side
       filtered.Add(idx[q]);filtered.Add(idx[q+1]);filtered.Add(idx[q+2]);
    }
    if(filtered.Count<idx.Length*.26f||filtered.Count>idx.Length)throw new InvalidDataException("A floor render batch lost an unexpected number of faces.");
    m.SetIndices(filtered,MeshTopology.Triangles,0,false); trisAfter+=filtered.Count/3; EditorUtility.SetDirty(m);
  }
  var after=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Collider>(true)).Count();
  if(after!=before||rig.GetComponentsInChildren<Collider>(true).Length!=0)throw new InvalidOperationException("Art-only polish accidentally changed collider count");
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
  if(!EditorSceneManager.SaveScene(scene))throw new IOException("Unable to save F61 polish");
  Debug.Log($"F61 POLISH SAVED: five shadowless practicals; wall-backed route board; floor triangles {trisBefore}->{trisAfter}; colliders {before}/{after}.");
  F61ArchitectureVisualQA.After();
 }
}
