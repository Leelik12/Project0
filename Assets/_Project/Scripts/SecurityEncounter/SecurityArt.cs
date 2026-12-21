using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// Shared hard-surface kit. Each unit owns transforms only; materials and meshes are never per-frame allocations.
internal sealed class SecurityArt
{
    internal static readonly Color Amber = new(1f, .43f, .09f);
    internal static readonly Color Violet = new(.79f, .25f, 1f);
    internal static readonly Color Cyan = new(.15f,.84f,1f);
    private static Material armor, graphite, steel, warmGlow, coldGlow, violetGlow, line;
    private static Mesh plate, shroud, hoop;
    private readonly Transform model, left, right, leftBoot, rightBoot, head, bar;
    private readonly MeshRenderer eye, chest;
    private readonly TMP_Text title;
    private bool phase2;

    public SecurityArt(Transform model, bool guard)
    {
        InitLibrary();
        this.model = model;
        var casing=new SecurityChromeShells(model);
        if(guard)
        {
            casing.Add(model,"KBody");
            leftBoot=Anchor(model,new Vector3(-.171f,.837f,0));rightBoot=Anchor(model,new Vector3(.171f,.837f,0));
            left=Anchor(model,new Vector3(-.421f,1.64f,-.015f));right=Anchor(model,new Vector3(.421f,1.64f,-.015f));
            head=Anchor(model,new Vector3(0,1.94f,0));
            casing.Add(leftBoot,"KLegL");casing.Add(rightBoot,"KLegR");casing.Add(left,"KArmL");casing.Add(right,"KArmR");casing.Add(head,"KHead");
            chest=Piece(model,shroud,warmGlow,new(0,1.33f,.284f),new(.138f,.021f,.138f),new(90,0,0)).GetComponent<MeshRenderer>();
            eye=Piece(head,shroud,warmGlow,new(.063f,.040f,.221f),new(.058f,.014f,.058f),new(90,0,0)).GetComponent<MeshRenderer>();
        }
        else
        {
            casing.Add(model,"GBody");
            left=Anchor(model,new(-.421f,-.002f,-.023f));right=Anchor(model,new(.421f,-.002f,-.023f));
            casing.Add(left,"GWingL");casing.Add(right,"GWingR");
            eye=Piece(model,shroud,coldGlow,new(0,-.025f,.341f),new(.166f,.027f,.166f),new(90,0,0)).GetComponent<MeshRenderer>();
        }
        casing.InstallLod();

        if (guard)
        {
            Transform sign = Anchor(model, new(0,2.52f,0));
            if(!Application.isPlaying) sign.localRotation=Quaternion.Euler(0,180,0); // preview: face outward; runtime uses the billboard
            sign.gameObject.AddComponent<SecurityBillboard>();
            Piece(sign, plate, graphite, Vector3.zero, new(.89f,.072f,.025f));
            bar = Anchor(sign, new(.42f,0,-.024f));
            Piece(bar, plate, warmGlow, new(-.42f,0,0), new(.84f,.041f,.016f));
            var label = new GameObject("Encounter title");
            label.transform.SetParent(sign, false);
            label.transform.localPosition = new Vector3(0,.14f,0);
            title = label.AddComponent<TextMeshPro>();
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
            if (font != null) title.font = font;
            title.fontSize = 1.65f;
            title.alignment = TextAlignmentOptions.Center;
            title.color = new Color(.93f,.96f,1f);
            title.text = "K-04   /   I";
            title.rectTransform.sizeDelta = new Vector2(3f,.39f);
        }
    }

    public void Animate(bool guard, int phase, float hp, float charge, float motion)
    {
        float t = Time.time;
        if (!guard)
        {
            left.localRotation = Quaternion.Euler(12f*charge,20f*charge,12f*Mathf.Sin(t*4.2f));
            right.localRotation = Quaternion.Euler(12f*charge,-20f*charge,-12f*Mathf.Sin(t*4.2f));
            eye.sharedMaterial = charge > .01f ? warmGlow : coldGlow;
            return;
        }
        float stride = Mathf.Sin(t*7.5f) * motion * 18f;
        left.localRotation = Quaternion.Euler(stride - charge*106f, 0, charge*8f);
        right.localRotation = Quaternion.Euler(-stride - charge*106f, 0, -charge*8f);
        leftBoot.localRotation = Quaternion.Euler(-stride*.69f,0,0);
        rightBoot.localRotation = Quaternion.Euler(stride*.69f,0,0);
        model.localPosition = Vector3.up*(Mathf.Abs(Mathf.Cos(t*7.5f))*.032f*motion-.058f*charge);
        head.localRotation = Quaternion.Euler(-19f*charge,0,0);
        if (bar != null) bar.localScale = new Vector3(hp,1,1);
        if (phase == 2 && !phase2)
        {
            phase2 = true;
            chest.sharedMaterial = eye.sharedMaterial = violetGlow;
            bar.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = violetGlow;
            title.text = "K-04   /   II";
        }
    }

    public static LineRenderer Ring(string name, Transform owner)
    {
        InitLibrary();
        Transform t = Anchor(owner, Vector3.zero);
        t.name = name;
        var ring = t.gameObject.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = 56;
        ring.sharedMaterial = line;
        ring.shadowCastingMode = ShadowCastingMode.Off;
        ring.receiveShadows = false;
        for (int i=0; i<ring.positionCount; ++i)
        {
            float a = i * 2f * Mathf.PI / ring.positionCount;
            ring.SetPosition(i, new(Mathf.Cos(a),0,Mathf.Sin(a)));
        }
        ring.enabled = false;
        return ring;
    }

    private static Transform Anchor(Transform parent, Vector3 position)
    {
        var t = new GameObject("Security shape").transform;
        t.SetParent(parent,false);
        t.localPosition = position;
        return t;
    }

    private static Transform Piece(Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 scale, Vector3 euler=default, bool small=false)
    {
        var t = Anchor(parent,position);
        if(small) t.name="Security trim";
        t.localScale=scale;
        t.localRotation=Quaternion.Euler(euler);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=material;
        r.lightProbeUsage=LightProbeUsage.BlendProbes;
        return t;
    }

    private static Material Matte(Shader shader, Color color, float metal, float smooth, bool emit)
    {
        var m = new Material(shader) {name="Security " + color, hideFlags=HideFlags.DontSave};
        m.SetColor("_BaseColor",color);
        m.SetFloat("_Metallic",metal);
        m.SetFloat("_Smoothness",smooth);
        if (emit) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",color*2.7f); }
        return m;
    }

    private static void InitLibrary()
    {
        if (armor != null) return;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader=Shader.Find("Universal Render Pipeline/Unlit");
        armor=Matte(shader,new Color(.37f,.48f,.53f),.42f,.46f,false);
        steel=Matte(shader,new Color(.19f,.26f,.31f),.67f,.42f,false);
        graphite=Matte(shader,new Color(.041f,.062f,.078f),.18f,.34f,false);
        warmGlow=Matte(shader,Amber,.2f,.64f,true);
        coldGlow=Matte(shader,Cyan,.2f,.63f,true);
        violetGlow=Matte(shader,Violet,.15f,.63f,true);
        Shader signal=Resources.Load<Shader>("ZeroSecuritySignal");
        line=new Material(signal != null ? signal : shader) {name="Energy boundary",hideFlags=HideFlags.DontSave};
        plate=Shape(8, false, false); shroud=Shape(32,false,true); hoop=Shape(16,true,true);
    }

    // Manufactured form: octagonal boundary with narrow bevels top and bottom; smooth geometry where desired.
    private static Mesh Shape(int sides, bool hole, bool circle)
    {
        var verts=new System.Collections.Generic.List<Vector3>();
        var tri=new System.Collections.Generic.List<int>();
        var rings=hole ? new[]{(.35f,-.50f),(.45f,-.50f),(.50f,-.35f),(.50f,.35f),(.45f,.50f),(.35f,.50f)}
                       : new[]{(0f,-.50f),(.42f,-.50f),(.50f,-.33f),(.50f,.33f),(.42f,.50f),(0f,.50f)};
        var plateRim = new[]{new Vector2(.76f,1),new Vector2(1,.76f),new Vector2(1,-.76f),new Vector2(.76f,-1),new Vector2(-.76f,-1),new Vector2(-1,-.76f),new Vector2(-1,.76f),new Vector2(-.76f,1)};
        for(int r=0;r<rings.Length;++r)
            for(int i=0;i<sides;++i)
            {
                float a=i*2f*Mathf.PI/sides;
                Vector2 rim=circle?new Vector2(Mathf.Sin(a),Mathf.Cos(a)):plateRim[i];
                verts.Add(new Vector3(rim.x*rings[r].Item1,rings[r].Item2,rim.y*rings[r].Item1));
            }
        for(int r=0;r<(hole?rings.Length:rings.Length-1);++r)
            for(int i=0;i<sides;++i)
            {
                int next=(i+1)%sides, a=r*sides+i, b=r*sides+next,c=((r+1)%rings.Length)*sides+i,d=((r+1)%rings.Length)*sides+next;
                if(hole || r!=rings.Length-2) {tri.Add(a);tri.Add(d);tri.Add(c);}
                if(hole || r!=0) {tri.Add(a);tri.Add(b);tri.Add(d);}
            }
        var mesh=new Mesh {name="Security metal profile",hideFlags=HideFlags.DontSave};
        mesh.SetVertices(verts);
        mesh.SetTriangles(tri,0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
