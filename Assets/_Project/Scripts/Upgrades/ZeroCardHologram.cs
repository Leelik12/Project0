using UnityEngine;
using UnityEngine.UI;

/// <summary>Single lightweight, non-interactive graphic in the existing icon socket. Existing icon and text stay intact.</summary>
public sealed class ZeroCardHologram : MaskableGraphic
{
    private UpgradeCardData card;
    private bool icon, sold;
    private static Material shared;
    private static int users;
    private bool ownsUser;

    public static void Bind(Image host,UpgradeCardData data,Color tint,bool sold)
    {
        if(!host || !data)return;
        var view=host.GetComponentInChildren<ZeroCardHologram>(true);
        if(!view)
        {
            var g=new GameObject("Hologram preview",typeof(RectTransform),typeof(CanvasRenderer));
            g.layer=host.gameObject.layer;
            var t=(RectTransform)g.transform;t.SetParent(host.rectTransform,false);t.anchorMin=Vector2.zero;t.anchorMax=Vector2.one;t.offsetMin=t.offsetMax=Vector2.zero;
            view=g.AddComponent<ZeroCardHologram>();view.raycastTarget=false;
            if(!shared){var s=Resources.Load<Shader>("ZeroHoloCard");if(s && s.isSupported)shared=new Material(s){name="Holographic card previews"};}
            if(shared){view.material=shared;users++;view.ownsUser=true;}
        }
        view.card=data;view.icon=data.icon!=null;view.sold=sold;
        view.color=sold?new Color(.43f,.50f,.53f,.53f):Color.Lerp(new Color(.29f,.92f,1,.92f),tint,.36f);
        view.SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(!card)return;
        Rect r=GetPixelAdjustedRect();float h=Mathf.Min(r.width,r.height)*.48f;if(h<1)return;
        Vector2 mid=r.center, glyphOffset=Vector2.zero; float glyphScale=1; Color32 c=color;
        void Line(float ax,float ay,float bx,float by,float width=0.052f)
        {
            Vector2 a=glyphOffset+new Vector2(ax,ay)*glyphScale,b=glyphOffset+new Vector2(bx,by)*glyphScale,v=b-a;if(v.sqrMagnitude<.00001f)return;
            Vector2 n=new Vector2(-v.y,v.x).normalized*width*.5f*Mathf.Lerp(.70f,1,glyphScale);int k=vh.currentVertCount;
            void V(Vector2 p){vh.AddVert(mid+p*h,c,new Vector2(p.x*.5f+.5f,p.y*.5f+.5f));}
            V(a-n);V(a+n);V(b+n);V(b-n);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
        }
        void Loop(float radius,int sides,float phase,float aspect=1)
        {
            for(int i=0;i<sides;i++){float a=phase+i*2*Mathf.PI/sides,b=phase+(i+1)*2*Mathf.PI/sides;
                Line(radius*Mathf.Cos(a)*aspect,radius*Mathf.Sin(a),radius*Mathf.Cos(b)*aspect,radius*Mathf.Sin(b));}
        }
        // Open registration brackets stay clear of existing authored icon artwork.
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2){Line(x*.91f,y*.89f,x*.64f,y*.89f);Line(x*.91f,y*.89f,x*.91f,y*.63f);}
        if(sold){Line(.48f,-.57f,.60f,-.71f);Line(.60f,-.71f,.82f,-.45f);return;}
        // The shipping cards all have art. Draw a tiny signal diagram in the side gutter, not across the icon.
        // On unillustrated cards the same effect preview instead fills the center.
        if(icon)
        {
            float aspect=r.width/(2*h);
            if(aspect>1.25f){glyphScale=.54f;glyphOffset=new Vector2(aspect-.36f,-.41f);}
            else {glyphScale=.41f;glyphOffset=new Vector2(.64f,-.60f);}
        }
        switch(card.effect)
        {
            case UpgradeEffect.Regeneration: case UpgradeEffect.HealthBoost: case UpgradeEffect.Propital:
            case UpgradeEffect.KillHeal: case UpgradeEffect.ModLeech:
                Line(-.45f,0,.45f,0,.15f);Line(0,-.45f,0,.45f,.15f);return;
            case UpgradeEffect.Armor:
                Line(-.44f,.42f,.44f,.42f,.10f);Line(-.44f,.42f,-.33f,-.14f,.10f);Line(.44f,.42f,.33f,-.14f,.10f);
                Line(-.33f,-.14f,0,-.44f,.10f);Line(.33f,-.14f,0,-.44f,.10f);return;
            case UpgradeEffect.SpeedAfterDamage: case UpgradeEffect.StrongLegs: case UpgradeEffect.Sandevistan: case UpgradeEffect.FireRate:
                for(int j=0;j<2;j++){float x=(j-.5f)*.39f;Line(x-.14f,.32f,x+.12f,0,.10f);Line(x+.12f,0,x-.14f,-.32f,.10f);}return;
            case UpgradeEffect.ModRicochet:
                Line(-.55f,-.35f,0,.36f,.10f);Line(0,.36f,.48f,-.18f,.10f);Line(-.28f,.42f,.28f,.42f,.08f);return;
            case UpgradeEffect.ModPiercing:
                Line(-.55f,-.4f,.55f,.4f,.11f);Line(-.15f,-.38f,-.15f,.34f);Line(.14f,-.34f,.14f,.38f);return;
            case UpgradeEffect.ShortCircuit: case UpgradeEffect.AddGrenadeEmp:
                Line(.12f,.52f,-.37f,0,.10f);Line(-.37f,0,.20f,0,.10f);Line(.20f,0,-.14f,-.52f,.10f);return;
            case UpgradeEffect.ModIncendiary: case UpgradeEffect.ModExplosive: case UpgradeEffect.AddGrenade: case UpgradeEffect.AddGrenadeSticky:
                Loop(.22f,5,0);for(int j=0;j<6;j++){float a=j*Mathf.PI/3;Vector2 v=new(Mathf.Cos(a),Mathf.Sin(a));Line(v.x*.34f,v.y*.34f,v.x*.53f,v.y*.53f,.09f);}return;
            case UpgradeEffect.OpticalCamo: case UpgradeEffect.AddGrenadeSmoke:
                for(int j=0;j<3;j++){float y=(j-1)*.25f;Line(-.47f,y,-.09f,y+.08f,.082f);Line(-.09f,y+.08f,.44f,y-.08f,.082f);}return;
            case UpgradeEffect.MagazineSize: case UpgradeEffect.HeadshotAmmo:
                for(int j=0;j<3;j++){float x=(j-1)*.29f;Line(x,-.34f,x,.12f+j*.10f,.13f);}return;
        }
        // Unlisted effects use a category silhouette rather than a misleading generic numeric buff.
        switch(card.category)
        {
            case UpgradeCategory.Implant:
                Loop(.55f,6,Mathf.PI/2);Line(-.44f,0,-.22f,0);Line(-.22f,0,-.1f,.26f);
                Line(-.1f,.26f,.05f,-.22f);Line(.05f,-.22f,.20f,.07f);Line(.20f,.07f,.42f,.07f);break;
            case UpgradeCategory.WeaponUpgrade:
                Loop(.53f,4,0);Loop(.26f,4,0);Line(-.70f,.20f,-.43f,.20f);Line(.43f,-.20f,.70f,-.20f);break;
            default:
                for(int j=0;j<3;j++){float x=(j-1)*.31f;Line(x-.17f,.28f,x+.08f,0);Line(x+.08f,0,x-.17f,-.28f);}
                Line(-.53f,-.45f,.48f,-.45f);break;
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if(ownsUser && --users==0 && shared){Destroy(shared);shared=null;}
    }
}
