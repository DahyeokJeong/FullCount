using UnityEngine;

namespace FullCount {

[RequireComponent(typeof(BatSwing))]
public sealed class BatImpactProfile : MonoBehaviour
{
	[SerializeField]
	[Min(0.1f)]
	private float length = 1.9f;

	[Header("Arcade contact response")]
	[SerializeField]
	[Min(1f)]
	private float reboundMultiplier = 2.2f;

	[SerializeField]
	[Min(0f)]
	private float minimumIncomingMultiplier = 1.6f;

	[SerializeField]
	[Min(1f)]
	private float maximumExitSpeed = 120f;

	[SerializeField]
	[Min(0f)]
	private float sidePredictionForwardSpeed = 4f;

	private BatterPositionController preparation;

	private PitchCurve pitch;

	private PitchPreviewUI preview;

	public float LastPosition { get; private set; }

	public float LastWeight { get; private set; }

	public int HitCount { get; private set; }

	public Vector3 LastIncoming { get; private set; }

	public Vector3 LastSolved { get; private set; }

	public Vector3 LastWeighted { get; private set; }

	public float Length => length;

	public float PredictionMultiplier
	{
		get
		{
			if (!(preparation == null) && !(pitch == null))
			{
				return MultiplierFor(preparation.PredictionIndex, pitch.ExpectedArrivalLane);
			}
			return 1f;
		}
	}

	public bool IsPredictionMatched => PredictionMultiplier == 1f;

	public bool LastContactMatched => LastWeight == 1f;

	public void ConfigurePrediction(BatterPositionController batter, PitchCurve curve)
	{
		preparation = batter;
		pitch = curve;
		preview = ((batter != null) ? batter.GetComponent<PitchPreviewUI>() : null);
	}

	public static float MultiplierFor(int predictedLane, int arrivalLane)
	{
		if (arrivalLane < 0 || predictedLane != arrivalLane)
		{
			return 0.5f;
		}
		return 1f;
	}

	public float WeightAt(float position)
	{
		return PredictionMultiplier;
	}

	public float PositionAt(Vector3 worldPoint)
	{
		return Mathf.Clamp01(base.transform.InverseTransformPoint(worldPoint).x / length);
	}

	public void Apply(Rigidbody ball, Vector3 incoming, Vector3 incomingSpin, Collision collision)
	{
		if (collision.contactCount != 0 && GetComponent<BatSwing>().CanHitBall)
		{
			Vector3 zero = Vector3.zero;
			for (int i = 0; i < collision.contactCount; i++)
			{
				zero += collision.GetContact(i).point;
			}
			LastPosition = PositionAt(zero / collision.contactCount);
			Record(incoming, ball.linearVelocity, ball.position);
			ball.linearVelocity = LastWeighted;
			ball.angularVelocity *= LastWeight;
		}
	}

	private void Record(Vector3 incoming, Vector3 solved, Vector3 contact)
	{
		LastWeight = ((preparation != null && preview != null) ? MultiplierFor(preparation.PredictionIndex, preview.ContactLane(contact)) : PredictionMultiplier);
		HitCount++;
		LastIncoming = incoming;
		LastSolved = solved;
		LastWeighted = OutgoingVelocity(incoming, solved, LastWeight);
		if (LastContactMatched && preparation != null && preparation.PredictionIndex != 1)
		{
			Vector3 lastWeighted = LastWeighted;
			float b = Mathf.Sqrt(Mathf.Max(0f, maximumExitSpeed * maximumExitSpeed - lastWeighted.x * lastWeighted.x));
			lastWeighted.z = Mathf.Min(lastWeighted.z + sidePredictionForwardSpeed, b);
			LastWeighted = lastWeighted;
		}
	}

	public Vector3 OutgoingVelocity(Vector3 incoming, Vector3 solved, float predictionWeight)
	{
		Vector3 vector = Vector3.ProjectOnPlane(solved, Vector3.up);
		float magnitude = Vector3.ProjectOnPlane(incoming, Vector3.up).magnitude;
		float num = Mathf.Min(maximumExitSpeed, Mathf.Max(vector.magnitude * reboundMultiplier, magnitude * minimumIncomingMultiplier));
		return (((vector.sqrMagnitude > 0.0001f) ? vector.normalized : new Vector3(incoming.x, 0f, Mathf.Abs(incoming.z)).normalized) * num + Vector3.up * solved.y) * Mathf.Clamp01(predictionWeight);
	}

	public void ApplyAssisted(Rigidbody ball, Vector3 incoming, Vector3 solved, float radius)
	{
		LastPosition = Mathf.Clamp01((ball.position.x - base.transform.position.x) / (length * Mathf.Abs(base.transform.lossyScale.x)));
		Record(incoming, solved, ball.position);
		ball.linearVelocity = LastWeighted;
		ball.angularVelocity = Vector3.Cross(Vector3.up, ball.linearVelocity) / Mathf.Max(0.001f, radius);
	}
}

}
