using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

public class TowerEpisodeTests
{
    private GameObject holder, a, b;
    private TowerEpisode episode;

    [SetUp]
    public void Spawn()
    {
        holder = new GameObject("Tower objective");
        a = new GameObject("First panel");
        b = new GameObject("Next panel");
        episode = holder.AddComponent<TowerEpisode>();
    }

    [TearDown]
    public void Cleanup()
    {
        Object.DestroyImmediate(b);
        Object.DestroyImmediate(a);
        Object.DestroyImmediate(holder);
    }

    [Test]
    public void UntetheredEpisodeCannotLockOrComplete()
    {
        episode.Configure(" ", a.transform);
        Assert.IsFalse(episode.IsConfigured);
        Assert.IsFalse(episode.Complete());
    }

    [Test]
    public void ObjectiveFollowsValidatedCheckpointAndCompletesOnce()
    {
        episode.Configure("Выберите канал", a.transform);
        Assert.IsTrue(episode.IsConfigured);
        episode.Configure("Подтвердите выход", b.transform);
        Assert.AreSame(b.transform, episode.Checkpoint);
        Assert.AreEqual("Подтвердите выход", episode.Objective);
        Assert.IsTrue(episode.Complete());
        Assert.IsTrue(episode.IsComplete);
        Assert.IsFalse(episode.Complete());
        episode.Configure("Поздняя команда", a.transform);
        Assert.AreSame(b.transform, episode.Checkpoint);
    }

    [Test]
    public void DisabledOrLostAnchorDoesNotBlockExit()
    {
        episode.Configure("Панель", a.transform);
        a.SetActive(false);
        Assert.IsFalse(episode.IsConfigured);
        a.SetActive(true);
        Assert.IsTrue(episode.IsConfigured);
        holder.SetActive(false);
        Assert.IsFalse(episode.IsConfigured);
    }

    [Test]
    public void ForeignSceneAnchorDoesNotReplaceValidObjective()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            SceneManager.MoveGameObjectToScene(b, scene);
            episode.Configure("Свой пульт", a.transform);
            episode.Configure("В соседней сцене", b.transform);
            Assert.AreSame(a.transform, episode.Checkpoint);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
