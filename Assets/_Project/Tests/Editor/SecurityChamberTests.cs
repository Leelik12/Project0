using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class SecurityChamberTests
{
    [Test]
    public void RealFourthFloorBuildsWindowsWithOldCollisionAndDecoratesWithoutNewColliders()
    {
        const string path = "Assets/_Project/Scenes/HappyRoomAndSmallBossfight.unity";
        var scene = EditorSceneManager.OpenPreviewScene(path);
        try
        {
            var room=scene.GetRootGameObjects().Single(r=>r.name=="Room");
            var wall=room.transform.Find("Walls").Cast<Transform>().SingleOrDefault(t=>
                t.name=="Wall Plain (10)" && Mathf.Abs(t.position.x-SecurityChamber.Entry.x)<.17f && Mathf.Abs(t.position.z-25.60f)<.17f);
            Assert.IsNotNull(wall);
            var barrier=wall.GetComponentInChildren<BoxCollider>(true);
            Assert.IsNotNull(barrier);
            Vector3 authored=barrier.transform.position;
            Assert.IsTrue(SecurityChamber.Build(scene));
            Assert.IsTrue(SecurityChamber.Build(scene), "Repeated scene hook should not make a second chamber.");
            GameObject stage=scene.GetRootGameObjects().Single(r=>r.name==SecurityChamber.StageName);
            Assert.AreEqual(2,stage.GetComponentsInChildren<Transform>().Count(t=>t.name=="Laminated observation panel"));
            Assert.IsTrue(barrier.enabled && barrier.gameObject.activeInHierarchy);
            Assert.AreEqual(authored,barrier.transform.position);
            Assert.IsFalse(wall.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled));
            Assert.AreEqual(0,stage.GetComponentsInChildren<Collider>().Length);
            Assert.AreEqual(2,stage.GetComponentsInChildren<Light>().Count(l=>l.shadows==LightShadows.None));
            Assert.IsNotNull(stage.transform.Find("K04 Exit Audio"));
            Transform retrofit=stage.transform.Find("K-04 · Independent splice station");
            Assert.IsNotNull(retrofit);
            Assert.IsTrue(stage.transform.Cast<Transform>().Any(t=>t.name=="Old lounge / converted night workshop"));
            var loaded=retrofit.GetComponentsInChildren<MeshRenderer>()
                .Where(r=>r.sharedMaterial!=null && r.sharedMaterial.HasProperty("_BaseMap"))
                .Select(r=>r.sharedMaterial.GetTexture("_BaseMap")).Where(t=>t!=null).Select(t=>t.name).Distinct().ToArray();
            CollectionAssert.IsSubsetOf(new[]{"CS_PatchDeck_Base","CS_GlossGrime_Base"},loaded);
            var scanned=Resources.Load<SecurityChamberFinishLibrary>("K04Materials/ScannedFinishes");
            Assert.IsNotNull(scanned);
            Assert.IsNotNull(scanned.sheetSteel.GetTexture("_BumpMap"));
            Assert.IsNotNull(scanned.layeredConcrete.GetTexture("_MetallicGlossMap"));
            Assert.IsTrue(retrofit.GetComponentsInChildren<MeshRenderer>().Any(r=>r.sharedMaterial!=null &&
                r.sharedMaterial.name=="Aged warm ceramic paint" &&
                r.sharedMaterial.GetTexture("_MetallicGlossMap")==scanned.layeredConcrete.GetTexture("_MetallicGlossMap")));
            Transform lounge=room.transform.Find("PropsBldushnik");
            Assert.IsFalse(lounge.Find("MirrorPlate_Filled Variant (1)").gameObject.activeSelf);
            Assert.IsFalse(lounge.Find("Bowl_Apt_01").gameObject.activeSelf);
            Assert.IsTrue(lounge.Find("MirrorPlate_Filled Variant").gameObject.activeSelf);
            Assert.IsTrue(lounge.Find("Table_Coffee_01").gameObject.activeSelf);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
