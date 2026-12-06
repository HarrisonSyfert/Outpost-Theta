using System.Collections.Generic;
using UnityEngine;

// Runtime-created primitives need a URP shader instead of Unity's default material.
public static class EffectColors
{
    private static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

    public static void Apply(GameObject effect, Color color)
    {
        if (effect == null) return;
        Renderer renderer = effect.GetComponent<Renderer>();
        if (renderer == null) return;
        if (!materials.TryGetValue(color, out Material material) || material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) { Debug.LogWarning("No compatible shader found for a visual effect."); return; }
            material = new Material(shader) { name = "Effect " + ColorUtility.ToHtmlStringRGB(color) };
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .15f);
            materials[color] = material;
        }
        renderer.sharedMaterial = material;
    }
}
