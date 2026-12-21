using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// Replaces three of the fourth floor's authored encounters before the campaign binds its goals.
public sealed class SecurityEncounter : MonoBehaviour
{
    public const string Floor = "HappyRoomAndSmallBossfight";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Listen()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
    }

    private static void OnScene(Scene scene, LoadSceneMode mode) { if (mode == LoadSceneMode.Single) Install(scene); }

    public static void Install(Scene scene)
    {
        if (scene.name != Floor || !scene.isLoaded) return;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            var level = root.GetComponentInChildren<LevelManager>(true);
            if (level == null || level.GetComponent<SecurityEncounter>() != null ||
                level.enemies == null || level.enemies.Length < 10) continue;
            level.gameObject.AddComponent<SecurityEncounter>();
            bool chamber = SecurityChamber.Build(scene);
            Replace(level, 1, false, false);
            Replace(level, 2, true, chamber);
            Replace(level, 7, false, false);
            return;
        }
    }

    private static void Replace(LevelManager level, int index, bool captain, bool chamber)
    {
        var old = level.enemies[index];
        if (old == null) return;
        var agent = old.GetComponentInChildren<NavMeshAgent>(true);
        var origin = new GameObject(captain ? "Кибер-страж К-04" : "Призрак");
        origin.SetActive(false);
        SceneManager.MoveGameObjectToScene(origin, old.scene);
        // Keep both ghosts on their original anchors. Relocate K-04 only onto a proven
        // connected floor in the glass chamber; the original goal stays valid on older layouts.
        int agentType=agent!=null ? agent.agentTypeID : 0;
        int area=agent!=null ? agent.areaMask : NavMesh.AllAreas;
        Vector3 position=old.transform.position;
        Quaternion orientation=old.transform.rotation;
        if(captain && chamber && SecurityChamber.TryGuardPosition(new NavMeshQueryFilter{agentTypeID=agentType,areaMask=area},out var pad))
        {
            position=pad;
            Vector3 face=SecurityChamber.Entry-pad;
            face.y=0f;
            orientation=Quaternion.LookRotation(face);
        }
        origin.transform.SetPositionAndRotation(position,orientation);
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0) origin.layer = enemyLayer;
        origin.tag = "Enemy";
        var unit = origin.AddComponent<SecurityUnit>();
        unit.Build(captain,agentType,area);
        if(captain)
            foreach(var root in level.gameObject.scene.GetRootGameObjects())
                if(root.TryGetComponent<K04ServiceEpisode>(out var episode)) {unit.BindEpisode(episode);break;}
        level.enemies[index] = origin;
        old.SetActive(false);
        Destroy(old);
        origin.SetActive(true);
    }
}
