using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class PlayerController : MonoBehaviour
{
	private enum Phase
	{
		Ready,
		Pitching,
		Batted,
		Resolved,
		Trapped,
		Resolving,
		Windup
	}

	internal enum SwingTiming : byte
	{
		None,
		Early,
		OnTime,
		Late
	}

	[SerializeField]
	private Rigidbody ball;

	[SerializeField]
	private Transform mound;

	[SerializeField]
	private Rigidbody bat;

	[SerializeField]
	private Button pitchButton;

	[SerializeField]
	private Button swingButton;

	[SerializeField]
	private Button resetButton;

	[SerializeField]
	[Min(0.1f)]
	private float pitchSpeed = 24f;

	[SerializeField]
	[Min(0.1f)]
	private float minimumPitchSpeed = 12f;

	[SerializeField]
	private float readyAngle = 55f;

	[SerializeField]
	private float finishAngle = -75f;

	[SerializeField]
	[Min(0.02f)]
	private float swingDuration = 0.1f;

	[SerializeField]
	private CapsuleCollider[] outfieldDividers;

	[SerializeField]
	private PocketTrigger[] pockets;

	[SerializeField]
	private DemoHud hud;

	[SerializeField]
	private bool showRollingStatus = true;

	[SerializeField]
	private bool useLowerPocketBoundary;

	private int capturedPocketNumber;

	[SerializeField]
	private PocketTrigger strikeZoneReceiver;

	[SerializeField]
	private Renderer firstBatterBox;

	[SerializeField]
	private Renderer secondBatterBox;

	[SerializeField]
	[Min(0f)]
	private float releaseDelay = 0.5f;

	private float releaseAt;

	private PinballBall pinball;

	[SerializeField]
	private PitchInput pitchInput;

	private BatSwing batSwing;

	private BatImpactProfile batImpact;

	[Header("Bat timing forgiveness")]
	[SerializeField]
	private BatTimingAssist timingAssist = new BatTimingAssist();

	private PitchCurve pitchCurve;

	private GameController gameController;

	private Guid playId;

	private BatterPositionController preparation;

	private PlayResultDisplay resultDisplay;

	private VfxManager vfx;

	private float trapDecisionTime;

	private Phase phase;

	private bool swingUsed;
	private const float SwingBufferSeconds = .1f;
	private double swingDeadline;

	private int strikes;

	private int balls;

	private PlayResult? result;

	private float playElapsed;
	private float inactiveBallTime;

	private float stillElapsed;

	private const float GroundStallSeconds = 2f;

	private const float GroundStallSpeed = 0.1f;

	private const float GroundStallTravel = 0.05f;

	private SteelBallTrail ballTrail;

	private const float RollingTimeScale = 2f;
	private const float LongRollTimeScale = 4f;
	internal float RollSpeed { get; private set; } = RollingTimeScale;

	private const float SlowRollSeconds = 0.8f;

	private float slowRollElapsed;

	private float groundStallElapsed;

	private Vector3 groundStallOrigin;

	private bool sweetSpotContact;

	private bool contactedBat;

	private Vector3 previousPitchPosition;

	private float? plateCrossingX;

	public float MaximumPitchSpeed => pitchSpeed;
	internal float ReviewSpeed(float speed) => 100f+60f*(speed-minimumPitchSpeed)/Mathf.Max(.01f,pitchSpeed-minimumPitchSpeed);

	public float MinimumPitchSpeed => minimumPitchSpeed;

	public bool IsPitching => phase == Phase.Pitching;

	public bool IsPitchCommitted => phase == Phase.Windup;

	public Vector3 PitchOrigin => mound.position;

	public int AssistedHitCount => timingAssist.AssistedHitCount;

	public BatterPositionController Preparation => preparation;

	internal bool PreviewingRoulette { get; set; }
	internal bool EffectsPreview
	{
		get
		{
			if (PreviewingRoulette) return true;
			if (resultDisplay != null)
			{
				return resultDisplay.PreviewPanelActive;
			}
			return false;
		}
	}

	internal bool ReturningToPlay
	{
		get
		{
			if (resultDisplay != null)
			{
				return resultDisplay.IsReturningToPlay;
			}
			return false;
		}
	}

	private OutfieldResultLayout outfieldLayout;
	internal bool RollingSlots => outfieldLayout != null && outfieldLayout.Rolling;

	internal Rigidbody TrainingBall => ball;
	internal float ArrivalTime => ball.linearVelocity.z < -.1f ? (ball.position.z-bat.position.z)/-ball.linearVelocity.z : float.PositiveInfinity;
	public bool CanPitch
	{
		get
		{
			if (!RollingSlots && !EffectsPreview && !ReturningToPlay && IsReady && (preparation == null || preparation.IsPrepared))
			{
				if (!(gameController == null))
				{
					if (!gameController.IsTimeoutPending)
					{
						return !gameController.IsFinished;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	public float CurrentPitchCharge { get; private set; }

	public bool WasTimeoutPitch { get; private set; }

	public int PitchCurveDirection { get; private set; }

	public PitchAimController Aim => GetComponent<PitchAimController>();

	public bool UsesPitchAim
	{
		get
		{
			if (Aim != null)
			{
				return !AutomaticPitching;
			}
			return false;
		}
	}

	public PitchStamina Stamina => GetComponent<PitchStamina>();

	public bool IsSliderPitch
	{
		get
		{
			if (!UsesPitchAim)
			{
				return PitchCurveDirection != 0;
			}
			return Aim.Slider;
		}
	}

	public bool IsReady => phase == Phase.Ready;

	public bool AutomaticPitching { get; private set; }

	public bool CanChoosePitchCurve
	{
		get
		{
			if (IsReady)
			{
				return !RollingSlots && !AutomaticPitching;
			}
			return false;
		}
	}

	internal bool IsRollFastForward { get; private set; }

	public bool HasBatContact => contactedBat;

	public Vector3 BatContactPoint { get; private set; }

	internal bool StrongBatContact { get; private set; }

	public bool IsResolved => phase == Phase.Resolved;

	public PlayResult? LastResult => result;

	internal bool ResultFromFieldPocket { get; private set; }

	internal float PitchReviewX { get; private set; }

	internal bool HasPitchReviewLocation { get; private set; }

	internal bool PitchReviewIsFork { get; private set; }

	internal bool PitchReviewIsStrike { get; private set; }

	internal SwingTiming PitchReviewTiming { get; private set; }

	internal float PitchReviewSpeed { get; private set; }
    internal float Skill(int k) => outfieldLayout && outfieldLayout.Bonus ? outfieldLayout.Bonus.Boost(k) : 0;

	public float BallRadius => ball.GetComponent<SphereCollider>().bounds.extents.x;

	public event Action PlayReset;

	public event Action<bool> BatContact;

	public event Action<float> Pitched;

	public float PitchSpeedFor(float charge, bool mistake = false)
	{
		return Mathf.Lerp(minimumPitchSpeed, mistake ? minimumPitchSpeed : (IsSliderPitch ? Mathf.Max(minimumPitchSpeed, pitchSpeed * 0.7f) : pitchSpeed) * (1f+Skill(5)), Mathf.Clamp01(charge));
	}

	public void SetAutomaticPitching(bool value)
	{
		AutomaticPitching = value;
		pitchInput.Cancel();
		UpdateButtons();
		if (IsReady)
		{
			ShowReady();
		}
	}

	public bool TryAutomaticPitch(int direction, float charge)
	{
		if (!AutomaticPitching || !CanPitch)
		{
			return false;
		}
		PitchCurveDirection = Mathf.Clamp(direction, -1, 1);
		CommitPitch(Mathf.Clamp01(charge), timeout: false);
		return true;
	}

	public void TogglePitchCurve(int direction)
	{
		if (!NetworkGameSession.Route(GameNetworkAction.Curve, direction) && CanChoosePitchCurve)
		{
			int num = ((direction < 0) ? (-1) : ((direction > 0) ? 1 : 0));
			PitchCurveDirection = ((PitchCurveDirection != num) ? num : 0);
		}
	}

	public void BeginTrapFall(PinballBall entered)
	{
		if (!NetworkGameSession.IsRemote && !(entered != pinball) && IsPitching)
		{
			PitchReviewIsFork = true;
			RecordPlateCrossing();
			if (!HasPitchReviewLocation)
			{
				RecordReviewLocation(ball.position.x);
			}
			phase = Phase.Trapped;
			trapDecisionTime = 0.25f;
			pitchCurve.Stop();
			pinball.BeginTrapFall();
			UpdateButtons();
		}
	}

	internal Vector3 PreviewBatSwing()
	{
		batSwing.ResetSwing();
		batSwing.Swing(allowContact: false);
		Vector3 center;
		float halfWidth;
		return (TryGetStrikeZone(out center, out halfWidth) ? center : bat.position) + Vector3.up * 0.25f;
	}

	private void RecordReviewLocation(float x)
	{
		if (!HasPitchReviewLocation)
		{
			PitchReviewX = ((TryGetStrikeZone(out var center, out var halfWidth) && halfWidth > 0f) ? ((x - center.x) / halfWidth) : 0f);
			PitchReviewIsStrike = TryClassifyPitchX(x, out var strike) && strike;
			HasPitchReviewLocation = true;
		}
	}

	public bool TryGetStrikeZone(out Vector3 center, out float halfWidth)
	{
		center = Vector3.zero;
		halfWidth = 0f;
		if (strikeZoneReceiver == null)
		{
			return false;
		}
		center = new Vector3(strikeZoneReceiver.transform.position.x, mound.position.y, bat.position.z);
		halfWidth = strikeZoneReceiver.StrikeHalfWidth;
		if (firstBatterBox == null || secondBatterBox == null)
		{
			return true;
		}
		Bounds bounds = firstBatterBox.bounds;
		Bounds bounds2 = secondBatterBox.bounds;
		if (bounds.center.x > bounds2.center.x)
		{
			Bounds bounds3 = bounds2;
			Bounds bounds4 = bounds;
			bounds = bounds3;
			bounds2 = bounds4;
		}
		if (bounds2.min.x <= bounds.max.x)
		{
			return true;
		}
		center.x = (bounds.max.x + bounds2.min.x) * 0.5f;
		halfWidth = (bounds2.min.x - bounds.max.x) * 0.5f;
		return true;
	}

	internal bool TryClassifyPitchX(float ballCenterX, out bool strike)
	{
		strike = false;
		if (!TryGetStrikeZone(out var center, out var halfWidth))
		{
			return false;
		}
		strike = Mathf.Abs(ballCenterX - center.x) <= halfWidth + BallRadius;
		return true;
	}

	private void Awake()
	{
		outfieldLayout = GetComponent<OutfieldResultLayout>();
		gameController = GetComponent<GameController>();
		resultDisplay = GetComponent<PlayResultDisplay>();
		preparation = GetComponent<BatterPositionController>();
		if (ball == null || bat == null || mound == null)
		{
			Debug.LogError("Demo scene references are missing.", this);
			base.enabled = false;
			return;
		}
		pinball = ball.GetComponent<PinballBall>();
		if (pitchInput == null && pitchButton != null)
		{
			pitchInput = pitchButton.GetComponent<PitchInput>();
		}
		batSwing = bat.GetComponent<BatSwing>();
		if (pinball == null || pitchInput == null || batSwing == null || pockets == null || pockets.Length == 0)
		{
			Debug.LogError("Run Tools/FullCount/Prepare Demo to configure this scene.", this);
			base.enabled = false;
			return;
		}
		batSwing.Configure(readyAngle, finishAngle, swingDuration);
		batSwing.ConfigureContactLimits(ball.GetComponent<SphereCollider>());
		batImpact = bat.GetComponent<BatImpactProfile>();
		timingAssist.Configure(batSwing, batImpact, ball);
		pitchCurve = ball.GetComponent<PitchCurve>();
		if (pitchCurve == null)
		{
			pitchCurve = ball.gameObject.AddComponent<PitchCurve>();
		}
		pitchCurve.Configure(this);
		if (batImpact != null)
		{
			batImpact.ConfigurePrediction(preparation, pitchCurve);
		}
		pitchInput.Released += Pitch;
		pinball.Collided += OnBallCollision;
		pinball.Settled += OnBallSettled;
		if (swingButton != null)
		{
			swingButton.onClick.AddListener(Swing);
		}
		if (resetButton != null)
		{
			resetButton.onClick.AddListener(ResetPlay);
		}
		PocketTrigger[] array = pockets;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Entered += OnPocketEntered;
		}
		vfx = VfxManager.For(base.gameObject);
		vfx.PreparePockets(pockets);
		DemoAutoPitcher demoAutoPitcher = GetComponent<DemoAutoPitcher>();
		if (demoAutoPitcher == null)
		{
			demoAutoPitcher = base.gameObject.AddComponent<DemoAutoPitcher>();
		}
		demoAutoPitcher.Configure(this, pinball);
		if (Application.isEditor || !Application.isMobilePlatform)
		{
			DemoKeyboardInput demoKeyboardInput = GetComponent<DemoKeyboardInput>();
			if (demoKeyboardInput == null)
			{
				demoKeyboardInput = base.gameObject.AddComponent<DemoKeyboardInput>();
			}
			// Keep the touch controls available when testing a mobile target in the editor.
			if (Application.isMobilePlatform)
				demoKeyboardInput.Configure(this, pitchInput);
			else
				demoKeyboardInput.Configure(this, pitchInput, pitchButton, swingButton, resetButton);
		}
		ResetPlay();
	}

	private void FixedUpdate()
	{
		if (swingDeadline > 0) ConsumeSwingBuffer();
		if (releasingDivider && phase == Phase.Batted && !NetworkGameSession.IsRemote)
			FinishDividerRelease();
		if (!NetworkGameSession.IsRemote && phase == Phase.Pitching)
		{
			RecordPlateCrossing();
			if (TutorialSession.Miss)
			{
				if (!swingUsed && ArrivalTime < .31f) Swing();
			}
			else if (GameModeSelection.ComputerIsBatting && !PauseMenuUI.IsPaused)
			{
				UpdateComputerBatting();
			}
			if (phase == Phase.Pitching && timingAssist.TryApply())
			{
				RegisterBatContact(batImpact != null && batImpact.LastContactMatched);
			}
		}
	}

	private Vector3 crossedAt, incomingAtPlate;
    private double crossedTime, decisionAt;
    private PocketKind? pendingCall;

    internal void SwingFromSnapshot(float lead)
    {
        if (!IsPitching || crossedTime == 0)
        {
            Swing();
            return;
        }
        if (SwingBlocked || batSwing.IsSwinging || swingDeadline > 0) return;
        // A late packet may change an undecided pitch only. Never rewind a committed play.
        PerformSwing();
        timingAssist.Cancel();
        if (Time.unscaledTimeAsDouble-crossedTime > SwingHistory.MaxAge) return;
        PitchReviewTiming = lead > .075f ? SwingTiming.Early : lead < .005f ? SwingTiming.Late : SwingTiming.OnTime;
        if (timingAssist.TryHistorical(crossedAt,incomingAtPlate,lead))
            RegisterBatContact(batImpact.LastContactMatched);
    }

    private void RecordPlateCrossing()
	{
		if (!(strikeZoneReceiver == null) && !plateCrossingX.HasValue)
		{
			Vector3 position = ball.position;
			float z = bat.position.z;
			if (previousPitchPosition.z > z && position.z <= z)
			{
				float t = Mathf.InverseLerp(previousPitchPosition.z, position.z, z);
				crossedAt = Vector3.Lerp(previousPitchPosition, position, t);
                incomingAtPlate = ball.linearVelocity;
                crossedTime = Time.unscaledTimeAsDouble;
                plateCrossingX = crossedAt.x;
				RecordReviewLocation(plateCrossingX.Value);
			}
			else if (position.z <= z)
			{
				RecordReviewLocation(position.x);
			}
			previousPitchPosition = position;
		}
	}

	private void OnDisable() => swingDeadline = 0;

	private void Update()
	{
		if (swingDeadline > 0 && (SwingBlocked || phase != Phase.Pitching || Time.timeScale <= 0f))
			swingDeadline = 0;
		if (NetworkGameSession.IsRemote)
		{
			return;
		}
		if (pendingCall.HasValue && IsPitching && !PauseMenuUI.IsPaused)
        {
            if (Time.unscaledTimeAsDouble >= decisionAt || swingUsed) FinishPitchCall(pendingCall.Value);
            return;
        }
        if (IsRollFastForward && (phase != Phase.Batted || !pinball.IsLive || PauseMenuUI.IsPaused))
		{
			StopRollFastForward();
		}
		hud?.ShowCharge(pitchInput.Charge);
		if (phase == Phase.Windup)
		{
			if (Time.time >= releaseAt)
			{
				LaunchPitch(CurrentPitchCharge, WasTimeoutPitch);
			}
		}
		else if (phase == Phase.Trapped)
		{
			trapDecisionTime -= Time.deltaTime;
			if (trapDecisionTime <= 0f)
			{
				result = ResolveResult(PocketKind.Ball, contacted: false);
				phase = Phase.Resolved;
				batSwing.Stop();
				ShowResult(rolling: false);
				UpdateButtons();
			}
		}
		else
		{
			if (!pinball.IsLive)
			{
				if (PauseMenuUI.IsPaused || NetworkGameSession.IsActive || !gameController) return;
				bool lostBall = phase == Phase.Pitching || phase == Phase.Batted;
				bool lostWheel = phase == Phase.Resolving && !gameController.HasLiveRoulette;
				if (!lostBall && !lostWheel) return;
				inactiveBallTime += Time.deltaTime;
				if (inactiveBallTime < .5f) return;
				inactiveBallTime = 0f;
				if (lostWheel && gameController.TryFinishInterruptedOut(playId, out var resolved))
				{
					CompleteRoulette(resolved);
					return;
				}
				// Let the display handle a no-decision replay without changing the count.
				gameController.CancelPlay(playId);
				phase = Phase.Resolved;
				result = null;
				batSwing.Stop();
				UpdateButtons();
				return;
			}
			inactiveBallTime = 0f;
			playElapsed += Time.deltaTime;
			stillElapsed = ((ball.linearVelocity.sqrMagnitude < 0.0064f && ball.angularVelocity.sqrMagnitude < 1f) ? (stillElapsed + Time.deltaTime) : 0f);
			if (phase == Phase.Batted)
			{
				PocketTrigger pocketTrigger = FindRestingPocket();
				UpdateRollFastForward(pocketTrigger);
				if (useLowerPocketBoundary && pocketTrigger != null && IsPocketCaptured(pocketTrigger))
				{
					ResolveRestingHit(pocketTrigger);
					return;
				}
				pinball.SetPocketResistance(pocketTrigger != null);
				if (pocketTrigger == null && ball.linearVelocity.sqrMagnitude < GroundStallSpeed * GroundStallSpeed)
				{
					if (groundStallElapsed == 0f || (ball.position - groundStallOrigin).sqrMagnitude >= GroundStallTravel * GroundStallTravel)
					{
						groundStallOrigin = ball.position;
						groundStallElapsed = 0f;
					}
					groundStallElapsed += Time.deltaTime;
					if (groundStallElapsed >= 0.35f && playElapsed < 44f && TryReleaseDividerStall(pinball.Sphere.bounds.extents.x))
					{
						groundStallElapsed = stillElapsed = 0f;
						return;
					}
					if (groundStallElapsed >= GroundStallSeconds)
					{
						ResolveRestingHit(null);
						return;
					}
				}
				else
				{
					groundStallElapsed = 0f;
				}
				if (pocketTrigger != null && stillElapsed >= 1.2f)
				{
					ResolveRestingHit((!useLowerPocketBoundary || pocketTrigger.IsOutfieldPocket) ? pocketTrigger : null);
				}
				// Give a ball already dropping through the lip time to clear the capture plane.
				else if (ball.position.y < -5f || playElapsed > 47f ||
					(playElapsed > 45f && pinball.CollisionCenter.y >= -0.01f))
				{
					ResolveRestingHit((pocketTrigger != null && pocketTrigger.IsOutfieldPocket) ? pocketTrigger : null);
				}
			}
			else
			{
				if (!(ball.position.y < -5f) && (!(stillElapsed > 2f) || pinball.IsRearPitchRunout) && !(playElapsed > 45f))
				{
					return;
				}
				if (phase == Phase.Resolved)
				{
					pinball.Stop();
					return;
				}
				if (phase == Phase.Pitching)
				{
					RecordReviewLocation(ball.position.x);
				}
				phase = Phase.Resolved;
				if (gameController != null)
				{
					gameController.CancelPlay(playId);
				}
				pinball.Stop();
				batSwing.Stop();
				hud?.Show((stillElapsed > 2f) ? "BALL STOPPED - RESET" : "BALL LOST - RESET");
				UpdateButtons();
			}
		}
	}

	private void OnDestroy()
	{
		StopRollFastForward();
		if (pitchInput != null)
		{
			pitchInput.Released -= Pitch;
		}
		if (pinball != null)
		{
			pinball.Collided -= OnBallCollision;
		}
		if (pinball != null)
		{
			pinball.Settled -= OnBallSettled;
		}
		if (swingButton != null)
		{
			swingButton.onClick.RemoveListener(Swing);
		}
		if (resetButton != null)
		{
			resetButton.onClick.RemoveListener(ResetPlay);
		}
		if (pockets == null)
		{
			return;
		}
		PocketTrigger[] array = pockets;
		foreach (PocketTrigger pocketTrigger in array)
		{
			if (pocketTrigger != null)
			{
				pocketTrigger.Entered -= OnPocketEntered;
			}
		}
	}

	private void Pitch(float rawCharge)
	{
		if (CanPitch)
		{
			CommitPitch(Mathf.Clamp01(rawCharge), timeout: false);
		}
	}

	public bool TryTimeoutPitch()
	{
		if (RollingSlots || EffectsPreview || ReturningToPlay || !IsReady || preparation == null || !preparation.IsPrepared)
		{
			return false;
		}
		Aim?.Center();
		PitchCurveDirection = 0;
		CommitPitch(0f, timeout: true);
		return true;
	}

	private void CommitPitch(float charge, bool timeout)
	{
		if (timeout)
		{
			GetComponent<PitchTrapdoor>()?.LockForMistake();
		}
		if (UsesPitchAim)
		{
			PitchCurveDirection = (Aim.Slider ? ((Aim.Course < 0f) ? (-1) : ((Aim.Course > 0f) ? 1 : 0)) : 0);
		}
		CurrentPitchCharge = Mathf.Clamp01(charge);
		WasTimeoutPitch = timeout;
		phase = Phase.Windup;
		releaseAt = Time.time + releaseDelay;
		pitchInput.Cancel();
		UpdateButtons();
	}

	private void LaunchPitch(float charge, bool timeout)
	{
		if (phase == Phase.Windup)
		{
			CurrentPitchCharge = Mathf.Clamp01(charge);
			WasTimeoutPitch = timeout;
			phase = Phase.Pitching;
            crossedTime = 0;
            pendingCall = null;
			plateCrossingX = null;
			previousPitchPosition = ball.position;
			swingUsed = batSwing.IsStriking;
			PitchReviewX = 0f;
			HasPitchReviewLocation = false;
			PitchReviewIsFork = false;
			if (swingUsed && PitchReviewTiming == SwingTiming.None)
			{
				PitchReviewTiming = SwingTiming.Early;
			}
			batSwing.SetContactEnabled(value: true);
			if (gameController != null)
			{
				playId = gameController.BeginPlay();
			}
			float num = PitchSpeedFor(charge, timeout);
            PitchReviewSpeed = ReviewSpeed(num);
			var preview = GetComponent<PitchPreviewUI>();
			float z = bat.position.z;
			float x = UsesPitchAim ? Aim.TargetX(pitchCurve, z) :
				pitchCurve.EstimateArrival(mound.position, z, z, PitchCurveDirection, CurrentPitchCharge).x;
			if (AutomaticPitching && !timeout && SoloOpponent.Active && TryGetComponent<DemoAutoPitcher>(out var auto) && auto.Running)
                x = auto.PlannedX ?? x;
            bool slider = !TutorialSession.First && (UsesPitchAim ? Aim.Slider : PitchCurveDirection != 0);
			var trap = GetComponent<PitchTrapdoor>();
			if (preview) x = preview.ResolvePitch(x, Skill(7), timeout || (trap && trap.IsAcceptingBall));
			var target = new Vector3(x, mound.position.y, z);
			pinball.Launch((slider ? Vector3.back : (target - mound.position).normalized) * num);
			pitchCurve.BeginAimed(mound.position, target, num, slider);
            soloAtBat = SoloOpponent.Active && GameModeSelection.ComputerIsBatting;
            if (soloAtBat)
            {
                // The guess has already been committed. Save this release for the next pitch only.
                if (TryGetStrikeZone(out var zone, out float width))
                {
                    previousCourse = lastCourse;
                    lastCourse = Mathf.Abs(x - zone.x) < width * .5f ? 1 : x < zone.x ? 0 : 2;
                }
                swingRoll = UnityEngine.Random.value;
                decisionMade = false;
                swingLead = UnityEngine.Random.Range(.045f, .096f);
            }
			hud?.Show("SWING!");
			UpdateButtons();
			this.Pitched?.Invoke(num);
		}
	}

	private Guid readingMatch;
    private int previousCourse = -1, lastCourse = -1;
    private bool soloAtBat, decisionMade, offer;
    private float swingRoll, swingLead;

    internal int GuessComputerLane()
    {
        if (readingMatch != Managers.GameState.MatchId)
        {
            readingMatch = Managers.GameState.MatchId;
            previousCourse = lastCourse = -1;
        }
        if (lastCourse >= 0 && previousCourse == lastCourse && UnityEngine.Random.value < .48f)
            return lastCourse;
        return UnityEngine.Random.Range(0, 3);
    }

    private void UpdateComputerBatting()
	{
		Vector3 linearVelocity = ball.linearVelocity;
		if (linearVelocity.z >= -0.5f || ball.isKinematic)
		{
			return;
		}
		float num = (ball.position.z - bat.position.z) / (0f - linearVelocity.z);
		if (num < 0f - Time.fixedDeltaTime || num > 0.11f)
		{
			return;
		}
		Vector3 vector = ball.position + linearVelocity * Mathf.Max(0f, num);
		if (soloAtBat)
        {
            if (num > swingLead) return;
            if (!decisionMade)
            {
                if (!TryGetStrikeZone(out var zone, out float half)) return;
                float distance = Mathf.Abs(vector.x - zone.x) - half - BallRadius;
                var state = gameController.State;
                offer = SoloOpponent.SwingAt(distance <= 0, distance <= .18f, state.Balls, state.Strikes, swingRoll);
                decisionMade = true;
            }
            if (!offer) return;
        }
        else if (!TryClassifyPitchX(vector.x, out var strike) || !strike)
		{
			return;
		}
		if (!swingUsed)
		{
			Swing();
		}
		if (!(num > Time.fixedDeltaTime) && batSwing.CanHitBall && !(batImpact == null))
		{
			float y = ball.GetComponent<SphereCollider>().bounds.extents.y;
			float num2 = batImpact.Length * Mathf.Abs(bat.transform.lossyScale.x);
			if (!(vector.x < bat.position.x) && !(vector.x > bat.position.x + num2 + y) && !(Mathf.Abs(vector.y - bat.position.y) > y + 0.1f))
			{
				Vector3 normalized = new Vector3((Mathf.Clamp((vector.x - bat.position.x) / Mathf.Max(0.01f, num2), 0f, 1f) - 0.5f) * 0.7f, 0f, 1f).normalized;
				batImpact.ApplyAssisted(ball, linearVelocity, normalized * linearVelocity.magnitude, y);
				RegisterBatContact(batImpact.LastContactMatched);
			}
		}
	}

	private bool SwingBlocked => PauseMenuUI.IsPaused || (NetworkGameSession.IsActive && NetworkGameSession.Instance.MatchPaused)
		|| swingUsed || RollingSlots || EffectsPreview || ReturningToPlay || (gameController && gameController.IsFinished);

	public void Swing()
	{
		if (SwingBlocked || swingDeadline > 0 || batSwing.IsSwinging) return;
		if (phase != Phase.Ready && phase != Phase.Windup && phase != Phase.Pitching && phase != Phase.Trapped) return;
		if (!TutorialSession.AllowSwing() || NetworkGameSession.Route(GameNetworkAction.Swing)) return;

		// Queue only a marginally early human press, on the machine simulating the pitch.
		if (phase == Phase.Pitching && !GameModeSelection.ComputerIsBatting &&
			ShouldBufferSwing(ArrivalTime, batSwing.Duration))
		{
			swingDeadline = Time.unscaledTimeAsDouble + SwingBufferSeconds;
			return;
		}
		PerformSwing();
	}

	internal static bool ShouldBufferSwing(float lead, float duration) =>
		lead > duration && lead <= duration + SwingBufferSeconds;

	private void ConsumeSwingBuffer()
	{
		if (phase != Phase.Pitching || SwingBlocked || batSwing.IsSwinging || NetworkGameSession.IsRemote)
		{
			swingDeadline = 0;
			return;
		}
		if (Time.unscaledTimeAsDouble < swingDeadline && ArrivalTime > batSwing.Duration) return;
		swingDeadline = 0;
		PerformSwing();
	}

	private void PerformSwing()
	{
		if (phase == Phase.Ready || phase == Phase.Windup)
		{
			PitchReviewTiming = SwingTiming.Early;
		}
		else if (phase == Phase.Pitching || phase == Phase.Trapped)
		{
			swingUsed = true;
			float num = ((phase == Phase.Trapped || ball.linearVelocity.z >= -0.5f) ? 0f : ((ball.position.z - bat.position.z) / (0f - ball.linearVelocity.z)));
			PitchReviewTiming = ((num > 0.075f) ? SwingTiming.Early : ((num < 0.005f) ? SwingTiming.Late : SwingTiming.OnTime));
		}
		batSwing.Swing(phase == Phase.Pitching);
		MatchAudio.Swing();
		if (phase == Phase.Pitching)
		{
			timingAssist.BeginSwing();
		}
		UpdateButtons();
	}

	private void OnBallCollision(Collision collision)
	{
		if (phase == Phase.Pitching && swingUsed && batSwing.IsStriking && batSwing.Owns(collision.collider) && batSwing.IsContactAllowed(ball.position, ball.GetComponent<SphereCollider>().bounds.extents.y))
		{
			BatImpactProfile component = bat.GetComponent<BatImpactProfile>();
			RegisterBatContact(component != null && component.LastContactMatched);
		}
	}

	private void RegisterBatContact(bool sweetSpot)
	{
		pendingCall = null;
        timingAssist.Cancel();
		phase = Phase.Batted;
		batSwing.LockBallContact();
		contactedBat = true;
		sweetSpot &= PitchReviewTiming == SwingTiming.OnTime;
        sweetSpotContact = sweetSpot;
		StrongBatContact = false;
        if (sweetSpot && outfieldLayout) outfieldLayout.Bonus?.OnPerfect();
		BatContactPoint = ball.position;
		if (!plateCrossingX.HasValue)
		{
			RecordReviewLocation(BatContactPoint.x);
		}
		if (sweetSpot || PitchReviewTiming == SwingTiming.None)
		{
			PitchReviewTiming = SwingTiming.OnTime;
		}
		pitchCurve.Stop();
		hud?.Show("BALL IN PLAY");
		this.BatContact?.Invoke(sweetSpot);
		UpdateButtons();
	}

	private void OnPocketEntered(PocketTrigger pocket, PinballBall enteredBall)
	{
		if (NetworkGameSession.IsRemote || enteredBall != pinball || phase != Phase.Pitching)
		{
			return;
		}
		PocketKind pocketKind = pocket.KindFor(enteredBall);
		if (pocketKind != PocketKind.Strike && pocketKind != PocketKind.Ball)
		{
			return;
		}
		if (pocket == strikeZoneReceiver)
		{
			RecordPlateCrossing();
			if (plateCrossingX.HasValue && TryClassifyPitchX(plateCrossingX.Value, out var strike))
			{
				pocketKind = (strike ? PocketKind.Strike : PocketKind.Ball);
			}
		}
		if (NetworkGameSession.IsActive && !NetworkGameSession.LocalIsBatter && !swingUsed && !pendingCall.HasValue)
        {
            // Allow the guest's last visible swing to arrive before the strike/ball is final.
            decisionAt = (crossedTime > 0 ? crossedTime : Time.unscaledTimeAsDouble) + SwingHistory.MaxAge;
            if (Time.unscaledTimeAsDouble < decisionAt) { pendingCall = pocketKind; return; }
        }
        if (!pendingCall.HasValue) FinishPitchCall(pocketKind);
    }

    private void FinishPitchCall(PocketKind pocketKind)
    {
        pendingCall = null;
        result = ResolveResult(pocketKind, contactedBat);
		phase = Phase.Resolved;
		pinball.BeginRearPitchRunout();
		batSwing.Stop();
		ShowResult(rolling: false);
		UpdateButtons();
	}

	private void CompleteRoulette(PlayResult resolved)
	{
		result = resolved;
		phase = Phase.Resolved;
		GameState state = gameController.State;
		strikes = state.Strikes;
		balls = state.Balls;
		ShowResult(rolling: false);
		UpdateButtons();
	}

	private CapsuleCollider releasingDivider;
	private float releaseSide, releaseDeadline;

	// A forward impulse against the nose triggers PinballBall's normal rebound.
	// Roll laterally first and turn into the opening once the sphere clears the capsule.
	private void FinishDividerRelease()
	{
		var divider = releasingDivider;
		var frame = divider.transform;
		float radius = pinball.Sphere.bounds.extents.x;
		if (ball.isKinematic || ball.position.y < 0f || Time.fixedTime >= releaseDeadline)
		{
			releasingDivider = null;
			return;
		}
		float offset = frame.InverseTransformPoint(ball.position).x - divider.center.x;
		if (offset * releaseSide < divider.radius + radius + .05f) return;
		releasingDivider = null;
		Vector3 velocity = frame.right * (releaseSide * .65f) + frame.forward * 1.55f;
		ball.linearVelocity = velocity;
		ball.angularVelocity = Vector3.Cross(Vector3.up, velocity) / radius;
	}

	// Only the eight shared dividers are linked. Keep the foul lines and live rebounds untouched.
	private bool TryReleaseDividerStall(float radius)
	{
		if (outfieldDividers == null || radius <= 0f || ball.isKinematic)
			return false;

		foreach (var divider in outfieldDividers)
		{
			if (!divider || !divider.enabled || !divider.gameObject.activeInHierarchy)
				continue;

			Vector3 center = ball.position;
			// Include the small flat lip in front of each shared divider.
			float reach = 2.5f * radius;
			if ((divider.ClosestPoint(center) - center).sqrMagnitude > reach * reach)
				continue;

			// Roll around the rounded nose into the adjacent opening. The pocket still decides the result.
			Transform frame = divider.transform;
			Vector3 local = frame.InverseTransformPoint(center) - divider.center;
			float side = Mathf.Abs(local.x) > 0.001f ? Mathf.Sign(local.x) : -Mathf.Sign(center.x);
			Vector3 velocity = frame.right * (side * 1.35f);
			if (local.z < -divider.height * 0.5f + divider.radius)
			{
				releasingDivider = divider;
				releaseSide = side;
				releaseDeadline = Time.fixedTime + .6f;
			}
			ball.linearVelocity = velocity;
			ball.angularVelocity = Vector3.Cross(Vector3.up, velocity) / radius;
			return true;
		}
		return false;
	}

	private PocketTrigger FindRestingPocket()
	{
		Vector3 collisionCenter = pinball.CollisionCenter;
		if (collisionCenter.y >= -0.01f)
		{
			return null;
		}
		PocketTrigger pocketTrigger = null;
		float num = float.PositiveInfinity;
		PocketTrigger pocketTrigger2 = null;
		float num2 = pinball.Sphere.bounds.extents.x * 0.6f;
		float num3 = num2 * num2;
		PocketTrigger[] array = pockets;
		foreach (PocketTrigger pocketTrigger3 in array)
		{
			if (pocketTrigger3.Kind == PocketKind.Strike || pocketTrigger3.Kind == PocketKind.Ball)
			{
				continue;
			}
			float num4 = pocketTrigger3.HorizontalDistanceSquared(collisionCenter, pocketTrigger3.IsOutfieldPocket ? num3 : 1E-06f);
			if (num4 >= 1E-06f)
			{
				if (pocketTrigger3.IsOutfieldPocket && collisionCenter.y <= pocketTrigger3.Volume.bounds.max.y && num4 < num3)
				{
					pocketTrigger2 = pocketTrigger3;
					num3 = num4;
				}
				continue;
			}
			Vector3 vector = pocketTrigger3.Volume.bounds.center - collisionCenter;
			float num5 = vector.x * vector.x + vector.z * vector.z;
			if (num5 < num)
			{
				num = num5;
				pocketTrigger = pocketTrigger3;
			}
		}
		return pocketTrigger ?? pocketTrigger2;
	}

	private bool IsPocketCaptured(PocketTrigger pocket)
	{
		if (!pocket.HasFullyEntered(pinball))
		{
			if (pocket.IsOutfieldPocket)
			{
				return pinball.Sphere.bounds.max.y <= pocket.Volume.bounds.max.y;
			}
			return false;
		}
		return true;
	}

	private void UpdateRollFastForward(PocketTrigger pocket)
	{
		if ((object)ballTrail == null)
		{
			ballTrail = ball.GetComponent<SteelBallTrail>();
		}
		float num = ((ballTrail != null) ? Mathf.Min(1.2f, ballTrail.MinimumSpeed * 0.5f) : 1.2f);
		if (!(pocket == null) || PauseMenuUI.IsPaused || !(Time.timeScale >= 1f) || !(Mathf.Abs(pinball.CollisionCenter.y - pinball.Sphere.bounds.extents.y) < 0.12f) || !(ball.linearVelocity.sqrMagnitude < num * num))
		{
			StopRollFastForward();
		}
		else if (IsRollFastForward)
		{
			if (!NetworkGameSession.IsActive && playElapsed >= 8f && Mathf.Approximately(Time.timeScale, RollingTimeScale))
				Time.timeScale = RollSpeed = LongRollTimeScale;
		}
		else
		{
			slowRollElapsed += Time.unscaledDeltaTime;
			if (slowRollElapsed >= SlowRollSeconds && Mathf.Approximately(Time.timeScale, 1f))
			{
				Time.timeScale = RollSpeed = RollingTimeScale;
				IsRollFastForward = true;
			}
		}
	}

	private void StopRollFastForward()
	{
		slowRollElapsed = 0f;
		if (!IsRollFastForward)
		{
			return;
		}
		IsRollFastForward = false;
		if (!NetworkGameSession.IsRemote)
		{
			if (Mathf.Approximately(Time.timeScale, RollSpeed))
			{
				Time.timeScale = 1f;
			}
			else if (PauseMenuUI.IsPaused && Time.timeScale == 0f)
			{
				UnityEngine.Object.FindFirstObjectByType<PauseMenuUI>()?.RestoreDeferredTimeScale(RollSpeed, 1f);
			}
		}
	}

	private void ResolveRestingHit(PocketTrigger pocket)
	{
		releasingDivider = null;
		ResultFromFieldPocket = pocket != null;
		if (gameController) gameController.SetFielder(pocket);
		StopRollFastForward();
		if (useLowerPocketBoundary && pocket != null)
		{
			capturedPocketNumber = Array.IndexOf(pockets, pocket) + 1;
			vfx?.PlayPocketCapture(pocket);
		}
		pinball.Stop();
		batSwing.Stop();
		if (pocket != null && pocket.Kind == PocketKind.Out && gameController != null)
		{
			phase = Phase.Resolving;
			if (gameController.TryBeginDoublePlay(playId, pocket, CompleteRoulette) || gameController.TryBeginSacrificeFly(playId, pocket, CompleteRoulette))
			{
				UpdateButtons();
				return;
			}
		}
		result = ResolveResult((pocket != null) ? pocket.Kind : PocketKind.Foul, contacted: true);
		phase = Phase.Resolved;
		ShowResult(rolling: false);
		UpdateButtons();
	}

	private void OnBallSettled()
	{
		if (phase == Phase.Resolved && result.HasValue)
		{
			ShowResult(rolling: false);
		}
	}

	private PlayResult ResolveResult(PocketKind kind, bool contacted)
	{
		RecordReviewLocation(ball.position.x);
		if (gameController == null)
		{
			return PlayRules.Judge(kind, contacted, swingUsed, ref strikes, ref balls);
		}
		PlayResult num = gameController.ResolvePlay(playId, kind, contacted, swingUsed);
		GameState state = gameController.State;
		strikes = state.Strikes;
		balls = state.Balls;
		return num;
	}

	private void ShowResult(bool rolling)
	{
		hud?.Show(PlayResultDisplay.Caption(result.Value).Replace('\n', ' ') + "   S " + strikes + " / B " + balls + ((rolling && showRollingStatus) ? "   - 굴러가는 중…" : "   - 다음 투구 대기"));
	}

	public void ResetPlay()
	{
        pendingCall = null;
        crossedTime = 0;
		swingDeadline = 0;
		releasingDivider = null;
		if (NetworkGameSession.IsRemote)
		{
			return;
		}
		StopRollFastForward();
		if (!(gameController != null) || !gameController.IsFinished)
		{
			timingAssist.Cancel();
			if (gameController != null)
			{
				gameController.CancelPlay(playId);
			}
			phase = Phase.Ready;
			capturedPocketNumber = 0;
			vfx?.ResetPocketCapture();
			WasTimeoutPitch = false;
			releaseAt = 0f;
			ResetPitchSelection();
			swingUsed = false;
			PitchReviewX = 0f;
			HasPitchReviewLocation = false;
			PitchReviewIsFork = false;
			PitchReviewTiming = SwingTiming.None;
			contactedBat = false;
			sweetSpotContact = false;
			StrongBatContact = false;
			BatContactPoint = Vector3.zero;
			inactiveBallTime = playElapsed = stillElapsed = groundStallElapsed = 0f;
			if (gameController == null)
			{
				strikes = (balls = 0);
			}
			else
			{
				strikes = gameController.State.Strikes;
				balls = gameController.State.Balls;
			}
			result = null;
			ResultFromFieldPocket = false;
			pitchCurve.Stop();
			pitchInput.Cancel();
			pinball.Place(mound);
			batSwing.ResetSwing();
			batSwing.ResetBallContact();
			ShowReady();
			UpdateButtons();
			Managers.GameState.RevealState();
			this.PlayReset?.Invoke();
		}
	}

	private void UpdateButtons()
	{
		pitchInput.Available = CanPitch && !AutomaticPitching;
		if (pitchButton != null)
		{
			pitchButton.interactable = pitchInput.Available;
		}
		if (swingButton != null)
		{
			swingButton.interactable = true;
		}
	}

	internal void ResetPitchSelection()
	{
		Aim?.Center();
		PitchCurveDirection = 0;
		CurrentPitchCharge = 0f;
	}

	private void ShowReady()
	{
		hud?.Show(preparation != null && preparation.RequiresReadyInput && !preparation.IsPrepared
			? "타격 위치를 선택해 주세요" : (AutomaticPitching ? "타격 준비" : "투구 준비"));
	}

	public void RefreshPreparation()
	{
		ShowReady();
		UpdateButtons();
	}

	public void CaptureNetwork(ref GameFrameMessage frame)
	{
		frame.phase = (byte)phase;
		frame.rollFastForward = IsRollFastForward;
		frame.contacted = contactedBat;
		frame.sweetSpotContact = sweetSpotContact;
		frame.strongBatContact = StrongBatContact;
		frame.batContactPoint = BatContactPoint;
		frame.capturedPocketNumber = capturedPocketNumber;
		frame.charge = CurrentPitchCharge;
		frame.reviewSpeed = PitchReviewSpeed;
        frame.pitchReviewX = PitchReviewX;
		frame.hasPitchReviewLocation = HasPitchReviewLocation;
		frame.pitchReviewIsFork = PitchReviewIsFork;
		frame.pitchReviewIsStrike = PitchReviewIsStrike;
		frame.pitchReviewTiming = (byte)PitchReviewTiming;
		frame.timeout = WasTimeoutPitch;
		frame.direction = PitchCurveDirection;
		frame.result = (int)(result.HasValue ? result.Value : ((PlayResult)(-1)));
		frame.resultFromFieldPocket = ResultFromFieldPocket;
		frame.pitchCourse = ((Aim != null) ? Aim.Course : 0f);
		frame.slider = Aim != null && Aim.Slider;
		frame.stamina = ((Stamina != null) ? Stamina.Remaining : 1f);
	}

	public void ApplyNetwork(GameFrameMessage frame, bool newPlay)
	{
		bool num = contactedBat;
		if (newPlay)
		{
			vfx?.ResetPocketCapture();
		}
		Phase phase = this.phase;
		this.phase = (Phase)frame.phase;
		IsRollFastForward = frame.rollFastForward;
		contactedBat = frame.contacted;
		sweetSpotContact = frame.sweetSpotContact;
		StrongBatContact = frame.strongBatContact;
		BatContactPoint = frame.batContactPoint;
		if (frame.capturedPocketNumber > 0 && frame.capturedPocketNumber <= pockets.Length && (newPlay || frame.capturedPocketNumber != capturedPocketNumber))
		{
			vfx?.PlayPocketCapture(pockets[frame.capturedPocketNumber - 1]);
		}
		capturedPocketNumber = frame.capturedPocketNumber;
		CurrentPitchCharge = frame.charge;
		PitchReviewSpeed = frame.reviewSpeed;
        PitchReviewX = frame.pitchReviewX;
		HasPitchReviewLocation = frame.hasPitchReviewLocation;
		PitchReviewIsFork = frame.pitchReviewIsFork;
		PitchReviewIsStrike = frame.pitchReviewIsStrike;
		PitchReviewTiming = (SwingTiming)frame.pitchReviewTiming;
		WasTimeoutPitch = frame.timeout;
		PitchCurveDirection = frame.direction;
		Aim?.ApplyNetwork(frame.pitchCourse, frame.slider);
		Stamina?.ApplyNetwork(frame.stamina);
		result = ((frame.result >= 0) ? new PlayResult?((PlayResult)frame.result) : ((PlayResult?)null));
		ResultFromFieldPocket = frame.resultFromFieldPocket;
		if (newPlay)
		{
			Managers.GameState.RevealState();
			this.PlayReset?.Invoke();
		}
		if (this.phase == Phase.Pitching && phase != Phase.Pitching)
		{
			this.Pitched?.Invoke(PitchSpeedFor(CurrentPitchCharge, WasTimeoutPitch));
		}
		if ((!num || newPlay) && contactedBat)
		{
			this.BatContact?.Invoke(sweetSpotContact);
		}
	}
}

}
