using System.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class AtriumSceneTests
{
    private Scene scene;
    private bool opened;

    [SetUp]
    public void Open()
    {
        scene = SceneManager.GetSceneByPath(AtriumSceneBuilder.ScenePath);
        if (!scene.isLoaded)
        {
            scene = EditorSceneManager.OpenScene(AtriumSceneBuilder.ScenePath, OpenSceneMode.Additive);
            opened = true;
        }
    }

    [TearDown]
    public void Close()
    {
        if (opened && scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        opened = false;
    }

    private T[] Find<T>() where T:Component =>
        scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();

    [Test]
    public void AtriumHasAnActualCampaignRigAndWorkingObjectives()
    {
        Assert.That(EditorBuildSettings.scenes[7].path, Is.EqualTo(AtriumSceneBuilder.ScenePath));
        Assert.That(EditorBuildSettings.scenes[7].enabled, Is.True);
        Assert.That(AssetDatabase.AssetPathToGUID(AtriumSceneBuilder.ScenePath),Is.EqualTo(AtriumSceneBuilder.SceneGuid));
        var player=Find<PlayerHealth>().Single();
        Assert.That(player.controller.transform.IsChildOf(player.transform),Is.True);
        Assert.That(player.katana.transform.IsChildOf(player.transform),Is.True);
        Assert.That(player.MenuCanvas.GetComponentInParent<Canvas>(true).GetComponent<TrackedDeviceGraphicRaycaster>(),Is.Not.Null);
        Assert.That(Find<Camera>().Count(c=>c.CompareTag("MainCamera")),Is.EqualTo(1));
        var manager=Find<LevelManager>().Single();
        Assert.That(manager.enemies.Length,Is.EqualTo(9));
        Assert.That(manager.enemies.Count(e=>e != null && e.name.StartsWith("Overhaul / ",System.StringComparison.Ordinal)),Is.EqualTo(2));
        Assert.That(manager.enemies.All(e=>e.scene==scene && e.GetComponentInChildren<EnemyHealth>(true)!=null),Is.True);
        Assert.That(Find<ItemPickupTrigger>().Single().levelManager,Is.SameAs(manager));
        var exit=Find<ElevatorController>().Single();
        Assert.That(exit.GetComponent<BoxCollider>().isTrigger,Is.True);
        Assert.That(exit.CurrentBuildScene,Is.EqualTo(7));
        var spawn=Find<WeaponSpawnManager>().Single();
        Assert.That(spawn.akmFixture(),Is.True);
        Assert.That(spawn.ammoSpawnPoint1.position.y-spawn.ammoSpawnPoint3.position.y,Is.GreaterThan(2.5f));
    }

    [Test]
    public void BakedNavMeshConnectsEntryBothRoutesAndEveryEnemyToExit()
    {
        var surface=Find<NavMeshSurface>().Single();
        Assert.That(surface.navMeshData,Is.Not.Null);
        var data=NavMesh.AddNavMeshData(surface.navMeshData,surface.transform.position,surface.transform.rotation);
        try
        {
            Vector3 start=Point(AtriumSceneBuilder.Arrival);
            Vector3 upper=Point(AtriumSceneBuilder.UpperRoute);
            Vector3 lower=Point(AtriumSceneBuilder.ServiceRoute);
            Vector3 merge=Point(AtriumSceneBuilder.Convergence);
            Vector3 end=Point(AtriumSceneBuilder.Lift);
            Assert.That(upper.y-lower.y,Is.GreaterThan(2.6f));
            Path(start,upper); Path(upper,merge);
            Path(start,lower); Path(lower,merge);
            Path(merge,end);
            foreach(var enemy in Find<LevelManager>().Single().enemies) Path(Point(enemy.transform.position),merge);
        }
        finally { NavMesh.RemoveNavMeshData(data); }

        Vector3 Point(Vector3 p)
        {
            Assert.That(NavMesh.SamplePosition(p,out var hit,.8f,NavMesh.AllAreas),Is.True,p.ToString());
            return hit.position;
        }

        void Path(Vector3 a,Vector3 b)
        {
            var path=new NavMeshPath();
            Assert.That(NavMesh.CalculatePath(a,b,NavMesh.AllAreas,path),Is.True,a+" --> "+b);
            Assert.That(path.status,Is.EqualTo(NavMeshPathStatus.PathComplete),a+" --> "+b);
        }
    }


    [Test]
    public void NightGradeAndNeonKeepTheSceneReadableWithoutNewPhysics()
    {
        var grade = Find<UnityEngine.Rendering.Volume>().Single(v => v.name == "AT / night grade");
        Assert.That(grade.isGlobal, Is.True);
        Assert.That(grade.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom), Is.True);
        Assert.That(bloom.threshold.value, Is.GreaterThanOrEqualTo(1f));
        Assert.That(bloom.maxIterations.value, Is.LessThanOrEqualTo(4));

        var signs = Find<Transform>().Where(t=>t.name.StartsWith("Neon / ")).ToArray();
        foreach (var clip in new[] {"NIGHT TRANSIT", "AFTERHOUR", "RELAY 033", "KROMA", "HOT TEA", "CELL 24"})
            Assert.That(signs.Any(t => t.name== "Neon / " + clip), Is.True, clip);
        Assert.That(signs.Select(t=>t.parent).Distinct().Count(), Is.EqualTo(3));

        var glow = Find<MeshRenderer>().Where(m => m.sharedMaterial != null &&
            m.sharedMaterial.name.Contains("_tube_core")).ToArray();
        Assert.That(glow, Is.Not.Empty);
        foreach (var r in glow)
        {
            Assert.That(r.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(300));
            Assert.That(r.sharedMaterial.GetColor("_BaseColor").maxColorComponent, Is.GreaterThan(2f));
            Assert.That(r.GetComponent<Collider>(), Is.Null);
        }

        Assert.That(Find<TMPro.TextMeshPro>().Where(t=>t.GetComponentInParent<Canvas>(true)==null)
            .Select(t=>t.text).Where(t=>!string.IsNullOrEmpty(t))
            .Any(s=>System.Text.RegularExpressions.Regex.IsMatch(s, @"\p{IsCyrillic}")), Is.False);
    }


    [Test]
    public void NightUsesLocalPracticalLightsRatherThanAnAmbientWash()
    {
        var before = SceneManager.GetActiveScene();
        try
        {
            SceneManager.SetActiveScene(scene);
            Assert.That(RenderSettings.skybox, Is.Null);
            // In an additive editor harness Unity can return the host scene's fallback directional.
            var sun=RenderSettings.sun;
            if(sun!=null) Assert.That(sun.gameObject.scene, Is.Not.EqualTo(scene));
            Assert.That(RenderSettings.ambientLight.maxColorComponent, Is.InRange(.045f,.17f));
            Assert.That(RenderSettings.reflectionIntensity, Is.LessThan(.25f));
            var camera = Find<Camera>().Single(c=>c.CompareTag("MainCamera"));
            Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            Assert.That(camera.backgroundColor.maxColorComponent, Is.LessThan(.05f));
        }
        finally
        {
            if(before.IsValid() && before.isLoaded) SceneManager.SetActiveScene(before);
        }

        var scenic=scene.GetRootGameObjects().Single(r=>r.name.StartsWith("02 / "));
        var lights=scenic.GetComponentsInChildren<Light>(true).Where(l=>l.enabled && l.gameObject.activeInHierarchy).ToArray();
        Assert.That(lights.Any(l=>l.type==LightType.Directional), Is.False);
        Assert.That(lights.Count(l=>l.type==LightType.Spot && l.range<5f), Is.GreaterThanOrEqualTo(12));
        Assert.That(lights.Count(l=>l.shadows!=LightShadows.None), Is.InRange(2,8));
        var neon=scenic.transform.Find("Neon surface bounce");
        Assert.That(neon, Is.Not.Null);
        var softSignSources=neon.GetComponentsInChildren<Light>();
        Assert.That(softSignSources.Length, Is.EqualTo(10));
        Assert.That(softSignSources.All(l=>l.type==LightType.Spot && l.shadows==LightShadows.None && l.range<6.2f), Is.True);
        Assert.That(neon.GetComponentsInChildren<Collider>(), Is.Empty);
        var ramp=scenic.transform.Cast<Transform>().SingleOrDefault(t=>t.name=="Night practicals / ramps");
        Assert.That(ramp, Is.Not.Null);
        Assert.That(ramp.GetComponentsInChildren<Light>().Length, Is.EqualTo(2));
        Assert.That(ramp.GetComponentsInChildren<Collider>(), Is.Empty);
        foreach (var l in ramp.GetComponentsInChildren<Light>())
        {
            Assert.That(l.transform.forward.y, Is.LessThan(-.25f));
            Assert.That(l.transform.parent.Find("Recessed Fresnel"), Is.Not.Null);
        }
    }

    [Test]
    public void BothRampsAreWalkableAndEachRouteHasAVisibleCue()
    {
        var markers=Find<Transform>();
        // The route cameras are stable landmarks; added authored detail cameras share the prefix.
        foreach (var route in new[]{ "CAM / 01 Развилка", "CAM / 02 Галерея",
            "CAM / 03 Сервис", "CAM / 04 Лифт", "CAM / 05 Рынок и панорама", "CAM / 06 Рынок снизу",
            "CAM / 07 Торговый проулок", "CAM / 08 Портал и мастерская", "CAM / 09 Уличная аптека" })
            Assert.That(markers.Count(t=>t.name==route),Is.EqualTo(1),route);
        foreach (var north in new[]{ "NORTH / FORECOURT EYE", "NORTH / CALL AND DOOR", "NORTH / MAINTENANCE BAY" })
            Assert.That(markers.Count(t=>t.name==north),Is.EqualTo(1),north);
        Assert.That(markers.Any(t=>t.name==AtriumAlleyBuilder.RootName),Is.True);
        Assert.That(markers.Any(t=>t.name=="ALLEY / VFX WORKBENCH"),Is.True);
        Assert.That(markers.Any(t=>t.name=="Atrium Air"),Is.True);
        var ramps=Find<BoxCollider>().Where(c=>c.name=="Спуск в сервис"||c.name=="Подъём из сервиса").ToArray();
        Assert.That(ramps.Length,Is.EqualTo(2));
        foreach(var ramp in ramps)
        {
            Assert.That(ramp.isTrigger,Is.False);
            Assert.That(ramp.transform.lossyScale.x,Is.GreaterThan(4f));
            Assert.That(Vector3.Angle(ramp.transform.up,Vector3.up),Is.InRange(12f,20f));
        }
    }
}

internal static class AtriumCampaignFixture
{
    public static bool akmFixture(this WeaponSpawnManager spawn) =>
        spawn.AKM != null && spawn.LaserPistol != null && spawn.LaserRifle != null &&
        spawn.Pistol != null && spawn.P40 != null && spawn.Shotgun != null && spawn.weaponSpawnPoint != null;
}
