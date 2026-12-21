using UnityEngine;

namespace FullCount {

[RequireComponent(typeof(BoxCollider))]
public sealed class HomeReturnGate : MonoBehaviour
{
	[SerializeField]
	private PlayerController flow;

	private BoxCollider barrier;

	public void Configure(PlayerController game)
	{
		flow = game;
		GetComponent<BoxCollider>().enabled = false;
	}

	private void Awake()
	{
		barrier = GetComponent<BoxCollider>();
		barrier.enabled = false;
	}

	private void FixedUpdate()
	{
		barrier.enabled = flow != null && flow.HasBatContact && !flow.IsResolved;
	}

	private void OnDisable()
	{
		if (barrier != null)
		{
			barrier.enabled = false;
		}
	}
}

}
