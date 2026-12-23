using System;
using UnityEngine;

namespace FullCount {

[RequireComponent(typeof(Rigidbody))]
public sealed class BatSwing : MonoBehaviour
{
	private Rigidbody body;

	private Quaternion ready;

	private Quaternion finish;

	private float duration;

	private float elapsed;

	private Collider[] hitColliders;

	private bool contactEnabled = true;

	private bool recovering;

	[SerializeField]
	[Min(0.02f)]
	private float returnDuration = 0.12f;

	[SerializeField]
	[Range(1f, 3f)]
	private float initialSwingResponse = 1.8f;

	[SerializeField]
	private bool rejectLateContacts;

	[SerializeField]
	private SphereCollider targetBall;

	public bool BallContactLocked { get; private set; }

	public bool CanHitBall
	{
		get
		{
			if (!BallContactLocked && contactEnabled)
			{
				return IsStriking;
			}
			return false;
		}
	}

	public bool IsSwinging { get; private set; }

	public float Duration => duration;

    internal Quaternion PreviewRotation(float age)
    {
        if (age >= duration)
            return Quaternion.Slerp(finish,ready,Mathf.SmoothStep(0,1,(age-duration)/Mathf.Max(.02f,returnDuration)));
        return Quaternion.Slerp(ready,finish,1-Mathf.Pow(1-Mathf.Clamp01(age/Mathf.Max(.02f,duration)),initialSwingResponse));
    }

	public bool IsStriking
	{
		get
		{
			if (IsSwinging)
			{
				return !recovering;
			}
			return false;
		}
	}

	public void ConfigureContactLimits(SphereCollider ball)
	{
		targetBall = ball;
		rejectLateContacts = true;
	}

	public bool IsContactAllowed(Vector3 center, float radius)
	{
		if (rejectLateContacts)
		{
			if (center.z >= body.position.z - radius)
			{
				return center.x >= body.position.x;
			}
			return false;
		}
		return true;
	}

	private void UpdateCollisionPairs()
	{
		if (rejectLateContacts && !(targetBall == null) && hitColliders != null)
		{
			bool ignore = BallContactLocked || !contactEnabled || !IsContactAllowed(targetBall.attachedRigidbody.position, targetBall.bounds.extents.y);
			Collider[] array = hitColliders;
			foreach (Collider collider in array)
			{
				Physics.IgnoreCollision(targetBall, collider, ignore);
			}
		}
	}

	public void Stop()
	{
		ResetSwing();
	}

	private void Awake()
	{
		body = GetComponent<Rigidbody>();
		SetCollision(IsSwinging);
	}

	private void SetCollision(bool value)
	{
		if (hitColliders == null)
		{
			hitColliders = GetComponentsInChildren<Collider>();
		}
		Collider[] array = hitColliders;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].enabled = value;
		}
	}

	public void Configure(float readyAngle, float finishAngle, float seconds)
	{
		ready = Quaternion.Euler(0f, readyAngle, 0f);
		finish = Quaternion.Euler(0f, finishAngle, 0f);
		duration = Mathf.Max(0.02f, seconds);
		if (body == null)
		{
			body = GetComponent<Rigidbody>();
		}
		body.maxAngularVelocity = Mathf.Max(body.maxAngularVelocity, Quaternion.Angle(ready, finish) * (MathF.PI / 180f) / duration * initialSwingResponse);
		if (body.isKinematic)
		{
			body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
		}
	}

	public void ResetSwing()
	{
		if (body == null)
		{
			body = GetComponent<Rigidbody>();
		}
		IsSwinging = false;
		recovering = false;
		elapsed = 0f;
		body.rotation = ready;
		SetCollision(value: false);
	}

	public void SetContactEnabled(bool value)
	{
		contactEnabled = value && !BallContactLocked;
		SetCollision(IsStriking && contactEnabled);
		UpdateCollisionPairs();
	}

	public void LockBallContact()
	{
		BallContactLocked = true;
		contactEnabled = false;
		SetCollision(value: false);
		UpdateCollisionPairs();
		body.detectCollisions = false;
	}

	public void ResetBallContact()
	{
		BallContactLocked = false;
		contactEnabled = false;
		body.detectCollisions = true;
		SetCollision(value: false);
		UpdateCollisionPairs();
	}

	public void Swing(bool allowContact = true)
	{
		if (!IsSwinging)
		{
			ResetSwing();
			IsSwinging = true;
			contactEnabled = allowContact && !BallContactLocked;
			SetCollision(contactEnabled);
			UpdateCollisionPairs();
		}
	}

	public bool Owns(Collider other)
	{
		return other.attachedRigidbody == body;
	}

	private void FixedUpdate()
	{
		if (!IsSwinging)
		{
			return;
		}
		if (recovering)
		{
			elapsed += Time.fixedDeltaTime;
			float num = Mathf.Clamp01(elapsed / Mathf.Max(0.02f, returnDuration));
			body.MoveRotation(Quaternion.Slerp(finish, ready, Mathf.SmoothStep(0f, 1f, num)));
			if (num >= 1f)
			{
				IsSwinging = false;
				recovering = false;
			}
			return;
		}
		if (contactEnabled)
		{
			UpdateCollisionPairs();
		}
		if (elapsed >= duration)
		{
			recovering = true;
			elapsed = 0f;
			SetCollision(value: false);
		}
		else
		{
			elapsed += Time.fixedDeltaTime;
			float num2 = Mathf.Clamp01(elapsed / duration);
			num2 = 1f - Mathf.Pow(1f - num2, initialSwingResponse);
			body.MoveRotation(Quaternion.Slerp(ready, finish, num2));
		}
	}
}

}
