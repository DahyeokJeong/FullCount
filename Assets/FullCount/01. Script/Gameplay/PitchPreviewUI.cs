using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

[RequireComponent(typeof(PlayerController))]
public sealed class PitchPreviewUI : MonoBehaviour
{
	[SerializeField]
	private GameObject gauge;
	internal GameObject Gauge => gauge;

	[SerializeField]
	private RectTransform gaugeAnchor;

	[SerializeField]
	private Image fill;

	[SerializeField]
	private Text caption;

	[SerializeField]
	private Image dangerRegion;
	[SerializeField] private Image staminaBar;

	[SerializeField]
	private bool tintChargeInDanger = true;

	private Color safeFillColor;

	private RectTransform gaugeRect;

	private Canvas gaugeCanvas;

	private Canvas strikeCanvas;

	[SerializeField]
	private LineRenderer arrivalRing;

	[SerializeField]
	private PitchCurve curve;

	[SerializeField]
	private Transform bat;

	[SerializeField]
	private float arrivalDepthOffset;

	[SerializeField]
	[Min(0.02f)]
	private float radius = 0.12f;

	[SerializeField]
	[Min(0.1f)]
	private float strikeGridHeightToWidth = 1.4f;

	[Header("Batter prediction")]
	[SerializeField]
	[Min(0.01f)]
	private float centerLaneHalfWidth = 0.45f;

	private bool usesUILanes;

	private float[] laneCenters = new float[3];

	private float laneHalfWidth;

	private PlayerController flow;

	private PitchInput input;

	private DemoAutoPitcher automatic;

	private PitchTrapdoor trap;

	private GameController game;

	private Vector3 target;

	[SerializeField]
	private RectTransform strikeGrid;

	private float releasedAt = -10f;

	private static readonly int RingBaseColor = Shader.PropertyToID("_BaseColor");

	private static readonly Color StrikeRingColor = new Color32(21, 166, byte.MaxValue, byte.MaxValue);

	private static readonly Color BallRingColor = new Color32(byte.MaxValue, 56, 65, byte.MaxValue);

	private MaterialPropertyBlock ringProperties;

	private bool ringShowsBall;

	public int ArrivalLane => LaneFor(target.x);

	public bool IsGaugeVisible
	{
		get
		{
			if (gauge != null)
			{
				return gauge.activeSelf;
			}
			return false;
		}
	}

	public bool IsRingVisible
	{
		get
		{
			if (arrivalRing != null)
			{
				return arrivalRing.gameObject.activeSelf;
			}
			return false;
		}
	}

	public bool HasRingGeometry
	{
		get
		{
			if (arrivalRing != null && arrivalRing.positionCount == 64)
			{
				return !arrivalRing.useWorldSpace;
			}
			return false;
		}
	}

	public Vector3 ArrivalPosition => target;

	public float DisplayedCharge { get; private set; }

	private float GaugeStamina
	{
		get
		{
			if (!(flow.Stamina == null))
			{
				if (!flow.IsPitching)
				{
					return flow.Stamina.Remaining;
				}
				return flow.Stamina.BeforeLastRelease;
			}
			return 1f;
		}
	}

	private bool IsBallTarget
	{
		get
		{
			if (flow.TryClassifyPitchX(target.x, out var strike))
			{
				return !strike;
			}
			return false;
		}
	}

	public void ConfigureDangerRegion(Image image)
	{
		dangerRegion = image;
	}


	private void UpdateDanger(float remaining, bool charging)
	{
		if (!dangerRegion || !flow.Stamina) return;
		float spend = flow.Stamina.Cost(DisplayedCharge) / flow.Stamina.Maximum;
		var rect = dangerRegion.rectTransform;
		rect.anchorMin = new Vector2(Mathf.Max(0, remaining - spend), 0);
		rect.anchorMax = new Vector2(remaining, 1);
		if (staminaBar)
		{
			staminaBar.rectTransform.anchorMax = rect.anchorMax;
			staminaBar.color = remaining <= .3f ? new Color32(255,177,33,255) : new Color32(64,233,151,255);
		}
		rect.offsetMin = rect.offsetMax = Vector2.zero;
		dangerRegion.color = new Color32(249, 43, 54, 245);
		dangerRegion.gameObject.SetActive(remaining > 0);
		fill.color = !tintChargeInDanger || !charging ? safeFillColor :
			DisplayedCharge < .5f ? Color.Lerp(Color.green, Color.yellow, DisplayedCharge * 2) :
			Color.Lerp(Color.yellow, Color.red, DisplayedCharge * 2 - 1);
	}

	private float releasedX;
	private int boundary = -1;

	internal float ResolvePitch(float intended, float exact, bool bypass)
	{
		boundary = -1;
		if (TutorialSession.First && usesUILanes) return releasedX = laneCenters[flow.Preparation.PredictionIndex];
		releasedX = intended;
		if (bypass || !usesUILanes || (flow.TryClassifyPitchX(intended, out var strike) && !strike))
			return intended;
		int lane = 1;
		for (int i = 0; i < 3; i++)
			if (Mathf.Abs(intended - laneCenters[i]) < Mathf.Abs(intended - laneCenters[lane])) lane = i;
		if (TutorialSession.TeachingSlider && lane == 1) lane = intended < laneCenters[1] ? 0 : 2;
		if (exact >= 1 || UnityEngine.Random.value < exact) return releasedX = laneCenters[lane];
		boundary = lane == 1 ? UnityEngine.Random.Range(0, 2) : lane / 2;
		return releasedX = (laneCenters[boundary] + laneCenters[boundary + 1]) * .5f;
	}

	private float bottom = float.NegativeInfinity, top = float.PositiveInfinity;
	internal void SetPredictionHeight(float a, float b)
	{
		if (float.IsNaN(a) || float.IsNaN(b)) return;
		bottom = Mathf.Min(a, b);
		top = Mathf.Max(a, b);
	}

	internal int ContactLane(Vector3 point)
	{
		if (point.y < bottom || point.y > top) return -1;
		// A bending pitch can touch the bat before the centre reaches the plate.
		return LaneFor(boundary >= 0 ? releasedX : point.x);
	}

	internal bool HasPredictionLanes => usesUILanes;
	internal int LaneFor(float worldX)
	{
		if (!usesUILanes)
		{
			return LaneAt(worldX, flow.PitchOrigin.x, centerLaneHalfWidth);
		}
		// Expanded lanes can overlap. A ball inside the selected box always matches.
		if (flow && flow.Preparation)
		{
			int selected = flow.Preparation.PredictionIndex;
			if (boundary >= 0 && (selected == boundary || selected == boundary + 1) && Mathf.Abs(worldX - releasedX) < laneHalfWidth * .25f) return selected;
			if ((uint)selected < laneCenters.Length && Mathf.Abs(worldX - laneCenters[selected]) <= laneHalfWidth)
				return selected;
		}
		for (int i = 0; i < laneCenters.Length; i++)
		{
			if (Mathf.Abs(worldX - laneCenters[i]) <= laneHalfWidth)
			{
				return i;
			}
		}
		return -1;
	}

	public void ConfigurePredictionLanes(float left, float center, float right, float halfWidth)
	{
		laneCenters[0] = left;
		laneCenters[1] = center;
		laneCenters[2] = right;
		laneHalfWidth = halfWidth;
		usesUILanes = true;
	}

	public static int LaneAt(float arrivalX, float plateCenterX, float halfWidth)
	{
		if (!(arrivalX < plateCenterX - halfWidth))
		{
			if (!(arrivalX > plateCenterX + halfWidth))
			{
				return 1;
			}
			return 2;
		}
		return 0;
	}

	public void CaptureNetwork(ref GameFrameMessage frame)
	{
		frame.gaugeVisible = gauge.activeSelf;
		frame.ringVisible = flow.IsReady || flow.IsPitchCommitted || (flow.IsPitching && !flow.HasBatContact);
		frame.arrivalLane = ArrivalLane;
		frame.previewCharge = DisplayedCharge;
		frame.gaugeStamina = GaugeStamina;
		frame.ringPosition = arrivalRing.transform.position;
		frame.gaugeCaption = caption.text;
	}

	public void ApplyNetwork(GameFrameMessage frame)
	{
		gauge.SetActive(frame.gaugeVisible);
		target = frame.ringPosition;
		DisplayedCharge = frame.previewCharge;
		if (frame.gaugeVisible)
		{
			fill.fillAmount = frame.previewCharge;
			caption.text = frame.gaugeCaption;
			UpdateDanger(frame.gaugeStamina, frame.charging);
		}
		bool flag = !NetworkGameSession.LocalIsBatter;
		bool flag2 = flow.Preparation.IsPrepared && flow.Preparation.PredictionIndex == frame.arrivalLane;
		bool ringVisible = frame.ringVisible && (flag || (!flow.IsReady && (flag2 || (flow.IsPitching && IsBallTarget)) && !trap.IsAcceptingBall));
		UpdateMarkerPositions(flag, ringVisible);
	}

	public void Configure(GameObject root, Image bar, Text label, LineRenderer ring, PitchCurve prediction, Transform batTransform)
	{
		gauge = root;
		fill = bar;
		caption = label;
		arrivalRing = ring;
		curve = prediction;
		bat = batTransform;
	}

	private void Awake()
	{
		flow = GetComponent<PlayerController>();
		input = GetComponent<PitchInput>();
		automatic = GetComponent<DemoAutoPitcher>();
		trap = GetComponent<PitchTrapdoor>();
		game = GetComponent<GameController>();
		safeFillColor = fill.color;
		gaugeRect = ((gaugeAnchor != null) ? gaugeAnchor : ((RectTransform)gauge.transform));
		gaugeCanvas = gaugeRect.GetComponentInParent<Canvas>();
		strikeCanvas = ((strikeGrid != null) ? strikeGrid.GetComponentInParent<Canvas>() : null);
		InitializeRing();
	}

	private void OnEnable()
	{
		if (flow == null)
		{
			flow = GetComponent<PlayerController>();
		}
		flow.Pitched += OnPitch;
		flow.PlayReset += Clear;
		Clear();
	}

	private void OnDisable()
	{
		if (flow != null)
		{
			flow.Pitched -= OnPitch;
			flow.PlayReset -= Clear;
		}
		Clear();
	}

	private void Clear()
	{
		releasedAt = -10f;
		if (gauge != null)
		{
			gauge.SetActive(value: false);
		}
		if (arrivalRing != null)
		{
			arrivalRing.gameObject.SetActive(value: false);
		}
		if (strikeGrid != null)
		{
			strikeGrid.gameObject.SetActive(value: false);
		}
		DisplayedCharge = 0f;
	}

	private void OnPitch(float speed)
	{
		releasedAt = Time.unscaledTime;
		SetTarget(flow.PitchCurveDirection, flow.CurrentPitchCharge);
		DisplayedCharge = flow.CurrentPitchCharge;
	}

	private void SetTarget(int direction, float charge)
	{
		float z = bat.position.z;
		float num = z + arrivalDepthOffset;
		target = (flow.UsesPitchAim ? new Vector3(flow.Aim.TargetX(curve, z), flow.PitchOrigin.y, num) : curve.EstimateArrival(flow.PitchOrigin, z, num, direction, charge));
		if (automatic && automatic.Running && automatic.PlannedX.HasValue && !flow.WasTimeoutPitch)
            target.x = automatic.PlannedX.Value;
        if (flow.IsPitching) target.x = releasedX;
		if (flow.TryGetStrikeZone(out var center, out var _))
		{
			target.y = center.y;
			target.z = center.z;
		}
		else
		{
			target.x = Mathf.Round(target.x / 0.05f) * 0.05f;
			target.y = bat.position.y;
		}
		arrivalRing.transform.position = target;
	}

	private void LateUpdate()
	{
		bool flag = flow.Preparation != null && flow.Preparation.IsPrepared;
		bool flag2 = flow.IsReady && flag;
		bool running = automatic.Running;
		bool flag3 = flag2 && (running ? automatic.IsPreparingPitch : input.IsCharging);
		bool flag4 = flag2 && game != null && game.IsTimeoutPending;
		bool isPitchCommitted = flow.IsPitchCommitted;
		bool flag5 = flow.IsPitching && Time.unscaledTime - releasedAt < 0.3f;
		bool flag6 = flag3 || flag4 || isPitchCommitted || flag5 || (flag2 && !running);
		gauge.SetActive(flag6);
		if (isPitchCommitted)
		{
			DisplayedCharge = flow.CurrentPitchCharge;
			SetTarget(flow.PitchCurveDirection, flow.CurrentPitchCharge);
		}
		if (flag2 || (flow.IsReady && flow.UsesPitchAim))
		{
			DisplayedCharge = (flag4 ? 0f : (running ? automatic.PreviewCharge : input.Charge));
			int direction = ((!flag4) ? (running ? automatic.PlannedDirection : flow.PitchCurveDirection) : 0);
			float charge = (flag4 ? 0f : (running ? automatic.PlannedCharge : input.Charge));
			SetTarget(direction, charge);
		}
		if (flag6)
		{
			fill.fillAmount = DisplayedCharge;
			UpdateDanger(GaugeStamina, flag3);
			caption.text = (flag4 ? "실투" : (isPitchCommitted ? "투구 확정" : (flag5 ? "투구!" : (flag3 ? "투구 준비" : "투구 대기"))));
		}
		bool flag7 = flow.IsPitching && !flow.HasBatContact;
		bool flag8 = flow.Preparation != null && flow.Preparation.IsPrepared && flow.Preparation.PredictionIndex == ArrivalLane;
		bool flag9 = (NetworkGameSession.IsActive ? (!NetworkGameSession.LocalIsBatter) : (GameModeSelection.ComputerIsBatting || GameModeSelection.Current == GameMode.LocalMultiplayer || GameModeSelection.Current == GameMode.PitchingTest));
		bool ringVisible = (isPitchCommitted || flag7 || (flag9 && flow.IsReady)) && (flag9 || ((flag8 || (flag7 && IsBallTarget)) && !trap.IsAcceptingBall));
		UpdateMarkerPositions(flag9, ringVisible);
	}

	private void UpdateMarkerPositions(bool pitcher, bool ringVisible)
	{
		bool flag = !PauseMenuUI.IsPaused && !flow.ReturningToPlay && !flow.EffectsPreview && (!NetworkGameSession.IsActive || (NetworkGameSession.Instance.MatchReady && !NetworkGameSession.Instance.MatchPaused)) && (game == null || !game.IsFinished);
		ringVisible = ringVisible && flag;
		arrivalRing.gameObject.SetActive(ringVisible);
		if (ringVisible)
		{
			bool isBallTarget = IsBallTarget;
			if (isBallTarget != ringShowsBall)
			{
				ringShowsBall = isBallTarget;
				SetRingColor(isBallTarget ? BallRingColor : StrikeRingColor);
			}
		}
		bool flag2 = strikeGrid != null && pitcher && flag && (flow.IsReady || flow.IsPitchCommitted || flow.IsPitching);
		Camera camera = ((ringVisible || flag2 || gauge.activeSelf) ? Camera.main : null);
		if (camera != null)
		{
			if (ringVisible)
			{
				arrivalRing.transform.SetPositionAndRotation(target, camera.transform.rotation);
			}
			if (gauge.activeSelf)
			{
				PositionGauge(camera);
			}
		}
		UpdateStrikeGrid(flag2 ? camera : null);
	}

	private void PositionGauge(Camera camera)
	{
		if (!(gaugeCanvas == null))
		{
			Vector3 vector = camera.WorldToScreenPoint(flow.PitchOrigin + Vector3.up * 0.85f);
			if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)gaugeRect.parent, vector, (gaugeCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : gaugeCanvas.worldCamera, out var localPoint))
			{
				gaugeRect.anchoredPosition = localPoint;
			}
		}
	}

	private void UpdateStrikeGrid(Camera camera)
	{
		if (strikeGrid == null)
		{
			return;
		}
		if (camera == null || strikeCanvas == null || !flow.TryGetStrikeZone(out var center, out var halfWidth))
		{
			strikeGrid.gameObject.SetActive(value: false);
			if (arrivalRing.gameObject.activeSelf)
			{
				arrivalRing.transform.localScale = Vector3.one;
			}
			return;
		}
		strikeGrid.gameObject.SetActive(value: true);
		if (arrivalRing.gameObject.activeSelf)
		{
			arrivalRing.transform.localScale = Vector3.one * (flow.BallRadius / radius);
		}
		RectTransform rect = (RectTransform)strikeGrid.parent;
		Camera cam = ((strikeCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : strikeCanvas.worldCamera);
		float num = -0.75f * halfWidth;
		float y = num + 2f * halfWidth * strikeGridHeightToWidth;
		Vector3 vector = camera.WorldToScreenPoint(center + new Vector3(0f - halfWidth, num));
		Vector3 vector2 = camera.WorldToScreenPoint(center + new Vector3(halfWidth, y));
		RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, vector, cam, out var localPoint);
		RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, vector2, cam, out var localPoint2);
		strikeGrid.anchoredPosition = (localPoint + localPoint2) * 0.5f;
		strikeGrid.sizeDelta = new Vector2(Mathf.Abs(localPoint2.x - localPoint.x), Mathf.Abs(localPoint2.y - localPoint.y));
	}

	private void InitializeRing()
	{
		ringProperties = new MaterialPropertyBlock();
		SetRingColor(StrikeRingColor);
		arrivalRing.useWorldSpace = false;
		arrivalRing.loop = true;
		arrivalRing.positionCount = 64;
		for (int i = 0; i < 64; i++)
		{
			float f = (float)i * MathF.PI * 2f / 64f;
			arrivalRing.SetPosition(i, new Vector3(Mathf.Cos(f) * radius, Mathf.Sin(f) * radius, 0f));
		}
	}

	private void SetRingColor(Color color)
	{
		arrivalRing.GetPropertyBlock(ringProperties);
		ringProperties.SetColor(RingBaseColor, color);
		arrivalRing.SetPropertyBlock(ringProperties);
	}
}

}
