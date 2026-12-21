using UnityEngine;

namespace FullCount {

public sealed class PitcherModelView : MonoBehaviour
{
	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private Transform waist;

	private PitchInput input;

	private DemoAutoPitcher automatic;

	private Quaternion ready;

	private float yaw;

	private void Awake()
	{
		ready = waist.localRotation;
		input = flow.GetComponent<PitchInput>();
		automatic = flow.GetComponent<DemoAutoPitcher>();
	}

	private void OnEnable()
	{
		flow.PlayReset += ResetPose;
	}

	private void OnDisable()
	{
		flow.PlayReset -= ResetPose;
	}

	private void LateUpdate()
	{
		bool flag = flow.IsPitchCommitted || (flow.IsReady && (input.IsCharging || automatic.IsPreparingPitch));
		yaw = Mathf.MoveTowards(yaw, flag ? 90f : 0f, (flag ? 320f : 600f) * Time.deltaTime);
		waist.localRotation = ready * Quaternion.Euler(0f, yaw, 0f);
	}

	private void ResetPose()
	{
		yaw = 0f;
		waist.localRotation = ready;
	}
}

}
