using UnityEngine;
using UnityEngine.Serialization;

namespace FullCount {

[RequireComponent(typeof(Rigidbody), typeof(PinballBall))]
public sealed class PitchCurve : MonoBehaviour
{
	[SerializeField]
	[Range(0f, 0.9f)]
	private float bendStart = 0.45f;

	[SerializeField]
	[Range(0.01f, 0.5f)]
	private float bendRamp = 0.15f;

	[SerializeField]
	[Min(0f)]
	private float curveStrength = 1f;

	[SerializeField]
	private bool chargeControlsCurve;

	[FormerlySerializedAs("maximumCurveStrength")]
	[SerializeField]
	[Min(0f)]
	private float maximumLeftCurveStrength = 1.6f;

	[SerializeField]
	[Min(0f)]
	private float maximumRightCurveStrength = 1f;

	private Rigidbody body;

	private PinballBall ball;

	private PlayerController flow;

	private Vector3 origin;

	private Vector3 forward;

	private Vector3 lateral;

	private float distance;

	private float acceleration;

	private bool usesUITargets;

	private float leftTarget;

	private float rightTarget;

	private float targetHalfWidth;

	private float hittableMinimum = float.NegativeInfinity;

	private float hittableMaximum = float.PositiveInfinity;

	public bool IsActive { get; private set; }

	public int ExpectedArrivalLane { get; private set; } = 1;
	private PitchPreviewUI predictionUI;

	public void ConfigureArrivalTargets(float left, float right, float halfWidth, float minimumX = float.NegativeInfinity, float maximumX = float.PositiveInfinity)
	{
		leftTarget = left;
		rightTarget = right;
		targetHalfWidth = halfWidth;
		hittableMinimum = minimumX;
		hittableMaximum = maximumX;
		usesUITargets = true;
	}

	public void Configure(PlayerController game)
	{
		flow = game;
		predictionUI = game.GetComponent<PitchPreviewUI>();
		body = GetComponent<Rigidbody>();
		ball = GetComponent<PinballBall>();
	}

	public void Begin(int direction, Vector3 start, Vector3 target, float speed, float charge = 0f)
	{
		Stop();
		float x = EstimateArrival(start, target.z, target.z, direction, charge).x;
		if (predictionUI && predictionUI.HasPredictionLanes)
			ExpectedArrivalLane = predictionUI.LaneFor(x);
		else
		ExpectedArrivalLane = ((!usesUITargets) ? Mathf.Clamp(direction + 1, 0, 2) : ((!(Mathf.Abs(x - leftTarget) <= targetHalfWidth)) ? ((Mathf.Abs(x - rightTarget) <= targetHalfWidth) ? 2 : ((Mathf.Abs(x - start.x) <= targetHalfWidth) ? 1 : (-1))) : 0));
		if (direction != 0)
		{
			origin = start;
			Vector3 vector = Vector3.ProjectOnPlane(target - start, Vector3.up);
			distance = vector.magnitude;
			if (!(distance < 0.01f))
			{
				forward = vector / distance;
				lateral = Vector3.Cross(forward, Vector3.up).normalized * Mathf.Sign(direction);
				float num = Strength(direction, charge, distance);
				acceleration = num * speed * speed / distance;
				IsActive = true;
			}
		}
	}

	private float Strength(int direction, float charge, float travelDistance)
	{
		if (usesUITargets)
		{
			float num = Mathf.Sign(direction);
			float num2 = ((direction < 0) ? leftTarget : rightTarget);
			float num3 = Mathf.Max(num2 - targetHalfWidth * 0.97f, hittableMinimum);
			float num4 = Mathf.Min(num2 + targetHalfWidth * 0.97f, hittableMaximum);
			return Mathf.Abs(((num3 <= num4) ? Mathf.Lerp((direction < 0) ? num4 : num3, (direction < 0) ? num3 : num4, Mathf.Clamp01(charge)) : (num2 + num * Mathf.Lerp(-0.3f, 0.3f, Mathf.Clamp01(charge)) * targetHalfWidth)) - flow.PitchOrigin.x) / Mathf.Max(0.0001f, travelDistance * RampIntegral());
		}
		float b = ((direction < 0) ? maximumLeftCurveStrength : maximumRightCurveStrength);
		if (!chargeControlsCurve)
		{
			return curveStrength;
		}
		return Mathf.Lerp(curveStrength, b, Mathf.Clamp01(charge));
	}

	private float RampIntegral()
	{
		float num = 1f / 128f;
		float num2 = 0f;
		float num3 = 0f;
		for (int i = 0; i < 128; i++)
		{
			float num4 = ((float)i + 0.5f) * num;
			float num5 = ((num4 <= bendStart) ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((num4 - bendStart) / bendRamp)));
			num2 += num3 * num + 0.5f * num5 * num * num;
			num3 += num5 * num;
		}
		return num2;
	}

	public Vector3 EstimateArrival(Vector3 start, float referenceZ, float arrivalZ, int direction, float charge)
	{
		float num = Mathf.Max(0.01f, start.z - referenceZ);
		float num2 = Mathf.Clamp((start.z - arrivalZ) / num, 0f, 1.05f) / 128f;
		float num3 = 0f;
		float num4 = 0f;
		float num5 = ((direction == 0) ? 0f : Strength(direction, charge, num));
		for (int i = 0; i < 128; i++)
		{
			if (direction == 0)
			{
				break;
			}
			float num6 = ((float)i + 0.5f) * num2;
			float num7 = ((num6 <= bendStart) ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((num6 - bendStart) / bendRamp)));
			float num8 = num5 * num * num7;
			num3 += num4 * num2 + 0.5f * num8 * num2 * num2;
			num4 += num8 * num2;
		}
		return new Vector3(start.x + Mathf.Sign(direction) * num3, start.y, arrivalZ);
	}

	public void Stop()
	{
		IsActive = false;
	}

	public void BeginAimed(Vector3 start, Vector3 target, float speed, bool slider)
	{
		Stop();
		if (predictionUI && predictionUI.HasPredictionLanes)
			ExpectedArrivalLane = predictionUI.LaneFor(target.x);
		else
		ExpectedArrivalLane = ((!usesUITargets) ? PitchPreviewUI.LaneAt(target.x, start.x, 0.45f) : ((!(Mathf.Abs(target.x - leftTarget) <= targetHalfWidth)) ? ((Mathf.Abs(target.x - rightTarget) <= targetHalfWidth) ? 2 : ((Mathf.Abs(target.x - start.x) <= targetHalfWidth) ? 1 : (-1))) : 0));
		if (slider && !(Mathf.Abs(target.x - start.x) < 0.0001f))
		{
			origin = start;
			forward = Vector3.back;
			distance = Mathf.Max(0.01f, start.z - target.z);
			lateral = Vector3.right * Mathf.Sign(target.x - start.x);
			acceleration = Mathf.Abs(target.x - start.x) * speed * speed / (distance * distance * RampIntegral());
			IsActive = true;
		}
	}

	private void FixedUpdate()
	{
		if (!IsActive)
		{
			return;
		}
		if (!ball.IsLive || body.isKinematic || flow.HasBatContact || flow.IsResolved)
		{
			Stop();
			return;
		}
		float num = Vector3.Dot(body.position - origin, forward) / distance;
		if (num > 1.05f || Vector3.Dot(body.linearVelocity, forward) <= 0f)
		{
			Stop();
		}
		else if (!(num <= bendStart))
		{
			float num2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((num - bendStart) / bendRamp));
			body.AddForce(lateral * (acceleration * num2), ForceMode.Acceleration);
		}
	}

	private void OnDisable()
	{
		Stop();
	}
}

}
