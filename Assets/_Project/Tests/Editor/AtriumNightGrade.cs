using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Local night grade: UV-authored signs still read at XR settings without bloom.</summary>
internal static class AtriumNightGrade
{
    internal static void Apply(Transform root)
    {
        const string path = "Assets/_Project/Scenes/Atrium/AT_night_grade.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }

        if (!profile.TryGet(out Bloom bloom))
        {
            bloom = profile.Add<Bloom>();
            AssetDatabase.AddObjectToAsset(bloom, profile);
        }
        bloom.threshold.Override(1.10f);
        bloom.intensity.Override(.55f);
        bloom.scatter.Override(.56f);
        bloom.highQualityFiltering.Override(false);
        bloom.maxIterations.Override(4);

        if (!profile.TryGet(out ColorAdjustments grade))
        {
            grade = profile.Add<ColorAdjustments>();
            AssetDatabase.AddObjectToAsset(grade, profile);
        }
        grade.contrast.Override(4f);
        grade.saturation.Override(7f);
        grade.postExposure.Override(.13f);
        if (!profile.TryGet(out Tonemapping tonemap))
        {
            tonemap = profile.Add<Tonemapping>();
            AssetDatabase.AddObjectToAsset(tonemap, profile);
        }
        tonemap.mode.Override(TonemappingMode.Neutral);

        var go = new GameObject("AT / night grade", typeof(Volume));
        go.transform.SetParent(root, false);
        var volume = go.GetComponent<Volume>();
        volume.sharedProfile = profile;
        volume.isGlobal = true;
        volume.priority = 12f;
        EditorUtility.SetDirty(bloom);
        EditorUtility.SetDirty(grade);
        EditorUtility.SetDirty(tonemap);
        EditorUtility.SetDirty(profile);
    }
}
