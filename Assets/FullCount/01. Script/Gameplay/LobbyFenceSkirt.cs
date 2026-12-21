using System;
using System.Collections.Generic;
using UnityEngine;

namespace FullCount {

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class LobbyFenceSkirt : MonoBehaviour
{
	[Serializable]
	private struct Segment
	{
		public Vector3 start;

		public Vector3 end;
	}

	[Serializable]
	private sealed class FenceProfile
	{
		public Segment[] segments;
	}

	[SerializeField]
	private TextAsset fenceProfile;

	[SerializeField]
	private float inset = 0.22f;

	[SerializeField]
	private float bottomHeight = -0.45f;

	[SerializeField]
	private float topHeight = 0.55f;

	private Mesh skirt;

	private void OnEnable()
	{
		Segment[] array = ((!(fenceProfile != null)) ? null : JsonUtility.FromJson<FenceProfile>(fenceProfile.text)?.segments);
		if (array == null)
		{
			return;
		}
		List<Vector3> list = new List<Vector3>();
		List<int> list2 = new List<int>();
		List<Vector2> list3 = new List<Vector2>();
		float num = 0f;
		Segment[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			Segment segment = array2[i];
			if (!(segment.start.y < 1f) && Mathf.Approximately(segment.start.y, segment.end.y))
			{
				Vector3 a = Inset(segment.start);
				Vector3 b = Inset(segment.end);
				float num2 = num + Vector3.Distance(a, b);
				int count = list.Count;
				list.Add(new Vector3(a.x, bottomHeight, a.z));
				list.Add(new Vector3(a.x, topHeight, a.z));
				list.Add(new Vector3(b.x, topHeight, b.z));
				list.Add(new Vector3(b.x, bottomHeight, b.z));
				list3.Add(new Vector2(num, 0f));
				list3.Add(new Vector2(num, 1f));
				list3.Add(new Vector2(num2, 1f));
				list3.Add(new Vector2(num2, 0f));
				list2.AddRange(new int[6]
				{
					count,
					count + 1,
					count + 2,
					count,
					count + 2,
					count + 3
				});
				num = num2;
			}
		}
		skirt = new Mesh
		{
			name = "Lobby outfield wall lower trim",
			hideFlags = HideFlags.HideAndDontSave
		};
		skirt.SetVertices(list);
		skirt.SetUVs(0, list3);
		skirt.SetTriangles(list2, 0);
		skirt.RecalculateNormals();
		GetComponent<MeshFilter>().sharedMesh = skirt;
	}

	private Vector3 Inset(Vector3 point)
	{
		Vector3 vector = new Vector3(point.x, 0f, point.z);
		return vector - vector.normalized * inset;
	}

	private void OnDisable()
	{
		if (!(skirt == null))
		{
			GetComponent<MeshFilter>().sharedMesh = null;
			if (Application.IsPlaying(base.gameObject))
			{
				UnityEngine.Object.Destroy(skirt);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(skirt);
			}
		}
	}
}

}
