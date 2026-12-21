using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class PauseMenuIcon : MaskableGraphic
{
	private enum Symbol
	{
		Play,
		Settings,
		Swap,
		Flag,
		Door
	}

	[SerializeField]
	private Symbol symbol;

	protected override void OnPopulateMesh(VertexHelper mesh)
	{
		mesh.Clear();
		switch (symbol)
		{
		case Symbol.Play:
			Triangle(mesh, new Vector2(-0.72f, -0.82f), new Vector2(0.8f, 0f), new Vector2(-0.72f, 0.82f));
			break;
		case Symbol.Settings:
		{
			for (int i = 0; i < 32; i++)
			{
				Quad(mesh, Point(i, 32, 0.34f), Point(i, 32, Radius(i)), Point(i + 1, 32, Radius(i + 1)), Point(i + 1, 32, 0.34f));
			}
			break;
		}
		case Symbol.Swap:
			Arrow(mesh, 0);
			Arrow(mesh, 16);
			break;
		case Symbol.Flag:
			Quad(mesh, new Vector2(-0.72f, -0.91f), new Vector2(-0.56f, -0.91f), new Vector2(-0.56f, 0.83f), new Vector2(-0.72f, 0.83f));
			Quad(mesh, new Vector2(-0.57f, 0.05f), new Vector2(0.77f, 0.12f), new Vector2(0.48f, 0.43f), new Vector2(-0.57f, 0.78f));
			Triangle(mesh, new Vector2(-0.57f, 0.78f), new Vector2(0.48f, 0.43f), new Vector2(0.77f, 0.77f));
			break;
		case Symbol.Door:
			Stroke(mesh, new Vector2(-0.72f, -0.8f), new Vector2(-0.72f, 0.8f));
			Stroke(mesh, new Vector2(-0.72f, 0.8f), new Vector2(0.55f, 0.8f));
			Stroke(mesh, new Vector2(0.55f, 0.8f), new Vector2(0.55f, -0.8f));
			Stroke(mesh, new Vector2(-0.72f, 0.8f), new Vector2(0.18f, 0.98f));
			Stroke(mesh, new Vector2(0.18f, 0.98f), new Vector2(0.18f, -0.98f));
			Stroke(mesh, new Vector2(0.18f, -0.98f), new Vector2(-0.72f, -0.8f));
			Stroke(mesh, new Vector2(-0.12f, 0f), new Vector2(0.02f, 0f));
			break;
		}
	}

	private static float Radius(int i)
	{
		int num = i % 4;
		if (num != 1 && num != 2)
		{
			return 0.69f;
		}
		return 0.91f;
	}

	private void Stroke(VertexHelper mesh, Vector2 a, Vector2 b)
	{
		Vector2 vector = Vector2.Perpendicular((b - a).normalized) * 0.055f;
		Quad(mesh, a - vector, b - vector, b + vector, a + vector);
	}

	private void Arrow(VertexHelper mesh, int start)
	{
		for (int i = start; i < start + 11; i++)
		{
			Quad(mesh, Point(i, 32, 0.52f), Point(i, 32, 0.77f), Point(i + 1, 32, 0.77f), Point(i + 1, 32, 0.52f));
		}
		Vector2 c = Point(start + 13, 32, 0.67f);
		Triangle(mesh, Point(start + 10, 32, 0.31f), Point(start + 10, 32, 1f), c);
	}

	private static Vector2 Point(int i, int count, float radius)
	{
		float f = (float)i * MathF.PI * 2f / (float)count;
		return new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * radius;
	}

	private void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
	{
		Triangle(mesh, a, b, c);
		Triangle(mesh, a, c, d);
	}

	private void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c)
	{
		Rect pixelAdjustedRect = GetPixelAdjustedRect();
		float num = Mathf.Min(pixelAdjustedRect.width, pixelAdjustedRect.height) * 0.5f;
		int currentVertCount = mesh.currentVertCount;
		mesh.AddVert(pixelAdjustedRect.center + a * num, color, Vector2.zero);
		mesh.AddVert(pixelAdjustedRect.center + b * num, color, Vector2.zero);
		mesh.AddVert(pixelAdjustedRect.center + c * num, color, Vector2.zero);
		mesh.AddTriangle(currentVertCount, currentVertCount + 1, currentVertCount + 2);
	}
}

}
