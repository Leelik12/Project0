using UnityEngine;

// Cosmetic-only instance overrides. Does not clone materials, affect pickup sockets,
// recoil, transparency, FX or other copies of the weapon/enemy loadouts.
public static class WeaponFinish
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int LegacyColor = Shader.PropertyToID("_Color");

    public static Color Swatch(int finish) => finish switch {
        1 => new Color(.40f, .85f, .55f), 2 => new Color(.22f, .55f, .98f),
        3 => new Color(.85f, .98f, 1f), 4 => new Color(.98f, .50f, .20f),
        5 => new Color(.74f, .35f, .99f), 6 => new Color(1f, .81f, .28f), _ => Color.white };

    public static int Apply(GameObject instance, int finish)
    {
        if (instance == null || finish < 1 || finish >= MetaCatalog.Finishes.Length) return 0;
        var block = new MaterialPropertyBlock();
        int changed = 0;
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer) ||
                renderer.GetComponent<TMPro.TMP_Text>()) continue;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var mat = materials[i];
                if (!mat || mat.renderQueue > 2500) continue;
                int property = mat.HasProperty(BaseColor) ? BaseColor : LegacyColor;
                if (!mat.HasProperty(property)) continue;
                // Keep the source texture detail and differentiate dark trim from the rest.
                Color original = mat.GetColor(property);
                Color tint = Swatch(finish) * Mathf.Lerp(.40f, 1f, original.grayscale);
                tint.a = original.a;
                renderer.GetPropertyBlock(block, i);
                // Renderer-wide blocks are ignored by Unity once a per-slot block exists.
                if (block.isEmpty) renderer.GetPropertyBlock(block);
                block.SetColor(property, tint);
                renderer.SetPropertyBlock(block, i);
                changed++;
            }
        }
        return changed;
    }
}
