using UnityEngine;

namespace FullCount {

public sealed class TrapdoorReceiver : MonoBehaviour
{
	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private PitchTrapdoor door;

	private Collider candidate;

	public void Configure(PlayerController game)
	{
		flow = game;
		door = game.GetComponent<PitchTrapdoor>();
	}

	private void OnTriggerEnter(Collider other)
	{
		candidate = other;
		TryCapture(other);
	}

	private void OnTriggerStay(Collider other)
	{
		candidate = other;
		TryCapture(other);
	}

	private void OnTriggerExit(Collider other)
	{
		if (candidate == other)
		{
			candidate = null;
		}
	}

	private void FixedUpdate()
	{
		if (candidate != null)
		{
			TryCapture(candidate);
		}
	}

	private void TryCapture(Collider other)
	{
		PinballBall componentInParent = other.GetComponentInParent<PinballBall>();
		if (componentInParent == null || !componentInParent.IsLive || !flow.IsPitching || flow.WasTimeoutPitch)
		{
			return;
		}
		GameController component = flow.GetComponent<GameController>();
		if ((object)component != null && component.IsTimeoutPending)
		{
			return;
		}
		if (door == null)
		{
			door = flow.GetComponent<PitchTrapdoor>();
		}
		if (door == null || !door.IsAcceptingBall)
		{
			return;
		}
		Bounds bounds = GetComponent<BoxCollider>().bounds;
		SphereCollider component2 = componentInParent.GetComponent<SphereCollider>();
		Vector3 vector = component2.attachedRigidbody.position + component2.attachedRigidbody.rotation * Vector3.Scale(component2.center, component2.transform.lossyScale);
		Vector3 extents = component2.bounds.extents;
		if (!(vector.x - extents.x < bounds.min.x) && !(vector.x + extents.x > bounds.max.x) && !(vector.z - extents.z < bounds.min.z) && !(vector.z + extents.z > bounds.max.z) && !(vector.y > extents.y + 0.12f))
		{
			flow.BeginTrapFall(componentInParent);
			if (!componentInParent.IsLive)
			{
				door.AllowCapturedBallBelowBoard(component2);
			}
		}
	}
}

}
