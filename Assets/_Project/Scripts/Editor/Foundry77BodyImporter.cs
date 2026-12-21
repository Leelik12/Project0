using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Text;

/// <summary>Import the authored Foundry-77 geometry as an ordinary Unity Mesh (one submesh).</summary>
[ScriptedImporter(1, "brutebody")]
public sealed class Foundry77BodyImporter : ScriptedImporter
{
 public override void OnImportAsset(AssetImportContext ctx)
 {
  using var reader=new BinaryReader(File.OpenRead(ctx.assetPath));
  if(Encoding.ASCII.GetString(reader.ReadBytes(4))!="F77M")throw new InvalidDataException("Foundry-77 signature");
  int bones=reader.ReadInt32(),n=reader.ReadInt32(),indices=reader.ReadInt32();
  if(bones!=17 || n<3 || n>300000 || indices<3 || indices>1800000 || indices%3!=0)throw new InvalidDataException("Foundry-77 geometry count");
  for(int j=0;j<bones;j++){reader.ReadBytes(reader.ReadByte());reader.ReadSingle();reader.ReadSingle();reader.ReadSingle();}
  Vector3 V()=>new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
  var v=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var ids=new Vector2[n];
  for(int i=0;i<n;i++){v[i]=V();normals[i]=V();uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());ids[i]=new Vector2(reader.ReadByte(),0);}
  var tris=new int[indices];for(int i=0;i<indices;i++)tris[i]=reader.ReadInt32();
  var mesh=new Mesh{name="Foundry 77 // pressure rig",indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16};
  mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;mesh.uv2=ids;mesh.triangles=tris;
  mesh.RecalculateTangents();mesh.RecalculateBounds();
  ctx.AddObjectToAsset("Body geometry",mesh);ctx.SetMainObject(mesh);
 }
}
