using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

public sealed class ChromeOperatorArtTests
{
    GameObject owner;
    [SetUp] public void Setup(){owner=new GameObject("Isolated operator test");}
    [TearDown] public void Cleanup(){Object.DestroyImmediate(owner);}
    Transform Node(GameObject visual,string name)=>visual.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
    [Test] public void CompleteStudioFigureHasOneTexturedAtlasAndHumanScale()
    {
        var figure=ChromePlayerArt.Build(owner.transform);Assert.NotNull(figure);
        var renderers=figure.GetComponentsInChildren<MeshRenderer>();
        Assert.AreEqual(15,renderers.Length);Assert.AreEqual(1,renderers.Select(r=>r.sharedMaterial).Distinct().Count());
        var mat=renderers[0].sharedMaterial;
        foreach(var map in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})Assert.NotNull(mat.GetTexture(map),map);
        Bounds b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
        Assert.That(b.size.y,Is.InRange(1.7f,1.9f));Assert.That(b.size.x,Is.InRange(.5f,.77f));
        Assert.Greater(Node(figure,"P_Head").position.y,Node(figure,"P_Torso").position.y);
        Assert.IsTrue(Node(figure,"P_Head").gameObject.activeInHierarchy);
        Assert.IsTrue(Node(figure,"P_GloveR").gameObject.activeInHierarchy);
        Assert.AreSame(figure,ChromePlayerArt.Build(owner.transform));
    }
    [Test] public void TrackedBodyDoesNotDuplicateHandsHeadPhysicsOrControllers()
    {
        var head=new GameObject("Camera");head.transform.SetParent(owner.transform,false);head.transform.localPosition=Vector3.up*1.72f;
        head.AddComponent<Camera>();var l=new GameObject("Left Controller");l.transform.SetParent(owner.transform,false);l.transform.localPosition=new Vector3(-.25f,1.14f,.38f);
        var r=new GameObject("Right Controller");r.transform.SetParent(owner.transform,false);r.transform.localPosition=new Vector3(.25f,1.14f,.38f); // right controller regression
        var source=owner.AddComponent<XRBodyColliderSync>();var so=new SerializedObject(source);
        so.FindProperty("cameraTransform").objectReferenceValue=head.transform;so.ApplyModifiedPropertiesWithoutUndo();
        Vector3 p=l.transform.position;var before=head.transform.position;
        var figure=ChromePlayerArt.Bind(source);Assert.IsNotNull(figure);Assert.AreSame(figure,ChromePlayerArt.Bind(source));
        Assert.IsFalse(Node(figure,"P_Head").gameObject.activeInHierarchy);
        Assert.IsFalse(Node(figure,"P_GloveL").gameObject.activeInHierarchy);
        Assert.IsTrue(Node(figure,"P_Torso").gameObject.activeInHierarchy);
        Assert.IsEmpty(figure.GetComponentsInChildren<Collider>(true));Assert.IsEmpty(figure.GetComponentsInChildren<Rigidbody>(true));
        Assert.AreEqual(p,l.transform.position);Assert.AreEqual(before,head.transform.position);
        var sleeves=figure.GetComponentsInChildren<MeshRenderer>().Where(x=>x.name.StartsWith("P_Forearm")).Select(x=>x.bounds.center.x).OrderBy(x=>x).ToArray();
        Assert.Less(sleeves[0],-.16f,"Left forearm crosses the chest");Assert.Greater(sleeves[1],.16f,"Right forearm crosses the chest");
    }
    [Test] public void NoLocalHeadProducesNoVisualOrCollider()
    {
        var source=owner.AddComponent<XRBodyColliderSync>();var so=new SerializedObject(source);
        so.FindProperty("cameraTransform").objectReferenceValue=null;so.ApplyModifiedPropertiesWithoutUndo();
        Assert.IsNull(ChromePlayerArt.Bind(source));Assert.AreEqual(0,owner.transform.childCount);
    }
}

