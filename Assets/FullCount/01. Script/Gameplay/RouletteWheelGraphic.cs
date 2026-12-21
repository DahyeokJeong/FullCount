using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

[RequireComponent(typeof(CanvasRenderer))]
public sealed class RouletteWheelGraphic : Graphic
{
	private static readonly Color32 Ink = new Color32(8, 22, 38, byte.MaxValue);

	private static readonly Color32 Cream = new Color32(byte.MaxValue, 233, 184, byte.MaxValue);

	private static readonly Color32 Gold = new Color32(247, 155, 36, byte.MaxValue);

	private static readonly Color32 Red = new Color32(218, 55, 55, byte.MaxValue);

	private static readonly Color32 SkyBlue = new Color32(91, 181, 243, byte.MaxValue);

	private static readonly Color32 Steel = new Color32(130, 146, 161, byte.MaxValue);

	private static readonly Color32 SteelHighlight = new Color32(212, 224, 232, byte.MaxValue);

	private bool sacrificeFly;

	private byte mask=0x55;
	private byte highlighted;
	private float brightness;
	internal void Highlight(byte sectors, float intensity)
	{
		highlighted = sectors;
		brightness = intensity;
		SetVerticesDirty();
	}
    internal void SetSectors(bool enabled,byte sectors)
	{
		mask=sectors;
        sacrificeFly = enabled;
		SetVerticesDirty();
	}

	protected override void OnPopulateMesh(VertexHelper vertices)
	{
		vertices.Clear();
		Rect rect = base.rectTransform.rect;
		Vector2 center = rect.center;
		float num = Mathf.Min(rect.width, rect.height) * 0.5f;
		AddFan(vertices, center, num, 0f, 360f, 128, Ink);
		AddFan(vertices, center, num * 0.975f, 0f, 360f, 128, Cream);
		AddFan(vertices, center, num * 0.91f, 0f, 360f, 128, Gold);
		AddFan(vertices, center, num * 0.89f, 0f, 360f, 128, Ink);
		for (int i = 0; i < 8; i++)
		{
			float num2 = (float)i * 45f;
			bool success=(mask & (1<<i))!=0;
            Color tint = (sacrificeFly ? !success : success) ? Red : SkyBlue;
			if ((highlighted & (1 << i)) != 0)
				tint = Color.Lerp(tint, Color.white, brightness * .8f);
			AddFan(vertices, center, num * 0.875f, num2 + 0.8f, 43.4f, 16, tint);
		}
		for (int j = 0; j < 16; j++)
		{
			float degrees = ((float)j + 0.5f) * 22.5f;
			Vector2 vector = center + Direction(degrees) * (num * 0.94f);
			AddFan(vertices, vector, num * 0.039f, 0f, 360f, 20, Ink);
			AddFan(vertices, vector, num * 0.03f, 0f, 360f, 20, Steel);
			AddFan(vertices, vector + new Vector2(-0.009f, 0.009f) * num, num * 0.011f, 0f, 360f, 12, SteelHighlight);
		}
		AddFan(vertices, center, num * 0.33f, 0f, 360f, 64, Ink);
		AddFan(vertices, center, num * 0.31f, 0f, 360f, 64, Cream);
	}

	private static Vector2 Direction(float degrees)
	{
		float f = degrees * (MathF.PI / 180f);
		return new Vector2(Mathf.Cos(f), Mathf.Sin(f));
	}

	private static void AddFan(VertexHelper vertices, Vector2 center, float radius, float start, float sweep, int segments, Color tint)
	{
		int currentVertCount = vertices.currentVertCount;
		vertices.AddVert(center, tint, Vector2.zero);
		for (int i = 0; i <= segments; i++)
		{
			vertices.AddVert(center + Direction(start + sweep * (float)i / (float)segments) * radius, tint, Vector2.zero);
			if (i > 0)
			{
				vertices.AddTriangle(currentVertCount, currentVertCount + i, currentVertCount + i + 1);
			}
		}
	}
}

}
