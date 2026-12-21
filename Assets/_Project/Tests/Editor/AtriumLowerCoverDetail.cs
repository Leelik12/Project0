using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal static class AtriumLowerCoverDetail
{
    private const string Source="Assets/_Project/Art/CyberStreet/";
    private readonly struct Unit
    {
        public readonly Vector3 pos,size;
        public readonly string id;
        public Unit(string id,Vector3 pos,Vector3 size){this.id=id;this.pos=pos;this.size=size;}
    }
    private sealed class Batch
    {
        private readonly List<Vector3> pos=new();
        private readonly List<Vector2> uv=new();
        private readonly List<int> tri=new();
        private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float us,float vs)
        {
            int o=pos.Count;pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
            uv.Add(Vector2.zero);uv.Add(new Vector2(0,vs));uv.Add(new Vector2(us,vs));uv.Add(new Vector2(us,0));
            tri.Add(o);tri.Add(o+1);tri.Add(o+2);tri.Add(o);tri.Add(o+2);tri.Add(o+3);
        }
        public void Body(Vector3 center,Vector3 size,float bevel)
        {
            Vector3 h=size*.5f;
            bevel=Mathf.Min(bevel,Mathf.Min(h.x,h.z)*.95f);
            var ring=new List<Vector3>();
            for(int corner=0;corner<4;corner++)
            {
                float start=corner*90;
                foreach(float n in new[]{0f,22.5f,45f,67.5f,90f})
                {
                    float d=(start+n)*Mathf.Deg2Rad;
                    float a=corner==0||corner==3?1:-1;
                    float b=corner<2?1:-1;
                    ring.Add(new Vector3(a*(h.x-bevel)+Mathf.Cos(d)*bevel,0,b*(h.z-bevel)+Mathf.Sin(d)*bevel)+center);
                }
            }
            Vector3 lift=Vector3.up*h.y;
            for(int i=0;i<ring.Count;i++)
            {
                Vector3 a=ring[i],b=ring[(i+1)%ring.Count];
                Quad(a-lift,a+lift,b+lift,b-lift,Vector3.Distance(a,b)/1.35f,size.y/1.35f);
            }
            int top=pos.Count;
            pos.Add(center+lift);uv.Add(new Vector2(.31f,.41f));
            foreach(var x in ring){pos.Add(x+lift);uv.Add(new Vector2(.31f+(x.x-center.x)/1.35f,.41f+(x.z-center.z)/1.35f));}
            for(int i=0;i<ring.Count;i++){tri.Add(top);tri.Add(top+1+(i+1)%ring.Count);tri.Add(top+1+i);}
        }
        public void Tube(Vector3 a,Vector3 b,float radius,int seg=12)
        {
            Vector3 d=(b-a).normalized;
            if(d.sqrMagnitude<.5f)return;
            Vector3 s=Vector3.Cross(d,Mathf.Abs(d.y)>.9f?Vector3.right:Vector3.up).normalized*radius;
            Vector3 t=Vector3.Cross(d,s);
            int k=pos.Count;
            for(int i=0;i<=seg;i++)
            {
                float theta=i*2*Mathf.PI/seg;
                Vector3 p=s*Mathf.Cos(theta)+t*Mathf.Sin(theta);
                pos.Add(a+p);pos.Add(b+p);
                uv.Add(new Vector2((float)i/seg*.4f,0));uv.Add(new Vector2((float)i/seg*.4f,Vector3.Distance(a,b)));
            }
            for(int i=0;i<seg;i++)
            {
                int o=k+i*2;
                tri.Add(o);tri.Add(o+2);tri.Add(o+3);tri.Add(o);tri.Add(o+3);tri.Add(o+1);
            }
        }
        public void Save(Transform root,string folder,string name,Material material)
        {
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            string path=folder+"/"+name+".asset";
            Mesh existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing==null){AssetDatabase.CreateAsset(mesh,path);existing=mesh;}
            else{EditorUtility.CopySerialized(mesh,existing);EditorUtility.SetDirty(existing);UnityEngine.Object.DestroyImmediate(mesh);}
            var go=new GameObject(name){isStatic=true};
            go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=existing;
            go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
    }

    public static void Apply(Transform shell,Transform scenic,string folder)
    {
        var units=new[]{
            new Unit("ColdChain",new Vector3(6.7f,0,10.1f),new Vector3(2.4f,.94f,1.15f)),
            new Unit("Dispatch",new Vector3(-1.72f,0,16.9f),new Vector3(2.5f,1.18f,1.30f)),
            new Unit("PumpCase",new Vector3(6.8f,0,20.8f),new Vector3(1.45f,1.06f,2.15f))
        };
        var painted=Get(Source+"CS_SteelPetrol.mat");var rails=Get(Source+"CS_PatchDeck.mat");
        var ochre=Get(Source+"CS_SteelOcher.mat");var rubber=Get(folder+"/AT_dark_rubber.mat");
        var teal=Get(folder+"/AT_cyan_light.mat");
        foreach(var u in units)
        {
            // Keep the original three obstacles. Only disable their exact original visible skins,
            // not any runtime interaction, transform, rail, or actor.
            var body=shell.GetComponentsInChildren<BoxCollider>(true)
                .Single(c=>Vector3.Distance(c.transform.position,u.pos+Vector3.up*u.size.y*.5f)<.004f);
            Disable(body.transform);
            foreach(var a in scenic.GetComponentsInChildren<MeshRenderer>(true))
            {
                Vector3 p=a.transform.position;
                if((p-(u.pos+Vector3.up*(u.size.y-.09f))).sqrMagnitude<.00005f ||
                   (p-(u.pos+new Vector3(0,u.size.y*.68f,-u.size.z*.5f-.014f))).sqrMagnitude<.00005f)
                    a.enabled=false;
            }
            var detail=new GameObject("Visible replacement / "+u.id).transform;
            detail.SetParent(scenic,false);detail.position=u.pos;
            var shellMesh=new Batch();var iron=new Batch();var pad=new Batch();var badge=new Batch();var led=new Batch();
            float x=u.size.x,y=u.size.y,z=u.size.z;
            shellMesh.Body(new Vector3(0,y*.47f,0),new Vector3(x-.045f,y*.89f,z-.052f),.038f);
            pad.Body(new Vector3(0,y*.87f,0),new Vector3(x-.016f,.038f,z-.018f),.048f);
            iron.Body(new Vector3(0,y-.06f,0),new Vector3(x-.014f,.081f,z-.014f),.049f);
            foreach(float side in new[]{-1f,1f})
            {
                float f=side*(z*.5f-.022f);float w=(x-.22f)*.49f;
                for(int j=0;j<2;j++)
                {
                    float xp=side*((j==0?-1:1)*w*.53f);
                    pad.Body(new Vector3(xp,y*.424f,f),new Vector3(w-.036f,y*.51f,.025f),.019f);
                    shellMesh.Body(new Vector3(xp,y*.425f,f+side*.007f),new Vector3(w-.071f,y*.47f,.027f),.015f);
                    float hp=y*.51f;float z0=f+side*.013f;float z1=f+side*.025f;
                    iron.Tube(new Vector3(xp-.12f,hp,z0),new Vector3(xp-.10f,hp,z1),.012f);
                    iron.Tube(new Vector3(xp-.10f,hp,z1),new Vector3(xp+.10f,hp,z1),.012f);
                    iron.Tube(new Vector3(xp+.10f,hp,z1),new Vector3(xp+.12f,hp,z0),.012f);
                }
                badge.Body(new Vector3(side*x*.37f,y*.694f,f),new Vector3(.158f,.082f,.025f),.006f);
                for(int i=0;i<3;i++) led.Body(new Vector3(side*x*.37f-.044f+i*.042f,y*.694f,f+side*.012f),new Vector3(.021f,.020f,.010f),.003f);
                foreach(float sign in new[]{-1f,1f})
                {
                    iron.Body(new Vector3(sign*(x*.5f-.075f),y*.407f,f),new Vector3(.089f,y*.71f,.032f),.008f);
                    for(int i=0;i<4;i++) iron.Tube(new Vector3(sign*(x*.5f-.076f),y*.18f+i*y*.15f,f),new Vector3(sign*(x*.5f-.076f),y*.18f+i*y*.15f,f+side*.019f),.011f,10);
                }
            }
            shellMesh.Save(detail,folder,"AT_LowerCase_"+u.id+"_Coat",painted);
            iron.Save(detail,folder,"AT_LowerCase_"+u.id+"_Metal",rails);
            pad.Save(detail,folder,"AT_LowerCase_"+u.id+"_Gaskets",rubber);
            badge.Save(detail,folder,"AT_LowerCase_"+u.id+"_Labels",ochre);
            led.Save(detail,folder,"AT_LowerCase_"+u.id+"_Indicators",teal);
        }
        Debug.Log("ATRIUM_LOWER_CASES visible cover shells upgraded=3, source physics retained");
    }

    private static void Disable(Transform t)
    {
        var r=t.GetComponent<MeshRenderer>();
        if(r!=null) r.enabled=false;
    }

    private static Material Get(string path) => AssetDatabase.LoadAssetAtPath<Material>(path) ??
        throw new InvalidOperationException("Missing lower storage material "+path);
}
