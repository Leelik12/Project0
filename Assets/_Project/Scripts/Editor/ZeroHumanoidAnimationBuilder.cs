using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ZeroHumanoidAnimationBuilder
{
    private const string AssetFolder = "Assets/_Project/Animation/Humanoid/";
    private const string GraphFolder = "Assets/_Project/Resources/EnemyAnimation/";
    private static readonly string[] Roles = { "Melee1", "Melee2", "Pistol", "Rifle" };

    [MenuItem("Tools/Project Zero/Rebind Humanoid Enemy Animations")]
    public static void Rebind()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var clips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
        var unresolved = new List<string>();
        foreach (var role in Roles)
        {
            var graph = LoadGraph("Zero" + role);
            foreach (AnimationClip source in graph.animationClips)
            {
                if (clips.ContainsKey(source.name) || unresolved.Contains(source.name)) continue;
                string path = AssetFolder + source.name + ".fbx";
                var all = AssetDatabase.LoadAllAssetsAtPath(path);
                foreach (var asset in all)
                {
                    bool found = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id);
                    string importedType = asset is AnimationClip take
                        ? $"take length {take.length:F3}s, human={take.humanMotion}"
                        : asset is Avatar avatar
                          ? $"avatar valid={avatar.isValid}, human={avatar.isHuman}"
                          : asset.GetType().Name;
                    Debug.Log($"ENEMY-ANIM SOURCE {path} | {asset.name} | {importedType} | id={(found ? guid + ":" + id : "none")}");
                }

                var clip = all.OfType<AnimationClip>().SingleOrDefault(c => c.name == source.name && c.humanMotion);
                if (clip == null)
                {
                    unresolved.Add(source.name);
                    continue;
                }

                clips.Add(source.name, clip);
            }
        }

        if (unresolved.Count != 0)
            throw new InvalidOperationException("Missing named Humanoid clip subassets: " + string.Join(", ", unresolved) +
                ". The Generic enemy graphs remain unchanged.");

        foreach (var role in Roles)
        {
            var original = LoadGraph("Zero" + role);
            var graph = LoadOrCopy("ZeroHuman" + role, original);
            var originalMachine = original.layers[0].stateMachine;
            var machine = graph.layers[0].stateMachine;
            var sourceBlend = (BlendTree)originalMachine.defaultState.motion;
            var targetBlend = (BlendTree)machine.defaultState.motion;
            var sourceChildren = sourceBlend.children;
            var targetChildren = targetBlend.children;
            if (sourceChildren.Length != targetChildren.Length)
                throw new InvalidOperationException("Incompatible locomotion graph layout for " + graph.name);

            for (int i = 0; i < sourceChildren.Length; i++)
                targetChildren[i].motion = ClipFor((AnimationClip)sourceChildren[i].motion, clips);
            targetBlend.children = targetChildren;
            EditorUtility.SetDirty(targetBlend);

            foreach (string stateName in new[] { "Attack", "Death" })
            {
                var oldState = Find(originalMachine, stateName);
                var newState = Find(machine, stateName);
                newState.motion = ClipFor((AnimationClip)oldState.motion, clips);
                EditorUtility.SetDirty(newState);
            }

            EditorUtility.SetDirty(graph);
        }

        AssetDatabase.SaveAssets();
        foreach (var role in Roles)
        {
            var graph = LoadGraph("ZeroHuman" + role);
            if (graph.animationClips.Length != 5 || graph.animationClips.Any(c => c == null || !c.humanMotion))
                throw new InvalidOperationException("Unable to resolve all five imported clips for " + graph.name);
            Debug.Log($"ENEMY-ANIM BOUND {graph.name} | {string.Join(", ", graph.animationClips.Select(c => c.name))}");
        }
    }

    private static AnimationClip ClipFor(AnimationClip original, Dictionary<string, AnimationClip> clips)
    {
        if (original != null && clips.TryGetValue(original.name, out var clip)) return clip;
        throw new InvalidOperationException("No Humanoid counterpart for source clip " + (original ? original.name : "<null>"));
    }

    private static AnimatorController LoadGraph(string name)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(GraphFolder + name + ".controller");
        return controller != null ? controller : throw new InvalidOperationException("Missing graph " + name);
    }

    private static AnimatorController LoadOrCopy(string name, AnimatorController original)
    {
        string path = GraphFolder + name + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller != null) return controller;
        if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), path))
            throw new InvalidOperationException("Unable to create graph " + name);
        controller = LoadGraph(name);
        controller.name = name;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static AnimatorState Find(AnimatorStateMachine graph, string name) =>
        graph.states.Single(s => s.state.name == name).state;
}
