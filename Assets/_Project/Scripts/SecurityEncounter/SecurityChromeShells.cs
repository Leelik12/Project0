using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Rest-pose surface library shared by both encounter units. One PBR atlas and one draw per moving segment/LOD.
// This is appearance only: it never changes a collider, nav agent, damage zone, phase timer or attack data.
internal sealed class SecurityChromeShells
{
    static Dictionary<string,Mesh> meshes;
    static Material finish;
    readonly Transform owner;
    readonly List<Renderer> near=new(), far=new();
    public SecurityChromeShells(Transform root) { owner=root; Load(); }
    static void Load()
    {
        if(finish && meshes!=null) return;
        var packed=Resources.Load<TextAsset>("SecurityShells/Shells");
        if(!packed) throw new InvalidDataException("Missing SecurityShells/Shells");
        var lib=new Dictionary<string,Mesh>();
        using(var reader=new BinaryReader(new MemoryStream(packed.bytes,false)))
        {
            if(new string(reader.ReadChars(4))!="SCK2") throw new InvalidDataException("Invalid shell signature");
            int count=reader.ReadInt32();
            for(int p=0;p<count;p++)
            {
                string key=new string(reader.ReadChars(reader.ReadByte()));
                int n=reader.ReadInt32(), ni=reader.ReadInt32();
                var v=new Vector3[n]; var normal=new Vector3[n]; var uv=new Vector2[n];
                for(int i=0;i<n;++i) {
                    v[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    normal[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                }
                var idx=new int[ni];for(int i=0;i<ni;i++)idx[i]=reader.ReadUInt16();
                var mesh=new Mesh{name="Night Division / "+key,hideFlags=HideFlags.DontSave};
                mesh.vertices=v;mesh.normals=normal;mesh.uv=uv;mesh.triangles=idx;mesh.RecalculateTangents();mesh.RecalculateBounds();
                mesh.UploadMeshData(true);lib.Add(key,mesh);
            }
        }
        var sh=Shader.Find("Universal Render Pipeline/Lit");
        finish=new Material(sh){name="Night Division / petrol ceramic, oxidised brass and brushed nickel",hideFlags=HideFlags.DontSave,enableInstancing=true};
        finish.SetColor("_BaseColor",Color.white);
        finish.SetTexture("_BaseMap",Resources.Load<Texture2D>("SecurityShells/Enamel"));
        finish.SetTexture("_MetallicGlossMap",Resources.Load<Texture2D>("SecurityShells/SatinMetal"));
        finish.SetTexture("_BumpMap",Resources.Load<Texture2D>("SecurityShells/SurfaceNormal"));
        finish.SetFloat("_BumpScale",.43f);finish.SetFloat("_Smoothness",.9f);
        finish.EnableKeyword("_NORMALMAP");finish.EnableKeyword("_METALLICSPECGLOSSMAP");
        meshes=lib;
    }
    public void Add(Transform joint,string key)
    {
        for(int i=0;i<2;++i){
            var go=new GameObject(key+(i==0?" / close":" / distance"));go.transform.SetParent(joint,false);
            go.layer=owner.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh=meshes[key+":"+i];
            var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=finish;
            (i==0?near:far).Add(r);
        }
    }
    public void InstallLod()
    {
        var g=owner.gameObject.AddComponent<LODGroup>();
        g.fadeMode=LODFadeMode.None;
        g.SetLODs(new[]{new LOD(.105f,near.ToArray()),new LOD(0f,far.ToArray())});g.RecalculateBounds();
    }
}
