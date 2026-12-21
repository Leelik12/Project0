using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class HunterHandSkinTests
{
    const string Folder = "StreetHumans/Hunter/";
    const string EnemyFolder = "Assets/_Project/Prefabs/Enemies/";

    [Test]
    public void AdditiveHunterSkinSpendsOnlyTheOriginalWristBudget()
    {
        var main = Resources.Load<TextAsset>(Folder+"Body");
        var add = Resources.Load<TextAsset>(Folder+"BodyHands");
        Assert.IsNotNull(main); Assert.IsNotNull(add);
        var bytes = main.bytes;
        using var root = new BinaryReader(new MemoryStream(bytes));
        using var side = new BinaryReader(new MemoryStream(add.bytes));
        Assert.AreEqual(0x314d5548u, root.ReadUInt32());
        int header = root.ReadInt32();
        root.BaseStream.Position += header;
        int n = root.ReadInt32();
        long rows = root.BaseStream.Position;
        Assert.AreEqual(0x32444e48u, side.ReadUInt32());
        Assert.AreEqual(bytes.Length, side.ReadInt32());
        uint stamp=2166136261u;
        foreach(byte b in bytes) stamp=unchecked((stamp ^ b)*16777619u);
        Assert.AreEqual(stamp, side.ReadUInt32());
        int bytesInHeader=side.ReadInt32();
        side.BaseStream.Position+=bytesInHeader;
        int patches=side.ReadInt32();
        Assert.That(patches, Is.InRange(1500,n/8));
        var effective=new HashSet<int>();
        int last=-1;
        for(int p=0;p<patches;p++)
        {
            int i=side.ReadInt32(); Assert.That(i,Is.InRange(last+1,n-1)); last=i;
            var ids=side.ReadBytes(4); var weights=side.ReadBytes(4);
            Assert.AreEqual(255,weights.Sum(b=>(int)b));
            root.BaseStream.Position=rows+40L*i+32;
            var originalIds=root.ReadBytes(4); var originalWeights=root.ReadBytes(4);
            int[] collapsed=new int[17], original=new int[17];
            for(int j=0;j<4;j++)
            {
                original[originalIds[j]]+=originalWeights[j];
                if(weights[j]==0) continue;
                int id=ids[j];
                if(id>=17)
                {
                    Assert.That(id,Is.InRange(17,46));
                    effective.Add(id);
                    id=id<32?7:13; // left or right palm in the unchanged legacy ordering
                }
                collapsed[id]+=weights[j];
            }
            CollectionAssert.AreEqual(original, collapsed);
        }
        Assert.AreEqual(30,effective.Count);
        Assert.AreEqual(side.BaseStream.Length, side.BaseStream.Position);
    }

    [TestCase("EnemyWithPistol1")]
    [TestCase("EnemySniper")]
    public void OriginalFingerprintArmatureActuallyDeformsFingersWithoutMovingMuzzle(string prefab)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(EnemyFolder+prefab+".prefab");
        Assert.IsNotNull(source);
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(source);
        var before=new Mesh();var after=new Mesh();
        try
        {
            var owner=instance.GetComponent<EnemyStateManager>();
            Assert.IsNotNull(owner);
            Assert.IsNotNull(owner.animator);
            Assert.IsTrue(SteamHumanArt.TryBuild(owner.animator,instance.transform,"Hunter"));
            var skin=instance.transform.Find("Street Human Hunter").GetComponent<SkinnedMeshRenderer>();
            Assert.AreEqual(47,skin.bones.Length, prefab+" should accept the optional real hand rig");
            Assert.AreEqual(47,skin.sharedMesh.bindposes.Length);
            var originalMuzzle=instance.GetComponentInChildren<EnemyGun>(true)?.firePoint;
            Vector3 muzzlePos=originalMuzzle ? originalMuzzle.position : Vector3.zero;
            Quaternion muzzleRot=originalMuzzle ? originalMuzzle.rotation : Quaternion.identity;
            skin.BakeMesh(before);
            const int rightMiddleIntermediate=39; // Legacy 17; left 15; right Thumb/Index six; Middle stage 2
            var phalanx=skin.bones[rightMiddleIntermediate];
            Assert.That(phalanx.name,Does.Contain("RightHandMiddle2"));
            phalanx.localRotation *= Quaternion.AngleAxis(38f,Vector3.right);
            skin.BakeMesh(after);
            var b=before.vertices; var a=after.vertices; var w=skin.sharedMesh.boneWeights;
            int moving=0;
            for(int i=0;i<a.Length;i++)
            {
                var wi=w[i];
                bool affects=wi.boneIndex0==rightMiddleIntermediate && wi.weight0>.06f ||
                    wi.boneIndex1==rightMiddleIntermediate && wi.weight1>.06f ||
                    wi.boneIndex2==rightMiddleIntermediate && wi.weight2>.06f ||
                    wi.boneIndex3==rightMiddleIntermediate && wi.weight3>.06f;
                if(affects && (a[i]-b[i]).sqrMagnitude>.000001f) ++moving;
            }
            Assert.That(moving,Is.GreaterThan(30));
            if(originalMuzzle)
            {
                Assert.That(Vector3.Distance(muzzlePos,originalMuzzle.position),Is.LessThan(.0001f));
                Assert.That(Quaternion.Angle(muzzleRot,originalMuzzle.rotation),Is.LessThan(.01f));
            }
        }
        finally
        {
            Object.DestroyImmediate(after);
            Object.DestroyImmediate(before);
            Object.DestroyImmediate(instance);
        }
    }
}

