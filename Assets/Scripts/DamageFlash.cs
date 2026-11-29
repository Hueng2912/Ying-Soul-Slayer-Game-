using System.Collections.Generic;
using UnityEngine;

public class DamageFlash : MonoBehaviour
{
    private class ColorSlot
    {
        public Renderer renderer;
        public int materialIndex;
        public int colorProperty;
        public Color originalColor;
    }

    private readonly List<ColorSlot> colorSlots = new List<ColorSlot>();
    private float flashTimer;
    private float flashDuration;
    private Color flashColor;

    void Awake()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        foreach (Renderer currentRenderer in renderers)
        {
            Material[] materials = currentRenderer.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null)
                    continue;

                int property = material.HasProperty("_BaseColor")
                    ? Shader.PropertyToID("_BaseColor")
                    : material.HasProperty("_Color")
                        ? Shader.PropertyToID("_Color")
                        : -1;

                if (property == -1)
                    continue;

                colorSlots.Add(new ColorSlot
                {
                    renderer = currentRenderer,
                    materialIndex = i,
                    colorProperty = property,
                    originalColor = material.GetColor(property)
                });
            }
        }
    }

    public void Flash(Color color, float duration)
    {
        if (colorSlots.Count == 0 || duration <= 0f)
            return;

        flashColor = color;
        flashDuration = duration;
        flashTimer = duration;
        ApplyFlash(1f);
    }

    void Update()
    {
        if (flashTimer <= 0f)
            return;

        flashTimer -= Time.deltaTime;
        float intensity = Mathf.Clamp01(flashTimer / flashDuration);
        ApplyFlash(intensity);
    }

    void ApplyFlash(float intensity)
    {
        foreach (ColorSlot slot in colorSlots)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            slot.renderer.GetPropertyBlock(block, slot.materialIndex);

            Color targetColor = flashColor;
            targetColor.a = slot.originalColor.a;
            block.SetColor(
                slot.colorProperty,
                Color.Lerp(slot.originalColor, targetColor, intensity)
            );

            slot.renderer.SetPropertyBlock(block, slot.materialIndex);
        }
    }
}
