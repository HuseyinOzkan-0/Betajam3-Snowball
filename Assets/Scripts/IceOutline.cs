using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// A smooth, round outline for UI text. Unity's Outline only copies the letters in 4 diagonal
// directions, which gives blocky, stair-stepped edges on thick outlines. This copies them
// around a full circle (and a smaller inner ring), so the edge stays round and clean.
[AddComponentMenu("UI/Effects/Ice Outline")]
public class IceOutline : BaseMeshEffect
{
    public Color color = new Color(0.68f, 0.89f, 1f, 1f);
    [Min(0f)]
    public float thickness = 2f;

    private static readonly List<UIVertex> vertices = new List<UIVertex>();

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || thickness <= 0f)
        {
            return;
        }

        vertices.Clear();
        vh.GetUIVertexStream(vertices);
        int original = vertices.Count;
        if (original == 0)
        {
            return;
        }

        // More directions for thicker outlines, so the circle stays smooth.
        int outerSteps = thickness > 2.5f ? 16 : 12;
        List<Vector2> offsets = new List<Vector2>();
        for (int i = 0; i < outerSteps; i++)
        {
            float angle = i * Mathf.PI * 2f / outerSteps;
            offsets.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * thickness);
        }

        if (thickness > 1.5f)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 2f / 8;
                offsets.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * thickness * 0.55f);
            }
        }

        // A mesh holds at most 65000 vertices: long texts use fewer directions.
        while (offsets.Count > 8 && original * (offsets.Count + 1) > 60000)
        {
            offsets.RemoveAt(offsets.Count - 1);
        }

        // Outline copies first (drawn underneath), then the original letters on top.
        List<UIVertex> result = new List<UIVertex>(original * (offsets.Count + 1));
        Color32 outlineColor = color;
        foreach (Vector2 offset in offsets)
        {
            for (int i = 0; i < original; i++)
            {
                UIVertex v = vertices[i];
                v.position.x += offset.x;
                v.position.y += offset.y;
                Color32 c = outlineColor;
                c.a = (byte)(outlineColor.a * v.color.a / 255);
                v.color = c;
                result.Add(v);
            }
        }

        result.AddRange(vertices);
        vh.Clear();
        vh.AddUIVertexTriangleStream(result);
    }
}
