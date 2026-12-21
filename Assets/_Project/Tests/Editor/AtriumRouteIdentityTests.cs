using NUnit.Framework;
using UnityEngine;

public class AtriumRouteIdentityTests
{
    [TestCase("Entry",true),TestCase("Gallery",true),TestCase("Service",true),TestCase("Lift",true)]
    [TestCase("West",true),TestCase("Upper",true),TestCase("Lower",true),TestCase("Kiosk",true),TestCase("Exit",true),TestCase("Landing",true)]
    [TestCase("RouteMap",true),TestCase("TransitNotices",false),TestCase("Maintenance",false)]
    public void IdentityUsesSharedAtlasesAndLegibleMaterials(string id,bool lit)
    {
        var m=AtriumRouteProps.Resolve(id);
        Assert.NotNull(m, id);
        Assert.AreEqual("ATX_RouteAtlas",m.mainTexture.name);
        Assert.AreEqual(new Vector2Int(2048,2048),new Vector2Int(m.mainTexture.width,m.mainTexture.height));
        if (lit)
        {
            Assert.AreEqual("ProjectZero/Atrium Route Diffuser",m.shader.name,"The actual player binding must not depend on URP Lit's stripped _EMISSION keyword.");
            Assert.GreaterOrEqual(m.FindPass("Route Diffuser Forward"),0);
            Assert.That(m.GetFloat("_Gain"),Is.InRange(.85f,1.3f));
            var lamp=m.GetTexture("_EmissionMap");
            Assert.NotNull(lamp);
            Assert.AreEqual("ATX_RouteEmission",lamp.name);
            Assert.AreEqual(m.mainTextureScale,m.GetTextureScale("_EmissionMap"),"Artwork and backlight must address the exact same tile.");
            Assert.AreEqual(m.mainTextureOffset,m.GetTextureOffset("_EmissionMap"));
        }
        else
        {
            Assert.AreEqual("Universal Render Pipeline/Lit",m.shader.name);
            Assert.IsFalse(m.IsKeywordEnabled("_EMISSION"));
        }
        Assert.That(m.mainTextureOffset.x,Is.InRange(0f,.99f));
        Assert.That(m.mainTextureOffset.y,Is.InRange(0f,.99f));
        Assert.That(m.mainTextureScale.x+m.mainTextureOffset.x,Is.LessThan(1.001f));
        Assert.That(m.mainTextureScale.y+m.mainTextureOffset.y,Is.LessThan(1.001f));
    }

    [Test]
    public void RouteMapAndDestinationFacesReadLeftToRightFromTheirActualFront()
    {
        var mesh=UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(AtriumRouteProps.AssetRoot+"ATX_PanelFace.asset");
        Assert.NotNull(mesh);
        var uv=mesh.uv; var verts=mesh.vertices;
        // Seen from local +Z with +Y up, camera-right points toward -X.
        Assert.Greater(uv[0].x,uv[1].x);
        Assert.Less(verts[0].x,verts[1].x);
        Assert.Less(uv[0].y,uv[2].y);
    }

    [Test]
    public void HazardIsARealRepeatTileWithNormalAndNoEmission()
    {
        var m=AtriumRouteProps.Resolve("TactileHazard");
        Assert.NotNull(m);
        Assert.AreEqual(TextureWrapMode.Repeat,m.mainTexture.wrapMode);
        Assert.AreEqual(512,m.mainTexture.width);
        Assert.NotNull(m.GetTexture("_BumpMap"));
        Assert.IsFalse(m.IsKeywordEnabled("_EMISSION"));
    }

    [Test]
    public void RouteSignsCoverBothPathsAndTheirConvergence()
    {
        Assert.Less(AtriumRouteProps.GallerySign.x,0f);
        Assert.Greater(AtriumRouteProps.ServiceSign.x,0f);
        Assert.Greater(AtriumRouteProps.GallerySign.y-AtriumRouteProps.ServiceSign.y,2.8f);
        Assert.Less(AtriumRouteProps.MapStand.z,AtriumRouteProps.ServiceSign.z);
        Assert.Greater(AtriumRouteProps.LiftSign.z,AtriumRouteProps.GallerySign.z);
    }
}
