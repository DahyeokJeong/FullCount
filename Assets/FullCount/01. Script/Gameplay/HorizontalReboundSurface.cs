using UnityEngine;

namespace FullCount {

[DisallowMultipleComponent]
public sealed class HorizontalReboundSurface : MonoBehaviour
{
	[SerializeField]
	[Range(0f, 1f)]
	private float upwardRetention = 0.15f;

	[SerializeField]
	[Min(0f)]
	private float maximumUpwardSpeed = 0.8f;

	public float AllowedUpwardSpeed(float incomingY)
	{
		return Mathf.Min(Mathf.Max(0f, incomingY) * upwardRetention, maximumUpwardSpeed);
	}
}

}
