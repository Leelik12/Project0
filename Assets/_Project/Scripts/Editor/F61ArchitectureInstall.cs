using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;

public static class F61ArchitectureInstall
{
 const string Src="ArtSource/LevelOverhaul/HighFloor/";
 const string D="Assets/_Project/Art/LevelOverhaul/HighFloor/";
 const string ScenePath="Assets/_Project/Scenes/HighFloor.unity";
 const string Stage="F61 / Architecture Surface Pass";
 static readonly string[] K={"CorporateWall","ServiceWall","CorporateFloor","ServiceFloor","Jamb"};
 sealed class Module { public Mesh mesh; public Bounds b; public int front; }
 sealed class Batch { public string name; public Vector3 origin; public List<CombineInstance> entries=new(); }
 static string Hierarchy(Transform t)=>t.parent?Hierarchy(t.parent)+"/"+t.name:t.name;
 static bool Group(string path,string group)=>path.StartsWith("All/Level/"+group+"/",StringComparison.Ordinal);
 static float At(float value,float frame)=>Mathf.Floor(value/frame)*frame;
 static bool IsCorporate(Vector3 c)=>c.x>=-122.1f || (c.z>=36.9f && c.x>=-130.95f);
 static bool IsStaff(Vector3 c)=>!IsCorporate(c);
 static bool IsFloorGroup(string s)=>Group(s,"Corridor/Floor")||Group(s,"Room1/Floor")||Group(s,"Room2/Floor")||Group(s,"CoolRoom/Floor");
 static bool IsWallsGroup(string s)=>Group(s,"Corridor/Walls")||Group(s,"Room1/Walls")||Group(s,"Room2/Walls")||Group(s,"CoolRoom/Walls");

 public static void Compare(){F61ArchitectureVisualQA.Before();Apply();F61ArchitectureVisualQA.After();}
 public static void Apply()
 {
  var s=EditorSceneManager.OpenScene(ScenePath);
  var roots=s.GetRootGameObjects();
  if(roots.Any(x=>x.name==Stage))throw new InvalidOperationException("Architecture already installed");
  using var log=new StreamWriter("Logs/LevelOverhaul/F61ArchitecturePlacements.tsv",false){AutoFlush=true};
  var all=roots.SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
  var paths=all.ToDictionary(r=>r,r=>Hierarchy(r.transform));
  var collidersBefore=roots.SelectMany(r=>r.GetComponentsInChildren<Collider>(true)).Count();
  var stage=new GameObject(Stage);
  var materials=Import();
  var arch=materials[0]; var cyan=materials[1]; var amber=materials[2]; var white=materials[3];
  var kit=LoadKit(arch,log);
  var batches=new Dictionary<string,Batch>();
  int floors=0,walls=0,floorRenders=0,wallRenders=0,accents=0;
  void Emit(Module m,Vector3 position,Quaternion rot,Vector3 dims,string kind)
  {
   float gx=At(position.x,6f), gz=At(position.z,6f);
   var key=kind+"_"+Mathf.RoundToInt(gx)+"_"+Mathf.RoundToInt(gz);
   if(!batches.TryGetValue(key,out var b)) { b=new Batch{name=key,origin=new Vector3(gx,708f,gz)}; batches.Add(key,b); }
   var scale=new Vector3(dims.x/m.b.size.x,dims.y/m.b.size.y,dims.z/m.b.size.z);
   var transform=Matrix4x4.TRS(position-b.origin,rot,scale) * Matrix4x4.Translate(-m.b.center);
   b.entries.Add(new CombineInstance{mesh=m.mesh,transform=transform,subMeshIndex=0});
  }
  var floorCandidates=all.Where(r=>IsFloorGroup(paths[r])&&r.bounds.size.y<.25f&&r.bounds.size.x>1f&&r.bounds.size.z>1f&&r.bounds.min.y>708.45f&&r.bounds.max.y<709.05f)
    .Where(r=> r.GetComponent<MeshFilter>()?.sharedMesh).ToArray();
  var unique=floorCandidates.GroupBy(r=>{var b=r.bounds;return (Mathf.RoundToInt(b.center.x*20),Mathf.RoundToInt(b.center.z*20),Mathf.RoundToInt(b.size.x*20),Mathf.RoundToInt(b.size.z*20));});
  foreach(var g in unique)
  {
   var r=g.OrderByDescending(x=>x.bounds.max.y).ThenBy(x=>paths[x].Contains("LOD1")).First();
   var b=r.bounds; var path=paths[r]; var c=b.center;
   bool corp=Group(path,"Room1/Floor")||Group(path,"Room2/Floor")||(!Group(path,"CoolRoom/Floor")&&IsCorporate(c));
   string kind=corp?"CorporateFloor":"ServiceFloor";
   int x=Mathf.Clamp(Mathf.RoundToInt(b.size.x/1.15f),1,4), z=Mathf.Clamp(Mathf.RoundToInt(b.size.z/1.15f),1,4);
   float wx=b.size.x/x, dz=b.size.z/z;
   // Tops stay at the original render tops; colliding walking planes do not move.
   float centreY=b.max.y-.028f;
   for(int a=0;a<x;a++)for(int j=0;j<z;j++)
       Emit(kit[kind],new Vector3(b.min.x+(a+.5f)*wx,centreY,b.min.z+(j+.5f)*dz),(corp||a%2==0)?Quaternion.identity:Quaternion.Euler(0,180f,0),
         new Vector3(wx-.014f,.056f,dz-.014f),"Floor");
   foreach(var old in g){ old.enabled=false; PrefabUtility.RecordPrefabInstancePropertyModifications(old); floorRenders++; }
   floors++; log.WriteLine($"FLOOR\t{path}\t{c:F3}\t{b.size:F3}\t{kind}\t{x*z}");
  }

  foreach(var r in all)
  {
   var path=paths[r]; var b=r.bounds; var mn=r.GetComponent<MeshFilter>()?.sharedMesh?.name??"";
   bool shell=path.StartsWith("F61 / Two-level North Conference/High room /",StringComparison.Ordinal)&&path.EndsWith("bulkhead",StringComparison.Ordinal);
   bool rect = (IsWallsGroup(path)&&(mn=="LP_wall_plain_snaps"||mn=="blank_wall_C"||mn=="blank_wall_D"||mn=="decorative_wall_5"||mn=="decorative_wall_6"||mn=="decorative_wall_G"))||shell;
   if(!rect||b.size.y<1.38f||Mathf.Min(b.size.x,b.size.z)>.40f||Mathf.Max(b.size.x,b.size.z)<1.02f)continue;
   var c=b.center; bool xnormal=b.size.x<b.size.z; float w=xnormal?b.size.z:b.size.x;
   float thickness=xnormal?b.size.x:b.size.z;
   var n=xnormal?Vector3.right:Vector3.forward; var across=xnormal?Vector3.forward:Vector3.right;
   float low=shell?Mathf.Max(b.min.y+.005f,710.923f):Mathf.Max(b.min.y+.012f,708.819f);
   float top=shell?Mathf.Min(b.max.y-.015f,712.423f):Mathf.Min(b.max.y-.013f,710.757f);
   if(top-low<1.28f)continue; float ht=top-low;
   bool service=Group(path,"CoolRoom/Walls")||(!shell&&Group(path,"Corridor/Walls")&&IsStaff(c));
   var key=service?"ServiceWall":"CorporateWall";var m=kit[key];
   int bays=Mathf.Clamp(Mathf.RoundToInt(w/1.15f),1,12);float bay=w/bays;
   // Use backed faces on both sides. Thickness and position deliberately remain within the original shell silhouette.
   foreach(float side in new[]{-1f,1f})
   {
    float depth=Mathf.Min(.115f,thickness*.52f);
    var face=n*side;var frontRot=Quaternion.LookRotation(face*m.front,Vector3.up);
    for(int q=0;q<bays;q++)
    {
      var p=new Vector3(c.x,(low+top)*.5f,c.z)+across*((q+.5f)*bay-w*.5f)+face*(thickness*.5f-depth*.5f+.0035f);
      Emit(m,p,frontRot,new Vector3(bay-.008f,ht,depth),"Walls");
    }
   }
   if(r.shadowCastingMode!=ShadowCastingMode.Off)r.shadowCastingMode=ShadowCastingMode.ShadowsOnly; else r.enabled=false;
   PrefabUtility.RecordPrefabInstancePropertyModifications(r);
   walls++;wallRenders++;log.WriteLine($"WALL\t{path}\t{c:F3}\t{b.size:F3}\t{key}\t{bays*2}");
  }
  // Protected authored balcony/ramp are not remeshed: only dress the broad surrounding high bulkheads.
  // Route signals use short physical backplates and cast no additional light/shadow budget.
  void Badge(string text,Vector3 p,Vector3 outward,Material glow)
  {
   var rot=Quaternion.LookRotation(outward,Vector3.up);
   var back=new GameObject(text+" / wall-mounted sign");
   back.transform.SetParent(stage.transform,false);
   back.transform.SetPositionAndRotation(p,rot);
   var plate=GameObject.CreatePrimitive(PrimitiveType.Cube);
   UnityEngine.Object.DestroyImmediate(plate.GetComponent<BoxCollider>());
   plate.name="Backing / flush panel";
   plate.transform.SetParent(back.transform,false);plate.transform.localScale=new Vector3(.69f,.126f,.017f);
   plate.GetComponent<MeshRenderer>().sharedMaterial=white; plate.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
   var strip=GameObject.CreatePrimitive(PrimitiveType.Cube);UnityEngine.Object.DestroyImmediate(strip.GetComponent<BoxCollider>());
   strip.name="Inset luminous rule";
   strip.transform.SetParent(back.transform,false);strip.transform.localPosition=new Vector3(0,-.045f,.010f);strip.transform.localScale=new Vector3(.61f,.009f,.007f);
   strip.GetComponent<MeshRenderer>().sharedMaterial=glow; strip.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
   var label=new GameObject("English face",typeof(RectTransform),typeof(TextMeshPro));label.transform.SetParent(back.transform,false);
   label.transform.localPosition=new Vector3(0,.01f,.013f);label.transform.localRotation=Quaternion.Euler(0,180,0);
   var tm=label.GetComponent<TextMeshPro>();tm.rectTransform.sizeDelta=new Vector2(.66f,.085f);
   tm.fontSize=.29f;tm.textWrappingMode=TextWrappingModes.NoWrap;tm.alignment=TextAlignmentOptions.Center;
   var font=Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF"); if(font)tm.font=font;
   tm.fontWeight=FontWeight.Bold;tm.color=new Color(.83f,.96f,1f);tm.text=text;accents++;
  }
  Badge("F61 / SKY GALLERY",new Vector3(-117.10f,710.25f,40.916f),Vector3.back,cyan);
  Badge("SHIFT UTILITIES",new Vector3(-131.884f,710.18f,35.81f),Vector3.right,amber);
  Badge("LIFT TRANSFER",new Vector3(-113.14f,710.18f,19.134f),Vector3.back,cyan);


  var jamb=kit["Jamb"];
  foreach(float side in new[]{-.47f,.47f})
  {
    Emit(jamb,new Vector3(-117.10f+side,709.78f,40.927f),Quaternion.LookRotation(Vector3.back*jamb.front),new Vector3(.076f,1.80f,.032f),"Jambs");
    Emit(jamb,new Vector3(-113.14f+side,709.78f,19.147f),Quaternion.LookRotation(Vector3.back*jamb.front),new Vector3(.076f,1.80f,.032f),"Jambs");
  }

  // Reuse a handful of practical point lights; no new light and no additional shadow maps.
  int recast=0;
  foreach(var l in roots.SelectMany(r=>r.GetComponentsInChildren<Light>(true)))
  {
   if(l.type!=LightType.Point||!l.enabled||l.intensity<.75f||l.intensity>1.3f||l.gameObject.name!="Point Light")continue;
   var c=l.transform.position;
   bool station=c.x>-121 && (c.z>37||c.z<17);
   bool utility=c.x<-129 && c.z>22&&c.z<40;
   if(!station&&!utility)continue;
   l.color=station?Color.Lerp(l.color,new Color(.51f,.82f,1f),.40f):Color.Lerp(l.color,new Color(1f,.72f,.41f),.36f);
   PrefabUtility.RecordPrefabInstancePropertyModifications(l);recast++;
  }
  foreach(var b in batches.Values)
  {
    var mesh=new Mesh{name="F61_Architecture_"+b.name,indexFormat=IndexFormat.UInt32};
    mesh.CombineMeshes(b.entries.ToArray(),true,true,false);
    mesh.RecalculateBounds();
    AssetDatabase.CreateAsset(mesh,D+mesh.name+".asset");
    var go=new GameObject(b.name,typeof(MeshFilter),typeof(MeshRenderer));
    go.transform.SetParent(stage.transform,false);go.transform.position=b.origin;
    go.GetComponent<MeshFilter>().sharedMesh=mesh;
    var rr=go.GetComponent<MeshRenderer>();rr.sharedMaterial=arch;rr.shadowCastingMode=ShadowCastingMode.Off;
    rr.lightProbeUsage=LightProbeUsage.BlendProbes;rr.receiveShadows=true;
  }
  int collidersAfter=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Collider>(true)).Count();
  if(floors<160||walls<55||collidersAfter!=collidersBefore||stage.GetComponentsInChildren<Collider>(true).Length!=0)
      throw new InvalidDataException($"F61 coverage/collider guard failed {floors}/{walls} colliders {collidersBefore}/{collidersAfter}.");
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(s);
  if(!EditorSceneManager.SaveScene(s))throw new IOException("F61 scene save failed");
  log.WriteLine($"F61 ARCHITECTURE SAVED floors={floors} floorRenderers={floorRenders} walls={walls} wallRenderers={wallRenders} batches={batches.Count} signs={accents} recast={recast} colliders={collidersBefore}/{collidersAfter}");
  Debug.Log($"F61 ARCHITECTURE SAVED floors={floors}; walls={walls}; batches={batches.Count}; fixtures={recast}; colliders={collidersBefore}/{collidersAfter}");
 }

 static Dictionary<string,Module> LoadKit(Material mat,TextWriter log)
 {
  var asset=AssetDatabase.LoadAssetAtPath<GameObject>(D+"F61_Architecture_low.fbx");
  if(!asset)throw new FileNotFoundException("Missing architecture FBX");
  var parts=asset.GetComponentsInChildren<MeshFilter>(true);
  var kit=new Dictionary<string,Module>();
  foreach(string key in K)
  {
   var shell=parts.Single(p=>p.name==key+"_Shell_low"||p.sharedMesh.name==key+"_Shell_low");
   var trim=parts.Single(p=>p.name==key+"_Trim_low"||p.sharedMesh.name==key+"_Trim_low");
   var pivot=shell.transform.position;
   var at=Matrix4x4.Translate(-pivot);
   var shellCenter=at.MultiplyPoint3x4(shell.transform.TransformPoint(shell.sharedMesh.bounds.center));
   var trimCenter=at.MultiplyPoint3x4(trim.transform.TransformPoint(trim.sharedMesh.bounds.center));
   var m=new Mesh{name="F61_Architecture_Kit_"+key};
   var shapes=new[]{shell,trim}.Select(p=>new CombineInstance{mesh=p.sharedMesh,transform=at*p.transform.localToWorldMatrix,subMeshIndex=0}).ToArray();
   m.CombineMeshes(shapes,true,true,false);m.RecalculateBounds();
   int front=trimCenter.z>=shellCenter.z?1:-1;
   var b=m.bounds;
   if((key.EndsWith("Floor")&&(b.size.y>.15f||b.size.x<1.10f||b.size.z<1.10f))||
      ((key.EndsWith("Wall")||key=="Jamb")&&(b.size.y<2.2f||b.size.z>.28f)))
     throw new InvalidDataException($"Unexpected imported basis for {key}: {b}.");
   AssetDatabase.CreateAsset(m,D+m.name+".asset");
   kit.Add(key,new Module{mesh=m,b=b,front=front});log.WriteLine($"KIT\t{key}\t{b}\tfront={front}\ttris={m.GetIndexCount(0)/3}");
  }
  return kit;
 }
 static Material[] Import()
 {
   var inFiles=new[]{"AlbedoTransparency","Normal","MetallicSmoothness"};
   var outFiles=new[]{"F61_Arch_Albedo.png","F61_Arch_Normal.png","F61_Arch_MetallicSmoothness.png"};
   for(int i=0;i<inFiles.Length;i++)
       File.Copy("Logs/LevelOverhaul/F61_Architecture_low_F61_Architecture_"+inFiles[i]+".png",D+outFiles[i],true);
   File.Copy(Src+"F61_Architecture_low.fbx",D+"F61_Architecture_low.fbx",true);
   AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
   for(int i=0;i<outFiles.Length;i++){
      var ti=(TextureImporter)AssetImporter.GetAtPath(D+outFiles[i]);
      ti.textureType=i==1?TextureImporterType.NormalMap:TextureImporterType.Default;
      ti.sRGBTexture=i==0;ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Clamp;ti.maxTextureSize=2048;
      ti.alphaSource=i==2?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;ti.textureCompression=TextureImporterCompression.CompressedHQ;
      ti.SaveAndReimport();
   }
   Material Make(string name,Color c) {
    var m=AssetDatabase.LoadAssetAtPath<Material>(D+name+".mat");
    if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};AssetDatabase.CreateAsset(m,D+name+".mat");}
    m.SetColor("_BaseColor",c);return m;
   }
   var mat=Make("F61_Architecture_Painter",Color.white);
   for(int i=0;i<outFiles.Length;i++)mat.SetTexture(new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"}[i],AssetDatabase.LoadAssetAtPath<Texture2D>(D+outFiles[i]));
   mat.SetFloat("_Smoothness",.72f);mat.SetFloat("_BumpScale",.8f);mat.enableInstancing=true;
   mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");EditorUtility.SetDirty(mat);
   var im=(ModelImporter)AssetImporter.GetAtPath(D+"F61_Architecture_low.fbx");
   im.bakeAxisConversion=true;im.isReadable=true;im.importNormals=ModelImporterNormals.Import;im.importTangents=ModelImporterTangents.CalculateMikk;
   im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"F61_Architecture"),mat);im.SaveAndReimport();
   Material Glow(string n,Color c){var g=Make(n,c*.70f);g.EnableKeyword("_EMISSION");g.SetColor("_EmissionColor",c*1.35f);EditorUtility.SetDirty(g);return g;}
   return new[]{mat,Glow("F61_Arch_Cyan",new Color(.14f,.70f,.92f)),Glow("F61_Arch_Amber",new Color(1.0f,.45f,.13f)),Make("F61_Arch_SignBacking",new Color(.035f,.055f,.065f,1))};
 }
}

