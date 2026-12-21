using System;
using UnityEngine;

namespace FullCount {

public sealed class PitchSpringView : MonoBehaviour
{
	[SerializeField]
	private PitchInput input;

	[SerializeField]
	private LineRenderer coil;

	[SerializeField]
	private Transform handle;

	private const int Segments = 96;

	private readonly Vector3[] points = new Vector3[97];

	private float extension;

	private void Awake()
	{
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
	}

	public void Configure(PitchInput source, LineRenderer spring, Transform grip)
	{
		input = source;
		coil = spring;
		handle = grip;
	}

	private void LateUpdate()
	{
		float num = (input.IsCharging ? input.Charge : 0f);
		extension = (input.IsCharging ? num : Mathf.MoveTowards(extension, num, Time.deltaTime * 8f));
		float num2 = 0.5f + extension * 0.65f;
		for (int i = 0; i <= 96; i++)
		{
			float num3 = (float)i / 96f;
			float f = num3 * MathF.PI * 16f;
			points[i] = new Vector3(Mathf.Cos(f) * 0.09f, Mathf.Sin(f) * 0.09f, num3 * num2);
		}
		coil.positionCount = points.Length;
		coil.SetPositions(points);
		handle.localPosition = Vector3.forward * num2;
	}
}

}
