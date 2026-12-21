using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Commission only the existing luminaires on the far side of the conference opening.
// Does not add lights, move a luminous housing, save the scene or touch project exposure.
public static class F61CorridorReadabilityV4
{
    const string ScenePath = "Assets/_Project/Scenes/HighFloor.unity";
    static Vector3 P(float x, float y, float z) => new Vector3(x,y,z);

    public static void Apply(Scene scene)
    {
        if (!scene.isLoaded || scene.path != ScenePath)
            throw new InvalidOperationException("V4 light commissioning is only for the loaded F61.");
        var root = scene.GetRootGameObjects().Single(r => r.name == "Light").transform;
        void Set(int id, Vector3 socket, Vector3 target, Color tint, float power, float range, float outer, float inner)
        {
            var fitting = root.Cast<Transform>().Single(t => t.name == "WorkLamp (" + id + ")");
            var light = fitting.GetComponentsInChildren<Light>(true).Single();
            if (!light.enabled || !light.gameObject.activeInHierarchy || light.type != LightType.Spot ||
                Vector3.Distance(socket, light.transform.position) > .40f ||
                !AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(light))
                    .EndsWith("/WorkLamp.prefab", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("V4: lamp " + id + " no longer matches inventoried physical fixture.");
            var delta = target - light.transform.position;
            if (delta.magnitude > range || delta.y > -.28f || delta.y < -1.65f)
                throw new InvalidOperationException("V4: target not a raised surface under the practical: " + id);
            light.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            light.useColorTemperature = false; light.color = tint;
            light.intensity = power; light.range = range;
            light.spotAngle = outer; light.innerSpotAngle = inner;
            PrefabUtility.RecordPrefabInstancePropertyModifications(light.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
            EditorUtility.SetDirty(light.transform); EditorUtility.SetDirty(light);
            Debug.Log($"F61 V4 light {id} commissioned at {light.transform.position:F2} toward {target:F2}.");
        }
        // Wide crossed mixes, still socketed in the ceiling luminaires. The near cone
        // brushes the x=-122.056 north return but reaches the facing eye-level route.
        // The far cone keeps the z=21.18 wall warmer and luminance on the walking plane.
        // Aiming only at the two walls hid 84.8% of the matched walk ROI below luma 7.
        Set(4,P(-120.095f,710.70f,27.127f),P(-120.70f,709.34f,26.42f),
            new Color(.73f,.84f,1f),7.3f,5.45f,148f,85f);
        Set(5,P(-124.018f,710.70f,23.171f),P(-123.70f,709.68f,22.17f),
            new Color(.92f,.85f,.74f),5.2f,5.20f,126f,76f);
        // Keep the gallery/key on the Runner's opposite face but preserve cheek detail.
        // The post-Start front photo previously clipped 6.61% of the small projected face ROI.
        Set(1,P(-124.018f,710.70f,39.506f),P(-122.90f,709.68f,38.94f),
            new Color(.98f,.90f,.80f),4.8f,4.90f,116f,52f);
    }
}