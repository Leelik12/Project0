using UnityEngine;
using UnityEngine.Rendering;

internal static class CyberToolVisuals
{
    public static readonly Color Amber = new(1f, .56f, .18f);
    public static readonly Color Aqua = new(.10f, .92f, .92f);
    public static Material CreateMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        if (shader == null) return null;
        return new Material(shader) { color = color, name = "TechnoDeath utility " + ColorUtility.ToHtmlStringRGB(color) };
    }

    // Thin wire rings leave the real grab volume and hand silhouette visible.
    public static LineRenderer Ring(Transform root, Material material, float radius, float width, int sides = 18)
    {
        var o = new GameObject("Portal rim", typeof(LineRenderer));
        o.transform.SetParent(root, false);
        var r = o.GetComponent<LineRenderer>();
        r.sharedMaterial = material;
        r.useWorldSpace = false; r.loop = true; r.positionCount = sides;
        r.widthMultiplier = width;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        for (int i = 0; i < sides; ++i)
        {
            float a = i * (2f * Mathf.PI / sides);
            r.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius);
        }
        return r;
    }
}
