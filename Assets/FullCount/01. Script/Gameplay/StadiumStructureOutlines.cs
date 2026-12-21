using System;
using System.Collections.Generic;
using UnityEngine;

namespace FullCount {

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class StadiumStructureOutlines : MonoBehaviour
{
	[Serializable]
	private struct Edge
	{
		public Vector3 start;

		public Vector3 end;

		public float radius;
	}

	[Serializable]
	private sealed class EdgeData
	{
		public Edge[] segments;
	}

	[SerializeField]
	private TextAsset edges;

	private Mesh mesh;

	private void OnEnable()
	{
		Edge[] array = ((edges == null) ? null : JsonUtility.FromJson<EdgeData>(edges.text)?.segments);
		if (array == null || array.Length == 0)
		{
			return;
		}
		List<Vector3> list = new List<Vector3>(array.Length * 8);
		List<int> list2 = new List<int>(array.Length * 24);
		Edge[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			Edge edge = array2[i];
			Vector3 normalized = (edge.end - edge.start).normalized;
			Vector3 vector = Vector3.Cross((Mathf.Abs(normalized.y) < 0.9f) ? Vector3.up : Vector3.right, normalized).normalized * edge.radius;
			Vector3 v = Vector3.Cross(normalized, vector).normalized * edge.radius;
			Vector3 vector2 = normalized * (edge.radius * 0.7f);
			int count = list.Count;
			AddRing(list, edge.start - vector2, vector, v);
			AddRing(list, edge.end + vector2, vector, v);
			for (int j = 0; j < 4; j++)
			{
				int num = count + j;
				int num2 = count + (j + 1) % 4;
				list2.Add(num);
				list2.Add(num2);
				list2.Add(num + 4);
				list2.Add(num2);
				list2.Add(num2 + 4);
				list2.Add(num + 4);
			}
		}
		mesh = new Mesh
		{
			name = "Stadium structure outlines",
			hideFlags = HideFlags.HideAndDontSave
		};
		mesh.SetVertices(list);
		mesh.SetTriangles(list2, 0);
		mesh.RecalculateNormals();
		GetComponent<MeshFilter>().sharedMesh = mesh;
	}

	private static void AddRing(List<Vector3> vertices, Vector3 center, Vector3 u, Vector3 v)
	{
		vertices.Add(center + u);
		vertices.Add(center + v);
		vertices.Add(center - u);
		vertices.Add(center - v);
	}

	private void OnDisable()
	{
		if (!(mesh == null))
		{
			MeshFilter component = GetComponent<MeshFilter>();
			if (component != null && component.sharedMesh == mesh)
			{
				component.sharedMesh = null;
			}
			if (Application.IsPlaying(base.gameObject))
			{
				UnityEngine.Object.Destroy(mesh);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(mesh);
			}
			mesh = null;
		}
	}
}

}
