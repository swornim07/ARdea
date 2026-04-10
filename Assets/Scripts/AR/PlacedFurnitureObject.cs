using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stores runtime metadata for placed furniture and handles simple selection highlighting.
/// </summary>
public class PlacedFurnitureObject : MonoBehaviour
{
    private readonly List<Color> baseColors = new();
    private Renderer[] renderers;

    public FurnitureData Furniture { get; private set; }

    public void Initialize(FurnitureData furnitureData)
    {
        Furniture = furnitureData;
        renderers = GetComponentsInChildren<Renderer>(true);
        baseColors.Clear();

        foreach (Renderer renderer in renderers)
        {
            if (renderer.material.HasProperty("_BaseColor"))
            {
                baseColors.Add(renderer.material.GetColor("_BaseColor"));
            }
            else if (renderer.material.HasProperty("_Color"))
            {
                baseColors.Add(renderer.material.color);
            }
            else
            {
                baseColors.Add(Color.white);
            }
        }

        SetSelected(false);
    }

    public void SetSelected(bool isSelected)
    {
        if (renderers == null)
        {
            return;
        }

        for (int index = 0; index < renderers.Length; index++)
        {
            Material material = renderers[index].material;
            Color baseColor = baseColors.Count > index ? baseColors[index] : Color.white;
            Color targetColor = isSelected
                ? Color.Lerp(baseColor, Constants.AccentColor, 0.35f)
                : baseColor;

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", targetColor);
            }
            else if (material.HasProperty("_Color"))
            {
                material.color = targetColor;
            }
        }
    }
}
