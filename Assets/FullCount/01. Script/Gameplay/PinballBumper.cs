using System;
using UnityEngine;
using UnityEngine.Events;

namespace FullCount {

[DisallowMultipleComponent]
public sealed class PinballBumper : MonoBehaviour
{
	[SerializeField]
	[Range(0f, 2f)]
	private float speedMultiplier = 1f;

	[SerializeField]
	[Min(0f)]
	private float popSpeed = 6f;

	[SerializeField]
	[Min(0f)]
	private float maximumReboundSpeed = 65f;

	[SerializeField]
	private bool sidesAndBackOnly;

	[SerializeField]
	private UnityEvent onBounced = new UnityEvent();

	public int ActivationCount { get; private set; }

	public bool SidesAndBackOnly => sidesAndBackOnly;

	public float LastReboundSpeed { get; private set; }

	public event Action<Vector3, Vector3, float> Bounced;

	public void Configure(bool excludeFront)
	{
		sidesAndBackOnly = excludeFront;
	}

	public void ConfigureRebound(float multiplier, float speedLimit = 65f, float extraPopSpeed = 6f)
	{
		speedMultiplier = Mathf.Clamp(multiplier, 0f, 2f);
		maximumReboundSpeed = Mathf.Max(0f, speedLimit);
		popSpeed = Mathf.Max(0f, extraPopSpeed);
	}

	private void OnValidate()
	{
		speedMultiplier = Mathf.Clamp(speedMultiplier, 0f, 2f);
		maximumReboundSpeed = Mathf.Max(0f, maximumReboundSpeed);
		popSpeed = Mathf.Max(0f, popSpeed);
	}

	private void OnCollisionEnter(Collision collision)
	{
		Rigidbody rigidbody = collision.rigidbody;
		if (rigidbody == null || rigidbody.isKinematic || !rigidbody.TryGetComponent<PinballBall>(out var component) || !component.IsLive)
		{
			return;
		}
		Vector3 vector = Vector3.ProjectOnPlane(collision.relativeVelocity, Vector3.up);
		if (vector.sqrMagnitude < 0.01f)
		{
			return;
		}
		Vector3 vector2 = Vector3.zero;
		Vector3 arg = Vector3.zero;
		float num = 0.1f;
		for (int i = 0; i < collision.contactCount; i++)
		{
			ContactPoint contact = collision.GetContact(i);
			Vector3 vector3 = contact.normal;
			if (Vector3.Dot(vector3, rigidbody.worldCenterOfMass - contact.point) < 0f)
			{
				vector3 = -vector3;
			}
			vector3 = Vector3.ProjectOnPlane(vector3, Vector3.up);
			if (vector3.sqrMagnitude < 0.25f)
			{
				continue;
			}
			vector3.Normalize();
			if (!sidesAndBackOnly || !(Vector3.Dot(vector3, base.transform.forward) > 0.5f))
			{
				float num2 = Mathf.Abs(Vector3.Dot(vector, vector3));
				if (!(num2 <= num))
				{
					num = num2;
					vector2 = vector3;
					arg = contact.point;
				}
			}
		}
		if (!(vector2 == Vector3.zero) && component.TryBeginBumperResponse())
		{
			if (Vector3.Dot(vector, vector2) > 0f)
			{
				vector = -vector;
			}
			Vector3 vector4 = Vector3.Reflect(vector, vector2) * speedMultiplier + vector2 * popSpeed;
			if (maximumReboundSpeed > 0f)
			{
				vector4 = Vector3.ClampMagnitude(vector4, maximumReboundSpeed);
			}
			float magnitude = vector4.magnitude;
			rigidbody.linearVelocity = vector4 + Vector3.up * rigidbody.linearVelocity.y;
			SphereCollider component2 = rigidbody.GetComponent<SphereCollider>();
			float num3 = Mathf.Max(0.001f, component2.radius * Mathf.Abs(component2.transform.lossyScale.y));
			rigidbody.maxAngularVelocity = Mathf.Max(rigidbody.maxAngularVelocity, magnitude / num3);
			rigidbody.angularVelocity = Vector3.Cross(Vector3.up, vector4) / num3 + Vector3.up * rigidbody.angularVelocity.y;
			LastReboundSpeed = magnitude;
			ActivationCount++;
			this.Bounced?.Invoke(arg, vector2, Mathf.InverseLerp(0f, (maximumReboundSpeed > 0f) ? maximumReboundSpeed : 65f, magnitude));
			onBounced.Invoke();
		}
	}
}

}
