using UnityEngine;

namespace FullCount {

[RequireComponent(typeof(BoxCollider))]
public sealed class DefenderCatchFace : MonoBehaviour
{
	[SerializeField]
	[Range(0f, 1f)]
	private float frontNormalThreshold = 0.85f;

	[SerializeField]
	[Range(0f, 1f)]
	private float frontReboundRetention;

	[SerializeField]
	[Range(0f, 1f)]
	private float tangentRetention = 0.15f;

	[SerializeField]
	[Range(0f, 1f)]
	private float spinRetention = 0.05f;

	public int DampedCollisionCount { get; private set; }

	private void OnCollisionEnter(Collision collision)
	{
		Rigidbody rigidbody = collision.rigidbody;
		if (rigidbody == null || rigidbody.isKinematic || !rigidbody.TryGetComponent<PinballBall>(out var component) || !component.IsLive)
		{
			return;
		}
		Vector3 normalized = Vector3.ProjectOnPlane(base.transform.forward, Vector3.up).normalized;
		for (int i = 0; i < collision.contactCount; i++)
		{
			ContactPoint contact = collision.GetContact(i);
			Vector3 vector = contact.normal;
			if (Vector3.Dot(vector, rigidbody.worldCenterOfMass - contact.point) < 0f)
			{
				vector = -vector;
			}
			vector = Vector3.ProjectOnPlane(vector, Vector3.up).normalized;
			if (!(Vector3.Dot(vector, normalized) < frontNormalThreshold))
			{
				Vector3 linearVelocity = rigidbody.linearVelocity;
				Vector3 vector2 = Vector3.ProjectOnPlane(linearVelocity, Vector3.up);
				float num = Mathf.Max(0f, Vector3.Dot(vector2, normalized));
				Vector3 vector3 = normalized * num;
				rigidbody.linearVelocity = Vector3.up * linearVelocity.y + vector3 * frontReboundRetention + (vector2 - vector3) * tangentRetention;
				rigidbody.angularVelocity *= spinRetention;
				DampedCollisionCount++;
				break;
			}
		}
	}

	private void OnDrawGizmosSelected()
	{
		BoxCollider component = GetComponent<BoxCollider>();
		Gizmos.color = Color.green;
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Gizmos.DrawWireCube(component.center, component.size);
		Gizmos.DrawLine(component.center, component.center + Vector3.forward * (component.size.z * 0.5f + 0.5f));
	}
}

}
