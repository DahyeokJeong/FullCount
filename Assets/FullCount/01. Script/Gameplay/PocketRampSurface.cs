using UnityEngine;

namespace FullCount {

public sealed class PocketRampSurface : MonoBehaviour
{
	[SerializeField]
	private Vector3 highEdge;

	[SerializeField]
	private Vector3 lowEdge;

	public Vector3 HighEdge => highEdge;

	public Vector3 LowEdge => lowEdge;

	public void Configure(Vector3 high, Vector3 low)
	{
		highEdge = high;
		lowEdge = low;
	}

	public float Progress(Vector3 position)
	{
		Vector3 rhs = Vector3.ProjectOnPlane(lowEdge - highEdge, Vector3.up);
		return Vector3.Dot(Vector3.ProjectOnPlane(position - highEdge, Vector3.up), rhs) / rhs.sqrMagnitude;
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.cyan;
		Gizmos.DrawLine(highEdge, lowEdge);
		Gizmos.DrawSphere(highEdge, 0.04f);
		Gizmos.DrawSphere(lowEdge, 0.04f);
	}
}

}
