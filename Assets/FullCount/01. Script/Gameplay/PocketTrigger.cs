using System;
using UnityEngine;

namespace FullCount {

public sealed class PocketTrigger : MonoBehaviour
{
	[SerializeField]
	private PocketKind kind;

	[SerializeField]
	private bool pitchReceiver;

	[SerializeField]
	[Min(0.01f)]
	private float strikeHalfWidth = 0.4f;

	[SerializeField]
	private FielderPosition fielder;

	[SerializeField]
	private bool outfieldPocket;

	private Collider volume;

	internal bool IsOutfieldPocket => outfieldPocket;

	internal Collider Volume
	{
		get
		{
			if (!(volume != null))
			{
				return volume = GetComponent<Collider>();
			}
			return volume;
		}
	}

	public FielderPosition Fielder => fielder;

	public PocketKind Kind => kind;

	public float StrikeHalfWidth => strikeHalfWidth;

	public event Action<PocketTrigger, PinballBall> Entered;

	public void ConfigureFielder(FielderPosition position)
	{
		fielder = position;
	}

	public bool HasFullyEntered(PinballBall ball)
	{
		if (ball.Sphere.bounds.max.y <= Volume.bounds.max.y)
		{
			return ContainsCenter(ball);
		}
		return false;
	}

	public bool ContainsCenter(PinballBall ball)
	{
		return ContainsCenter(ball.CollisionCenter);
	}

	internal bool ContainsCenter(Vector3 center)
	{
		return HorizontalDistanceSquared(center, 1E-06f) < 1E-06f;
	}

	internal float HorizontalDistanceSquared(Vector3 center, float limitSquared)
	{
		if (center.y >= -0.01f)
		{
			return float.PositiveInfinity;
		}
		Collider collider = Volume;
		if (!collider.enabled || !base.gameObject.activeInHierarchy)
		{
			return float.PositiveInfinity;
		}
		Bounds bounds = collider.bounds;
		if (center.y < bounds.min.y - 2f)
		{
			return float.PositiveInfinity;
		}
		Vector3 vector = new Vector3(center.x, bounds.center.y, center.z);
		if (bounds.SqrDistance(vector) > limitSquared)
		{
			return float.PositiveInfinity;
		}
		return (collider.ClosestPoint(vector) - vector).sqrMagnitude;
	}

	public PocketKind KindFor(PinballBall ball)
	{
		if (!pitchReceiver)
		{
			return kind;
		}
		if (!(Mathf.Abs(ball.transform.position.x - base.transform.position.x) <= strikeHalfWidth))
		{
			return PocketKind.Ball;
		}
		return PocketKind.Strike;
	}

	public void ConfigurePitchReceiver(float halfWidth)
	{
		pitchReceiver = true;
		strikeHalfWidth = halfWidth;
	}

	public void Configure(PocketKind value)
	{
		kind = value;
		GetComponent<Collider>().isTrigger = true;
	}

	private void OnTriggerEnter(Collider other)
	{
		PinballBall componentInParent = other.GetComponentInParent<PinballBall>();
		if (componentInParent != null && componentInParent.IsLive)
		{
			this.Entered?.Invoke(this, componentInParent);
		}
	}
}

}
