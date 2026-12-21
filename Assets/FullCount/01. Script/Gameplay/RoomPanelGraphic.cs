using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class RoomPanelGraphic : MaskableGraphic
{
	[SerializeField]
	private float corner = 12f;

	[SerializeField]
	private float border = 3f;

	[SerializeField]
	private Color borderColor = new Color32(12, 25, 48, byte.MaxValue);

	[SerializeField]
	private bool baseballBacking;

	protected override void OnPopulateMesh(VertexHelper mesh)
	{
		mesh.Clear();
		Rect rect = GetPixelAdjustedRect();
		if (baseballBacking)
		{
			DrawBaseballBacking(mesh, rect);
			return;
		}
		float num = Mathf.Min(corner, Mathf.Min(rect.width, rect.height) / 2f);
		if (border > 0f)
		{
			Polygon(mesh, rect, num, borderColor);
			rect = Rect.MinMaxRect(rect.xMin + border, rect.yMin + border, rect.xMax - border, rect.yMax - border);
		}
		Polygon(mesh, rect, Mathf.Max(0f, num - border * 0.59f), color);
	}

	private static void Polygon(VertexHelper mesh, Rect rect, float cut, Color tint)
	{
		int currentVertCount = mesh.currentVertCount;
		mesh.AddVert(new Vector2(rect.xMin + cut, rect.yMin), tint, Vector2.zero);
		mesh.AddVert(new Vector2(rect.xMax - cut, rect.yMin), tint, Vector2.zero);
		mesh.AddVert(new Vector2(rect.xMax, rect.yMin + cut), tint, Vector2.zero);
		mesh.AddVert(new Vector2(rect.xMax, rect.yMax - cut), tint, Vector2.zero);
		mesh.AddVert(new Vector2(rect.xMax - cut, rect.yMax), tint, Vector2.zero);
		mesh.AddVert(new Vector2(rect.xMin + cut, rect.yMax), tint, Vector2.zero);
		mesh.AddVert(new Vector2(rect.xMin, rect.yMax - cut), tint, Vector2.zero);
		mesh.AddVert(new Vector2(rect.xMin, rect.yMin + cut), tint, Vector2.zero);
		for (int i = 1; i < 7; i++)
		{
			mesh.AddTriangle(currentVertCount, currentVertCount + i, currentVertCount + i + 1);
		}
	}

	private void DrawBaseballBacking(VertexHelper mesh, Rect rect)
	{
		float num = Mathf.Min(rect.width, rect.height) * 0.43f;
		mesh.AddVert(rect.center, color, Vector2.zero);
		for (int i = 0; i <= 40; i++)
		{
			float f = (float)i * MathF.PI * 2f / 40f;
			Vector2 vector = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
			mesh.AddVert(rect.center + vector * num, color, Vector2.zero);
			if (i > 0)
			{
				mesh.AddTriangle(0, i, i + 1);
			}
		}
	}
}

}
