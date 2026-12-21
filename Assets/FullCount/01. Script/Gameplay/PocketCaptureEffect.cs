using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering;

namespace FullCount {

internal sealed class PocketCaptureEffect : IDisposable
{
	private static readonly Color Cream = new Color32(byte.MaxValue, 235, 187, byte.MaxValue);

	private readonly Material material;

	private readonly Transform root;

	private readonly UnityEngine.Pool.ObjectPool<LineRenderer> pool;

	private readonly Dictionary<PocketTrigger, Vector3[]> rims = new Dictionary<PocketTrigger, Vector3[]>();

	private readonly Dictionary<LineRenderer, Sequence> active = new Dictionary<LineRenderer, Sequence>();

	public PocketCaptureEffect(Transform root, IEnumerable<PocketTrigger> pockets)
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (shader == null)
		{
			return;
		}
		this.root = root;
		material = new Material(shader);
		pool = new UnityEngine.Pool.ObjectPool<LineRenderer>(CreateLine, delegate(LineRenderer line)
		{
			line.gameObject.SetActive(value: true);
		}, delegate(LineRenderer line)
		{
			if (line != null)
			{
				line.gameObject.SetActive(value: false);
			}
		}, delegate(LineRenderer line)
		{
			if (line != null)
			{
				UnityEngine.Object.Destroy(line.gameObject);
			}
		}, collectionCheck: true, 1, 4);
		foreach (PocketTrigger pocket in pockets)
		{
			if (pocket != null && pocket.Volume != null && pocket.Volume.enabled && pocket.gameObject.activeInHierarchy)
			{
				rims[pocket] = GetRim(pocket.Volume);
			}
		}
		LineRenderer element = pool.Get();
		pool.Release(element);
	}

	public void Play(PocketTrigger pocket)
	{
		if (pool != null && !(pocket == null) && !(pocket.Volume == null))
		{
			if (!rims.TryGetValue(pocket, out var value))
			{
				value = (rims[pocket] = GetRim(pocket.Volume));
			}
			LineRenderer outline = pool.Get();
			outline.positionCount = value.Length;
			outline.SetPositions(value);
			SetOpacity(outline, 0f);
			active.Add(outline, DOTween.Sequence().Append(DOTween.To(delegate(float alpha)
			{
				SetOpacity(outline, alpha);
			}, 0f, 0.75f, 0.1f)).Append(DOTween.To(delegate(float alpha)
			{
				SetOpacity(outline, alpha);
			}, 0.75f, 0f, 0.25f))
				.OnComplete(delegate
				{
					active.Remove(outline);
					pool.Release(outline);
				}));
		}
	}

	private LineRenderer CreateLine()
	{
		GameObject gameObject = new GameObject("Pocket_Capture_Effect");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
		lineRenderer.sharedMaterial = material;
		lineRenderer.useWorldSpace = true;
		lineRenderer.loop = true;
		lineRenderer.widthMultiplier = 0.045f;
		lineRenderer.numCornerVertices = 2;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		return lineRenderer;
	}

	private static void SetOpacity(LineRenderer line, float alpha)
	{
		Color cream = Cream;
		cream.a = alpha;
		Color startColor = (line.endColor = cream);
		line.startColor = startColor;
	}

	private static Vector3[] GetRim(Collider volume)
	{
		Bounds bounds = volume.bounds;
		List<Vector2> list = new List<Vector2>();
		if (volume is MeshCollider meshCollider && meshCollider.sharedMesh != null && meshCollider.sharedMesh.isReadable)
		{
			Vector3[] vertices = meshCollider.sharedMesh.vertices;
			foreach (Vector3 position in vertices)
			{
				Vector3 vector = meshCollider.transform.TransformPoint(position);
				if (vector.y >= bounds.max.y - 0.03f)
				{
					list.Add(new Vector2(vector.x, vector.z));
				}
			}
		}
		List<Vector2> list2 = ConvexHull(list);
		if (list2.Count < 3)
		{
			list2.Clear();
			list2.Add(new Vector2(bounds.min.x, bounds.min.z));
			list2.Add(new Vector2(bounds.max.x, bounds.min.z));
			list2.Add(new Vector2(bounds.max.x, bounds.max.z));
			list2.Add(new Vector2(bounds.min.x, bounds.max.z));
		}
		return list2.ConvertAll((Vector2 point) => new Vector3(point.x, 0.045f, point.y)).ToArray();
	}

	private static List<Vector2> ConvexHull(List<Vector2> points)
	{
		points.Sort((Vector2 a, Vector2 b) => (a.x != b.x) ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
		List<Vector2> list = new List<Vector2>();
		foreach (Vector2 point in points)
		{
			AddHullPoint(list, point, 0);
		}
		int count = list.Count;
		for (int num = points.Count - 2; num >= 0; num--)
		{
			AddHullPoint(list, points[num], count - 1);
		}
		if (list.Count > 1)
		{
			list.RemoveAt(list.Count - 1);
		}
		return list;
	}

	private static void AddHullPoint(List<Vector2> hull, Vector2 point, int boundary)
	{
		if (hull.Count > 0 && hull[hull.Count - 1] == point)
		{
			return;
		}
		while (hull.Count >= boundary + 2)
		{
			Vector2 vector = hull[hull.Count - 2];
			Vector2 vector2 = hull[hull.Count - 1];
			if ((vector2.x - vector.x) * (point.y - vector.y) - (vector2.y - vector.y) * (point.x - vector.x) > 0f)
			{
				break;
			}
			hull.RemoveAt(hull.Count - 1);
		}
		hull.Add(point);
	}

	public void Reset()
	{
		foreach (KeyValuePair<LineRenderer, Sequence> item in active)
		{
			item.Value.Kill();
			pool.Release(item.Key);
		}
		active.Clear();
	}

	public void Dispose()
	{
		Reset();
		pool?.Dispose();
		if (material != null)
		{
			UnityEngine.Object.Destroy(material);
		}
	}
}

}

