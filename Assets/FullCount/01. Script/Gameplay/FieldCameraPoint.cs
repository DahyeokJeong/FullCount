using UnityEngine;

namespace FullCount {

public sealed class FieldCameraPoint : MonoBehaviour
{
	[SerializeField]
	[Range(20f, 90f)]
	private float fieldOfView = 55f;

	public float FieldOfView => fieldOfView;

	public void Configure(Vector3 position, Vector3 focus, float fov)
	{
		base.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
		fieldOfView = fov;
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.cyan;
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Gizmos.DrawFrustum(Vector3.zero, fieldOfView, 25f, 0.3f, 1.7777778f);
	}
}

}
