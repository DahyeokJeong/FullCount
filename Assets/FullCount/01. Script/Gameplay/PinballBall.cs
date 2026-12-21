using System;
using UnityEngine;

namespace FullCount {

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public sealed class PinballBall : MonoBehaviour
{
	[SerializeField]
	[Min(0f)]
	private float pocketLinearDamping = 0.2f;

	[SerializeField]
	[Min(0f)]
	private float pocketAngularDamping = 1.2f;

	[SerializeField]
	private Collider spectatorWall;

	private Rigidbody body;

	private SphereCollider sphere;

	private float quietTime;

	private float pocketTime;

	private float normalLinearDamping;

	private float normalAngularDamping;

	private bool dampingCached;

	private float nextBumperTime = float.NegativeInfinity;

	private float incomingVerticalSpeed;

	private Vector3 incomingVelocity;

	private Vector3 incomingSpin;

	private bool isRearPitchRunout;

	private float rearwardLimit;

	private float keepRearWallResultUntil;

	internal SphereCollider Sphere
	{
		get
		{
			if (!(sphere != null))
			{
				return sphere = GetComponent<SphereCollider>();
			}
			return sphere;
		}
	}

	internal Vector3 CollisionCenter => base.transform.TransformPoint(Sphere.center);

	public bool IsLive { get; private set; }

	public bool IsSettling { get; private set; }

	public bool HasSettled { get; private set; }

	public bool IsRearPitchRunout
	{
		get
		{
			if (isRearPitchRunout)
			{
				return spectatorWall != null;
			}
			return false;
		}
	}

	public bool HoldRearPitchResult
	{
		get
		{
			if (!IsRearPitchRunout)
			{
				return Time.time < keepRearWallResultUntil;
			}
			return true;
		}
	}

	public Vector3 IncomingVelocity => incomingVelocity;

	public event Action<Collision> Collided;

	public event Action Settled;

	public void ApplyNetwork(bool live, bool settling, bool settled)
	{
		IsLive = live;
		IsSettling = settling;
		HasSettled = settled;
	}

	public bool TryBeginBumperResponse()
	{
		if (!IsLive || isRearPitchRunout || Time.fixedTime < nextBumperTime)
		{
			return false;
		}
		nextBumperTime = Time.fixedTime + 0.04f;
		return true;
	}

	private void Awake()
	{
		Initialize();
		body.useGravity = true;
		body.solverIterations = 12;
		body.solverVelocityIterations = 8;
	}

	private void Initialize()
	{
		body = GetComponent<Rigidbody>();
		sphere = GetComponent<SphereCollider>();
		if (!dampingCached)
		{
			normalLinearDamping = body.linearDamping;
			normalAngularDamping = body.angularDamping;
			dampingCached = true;
		}
		body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
		body.interpolation = RigidbodyInterpolation.Interpolate;
	}

	public void Place(Transform origin)
	{
		Stop();
		body.position = origin.position;
		body.rotation = Quaternion.identity;
	}

	public void Launch(Vector3 velocity)
	{
		Initialize();
		bool isSettling = (HasSettled = false);
		IsSettling = isSettling;
		body.linearDamping = normalLinearDamping;
		body.angularDamping = normalAngularDamping;
		body.isKinematic = false;
		IsLive = true;
		float num = Mathf.Max(0.001f, sphere.radius * Mathf.Abs(base.transform.lossyScale.y));
		body.maxAngularVelocity = Mathf.Max(50f, velocity.magnitude / num);
		body.linearVelocity = velocity;
		incomingVerticalSpeed = velocity.y;
		incomingVelocity = velocity;
		body.angularVelocity = Vector3.Cross(Vector3.up, velocity) / num;
		incomingSpin = body.angularVelocity;
	}

	public void Stop()
	{
		if (body == null)
		{
			Initialize();
		}
		isRearPitchRunout = false;
		keepRearWallResultUntil = 0f;
		IsLive = false;
		bool isSettling = (HasSettled = false);
		IsSettling = isSettling;
		quietTime = (pocketTime = 0f);
		body.linearDamping = normalLinearDamping;
		body.angularDamping = normalAngularDamping;
		nextBumperTime = float.NegativeInfinity;
		if (!body.isKinematic)
		{
			body.linearVelocity = Vector3.zero;
			body.angularVelocity = Vector3.zero;
		}
		body.isKinematic = true;
	}

	public void BeginTrapFall()
	{
		IsLive = false;
		IsSettling = true;
		HasSettled = false;
		quietTime = (pocketTime = 0f);
		Vector3 linearVelocity = body.linearVelocity;
		Vector3 vector = Vector3.ClampMagnitude(new Vector3(linearVelocity.x, 0f, linearVelocity.z) * 0.12f, 2.5f);
		body.linearVelocity = vector + Vector3.up * Mathf.Min(linearVelocity.y, -2.2f);
		body.angularVelocity *= 0.12f;
		body.linearDamping = pocketLinearDamping;
		body.angularDamping = pocketAngularDamping;
	}

	public void SetPocketResistance(bool inside)
	{
		float num = (inside ? pocketLinearDamping : normalLinearDamping);
		float num2 = (inside ? pocketAngularDamping : normalAngularDamping);
		if (body.linearDamping != num)
		{
			body.linearDamping = num;
		}
		if (body.angularDamping != num2)
		{
			body.angularDamping = num2;
		}
	}

	public void BeginRearPitchRunout()
	{
		isRearPitchRunout = true;
		rearwardLimit = body.position.z;
		PreventPitchReturn();
	}

	private void PreventPitchReturn(bool keepRolling = false)
	{
		if (isRearPitchRunout && !body.isKinematic)
		{
			Vector3 position = body.position;
			rearwardLimit = Mathf.Min(rearwardLimit, position.z);
			if (position.z > rearwardLimit)
			{
				position.z = rearwardLimit;
				body.position = position;
			}
			Vector3 linearVelocity = body.linearVelocity;
			float num = ((keepRolling && spectatorWall != null) ? (-4f) : 0f);
			if (linearVelocity.z > num)
			{
				linearVelocity.z = num;
				body.linearVelocity = linearVelocity;
			}
		}
	}

	private void FixedUpdate()
	{
		PreventPitchReturn(keepRolling: true);
		incomingVerticalSpeed = body.linearVelocity.y;
		incomingVelocity = body.linearVelocity;
		incomingSpin = body.angularVelocity;
		if (IsSettling)
		{
			pocketTime += Time.fixedDeltaTime;
			bool flag = body.linearVelocity.sqrMagnitude < 0.0025f && body.angularVelocity.sqrMagnitude < 0.09f;
			quietTime = (flag ? (quietTime + Time.fixedDeltaTime) : 0f);
			if (!(pocketTime < 0.8f) && !(quietTime < 0.6f))
			{
				body.Sleep();
				IsSettling = false;
				HasSettled = true;
				this.Settled?.Invoke();
			}
		}
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (IsLive && !StopAtSpectatorWall(collision) && !RejectLateBatContact(collision))
		{
			ApplyBatWeight(collision);
			this.Collided?.Invoke(collision);
			LimitSurfaceLift(collision);
			PreventPitchReturn();
		}
	}

	private void OnCollisionStay(Collision collision)
	{
		if (IsLive && !StopAtSpectatorWall(collision) && !RejectLateBatContact(collision))
		{
			ApplyBatWeight(collision);
			LimitSurfaceLift(collision);
			PreventPitchReturn();
		}
	}

	private bool StopAtSpectatorWall(Collision collision)
	{
		if (!isRearPitchRunout || collision.collider != spectatorWall)
		{
			return false;
		}
		for (int i = 0; i < collision.contactCount; i++)
		{
			if (!(collision.GetContact(i).normal.z <= 0.1f))
			{
				Stop();
				keepRearWallResultUntil = Time.time + 0.35f;
				return true;
			}
		}
		return false;
	}

	private bool RejectLateBatContact(Collision collision)
	{
		Rigidbody attachedRigidbody = collision.collider.attachedRigidbody;
		if (attachedRigidbody != null && attachedRigidbody.TryGetComponent<BatSwing>(out var component) && !component.CanHitBall)
		{
			return true;
		}
		if (attachedRigidbody == null || !attachedRigidbody.TryGetComponent<BatSwing>(out var component2) || component2.IsContactAllowed(body.position, sphere.bounds.extents.y))
		{
			return false;
		}
		body.linearVelocity = incomingVelocity;
		body.angularVelocity = incomingSpin;
		return true;
	}

	private void ApplyBatWeight(Collision collision)
	{
		Rigidbody attachedRigidbody = collision.collider.attachedRigidbody;
		if (attachedRigidbody != null && attachedRigidbody.TryGetComponent<BatImpactProfile>(out var component))
		{
			component.Apply(body, incomingVelocity, incomingSpin, collision);
		}
	}

	private void LimitSurfaceLift(Collision collision)
	{
		if (!collision.collider.TryGetComponent<HorizontalReboundSurface>(out var component))
		{
			return;
		}
		Vector3 linearVelocity = body.linearVelocity;
		Vector3 vector = Vector3.ProjectOnPlane(incomingVelocity, Vector3.up);
		for (int i = 0; i < collision.contactCount; i++)
		{
			ContactPoint contact = collision.GetContact(i);
			Vector3 vector2 = contact.normal;
			if (Vector3.Dot(vector2, body.worldCenterOfMass - contact.point) < 0f)
			{
				vector2 = -vector2;
			}
			vector2 = Vector3.ProjectOnPlane(vector2, Vector3.up);
			if (!(vector2.sqrMagnitude < 0.25f))
			{
				vector2.Normalize();
				if ((!collision.collider.TryGetComponent<DefenderCatchFace>(out var _) || !(Vector3.Dot(vector2, collision.collider.transform.forward) > 0.85f)) && !(Vector3.Dot(vector, vector2) >= -0.1f) && !(Vector3.Dot(linearVelocity, vector2) > 0f))
				{
					Vector3 vector3 = Vector3.Reflect(vector, vector2) * 0.85f;
					linearVelocity.x = vector3.x;
					linearVelocity.z = vector3.z;
					break;
				}
			}
		}
		linearVelocity.y = Mathf.Min(linearVelocity.y, component.AllowedUpwardSpeed(incomingVerticalSpeed));
		body.linearVelocity = linearVelocity;
	}
}

}
