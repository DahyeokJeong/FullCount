using UnityEngine;
using UnityEngine.Rendering;

namespace FullCount {

[RequireComponent(typeof(PinballBall), typeof(Rigidbody))]
public sealed class SteelBallTrail : MonoBehaviour
{
	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private Material trailMaterial;

	[SerializeField]
	[Min(0f)]
	private float minimumSpeed = 4f;

	[SerializeField]
	[Min(0.01f)]
	private float pitchLifetime = 0.065f;

	[SerializeField]
	[Min(0.01f)]
	private float hitLifetime = 0.13f;

	private PinballBall ball;

	private Rigidbody body;

	private TrailRenderer trail;

	private Material material;

	private Vector3 previousPosition;

	private bool showingHitStyle;

	private bool hasPosition;

	internal float MinimumSpeed => minimumSpeed;

	private void Awake()
	{
		ball = GetComponent<PinballBall>();
		body = GetComponent<Rigidbody>();
		if (!(trailMaterial == null))
		{
			trail = GetComponent<TrailRenderer>();
			if (trail == null)
			{
				trail = base.gameObject.AddComponent<TrailRenderer>();
			}
			trail.emitting = false;
			trail.shadowCastingMode = ShadowCastingMode.Off;
			trail.receiveShadows = false;
			trail.minVertexDistance = 0.055f;
			trail.numCornerVertices = 2;
			trail.numCapVertices = 2;
			trail.alignment = LineAlignment.View;
			trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
			material = new Material(trailMaterial)
			{
				mainTexture = Texture2D.whiteTexture
			};
			material.SetColor("_Color", Color.white);
			trail.sharedMaterial = material;
			ApplyStyle(hit: false);
		}
	}

	private void OnEnable()
	{
		if (flow != null)
		{
			flow.PlayReset += ResetTrail;
		}
		ResetTrail();
	}

	private void OnDisable()
	{
		if (flow != null)
		{
			flow.PlayReset -= ResetTrail;
		}
		ResetTrail();
	}

	private void OnDestroy()
	{
		if (material != null)
		{
			Object.Destroy(material);
		}
	}

	private void LateUpdate()
	{
		if (trail == null || flow == null)
		{
			return;
		}
		Vector3 position = base.transform.position;
		float num = (hasPosition ? Vector3.Distance(previousPosition, position) : 0f);
		previousPosition = position;
		hasPosition = true;
		if (num > 3.5f)
		{
			trail.emitting = false;
			trail.Clear();
			return;
		}
		float num2 = (NetworkGameSession.IsRemote ? (num / Mathf.Max(Time.unscaledDeltaTime, 0.001f)) : body.linearVelocity.magnitude);
		bool hasBatContact = flow.HasBatContact;
		if (hasBatContact != showingHitStyle)
		{
			ApplyStyle(hasBatContact);
		}
		trail.emitting = ball.IsLive && !ball.IsSettling && !flow.IsResolved && num2 >= minimumSpeed;
	}

	private void ApplyStyle(bool hit)
	{
		showingHitStyle = hit;
		trail.time = (hit ? hitLifetime : pitchLifetime);
		trail.widthMultiplier = (hit ? 0.19f : 0.105f);
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(new Color(0.94f, 0.97f, 1f), 0f),
			new GradientColorKey(new Color(0.68f, 0.77f, 0.86f), 1f)
		}, new GradientAlphaKey[3]
		{
			new GradientAlphaKey(hit ? 0.72f : 0.36f, 0f),
			new GradientAlphaKey(hit ? 0.22f : 0.1f, 0.55f),
			new GradientAlphaKey(0f, 1f)
		});
		trail.colorGradient = gradient;
	}

	private void ResetTrail()
	{
		hasPosition = false;
		if (!(trail == null))
		{
			trail.emitting = false;
			trail.Clear();
		}
	}
}

}
