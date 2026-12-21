using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

[DefaultExecutionOrder(-20)]
public sealed class NetworkGameView : MonoBehaviour
{
	private PinballBall ball;

	private Rigidbody ballBody;

	private Rigidbody batBody;

	private OutfieldResultLayout layout;

	private PitchPreviewUI preview;

	private PlayResultDisplay result;

	private DoublePlayRoulette roulette;

	private PitchMistakeIndicator mistake;

	private CanvasGroup hitterGroup;

	private Text roleLabel;

	private bool hasFrame;

	private GameFrameMessage previous;

	private GameFrameMessage current;

	private float receivedAt;

	private NetworkGameSession session;

	public PlayerController Flow { get; private set; }

	public PitchInput Pitch { get; private set; }

	public PitchTrapdoor Trap { get; private set; }

	internal bool IsReturningToPlay => result.IsReturningToPlay;

	public void Bind(NetworkGameSession owner, PlayerController flow)
	{
		session = owner;
		Flow = flow;
		Pitch = flow.GetComponent<PitchInput>();
		Trap = flow.GetComponent<PitchTrapdoor>();
		ball = Object.FindFirstObjectByType<PinballBall>();
		ballBody = ball.GetComponent<Rigidbody>();
		BatSwing batSwing = Object.FindFirstObjectByType<BatSwing>();
		batBody = batSwing.GetComponent<Rigidbody>();
		layout = flow.GetComponent<OutfieldResultLayout>();
		preview = flow.GetComponent<PitchPreviewUI>();
		result = flow.GetComponent<PlayResultDisplay>();
		roulette = flow.GetComponent<DoublePlayRoulette>();
		mistake = Object.FindFirstObjectByType<PitchMistakeIndicator>();
		HitterUIController hitterUIController = Object.FindFirstObjectByType<HitterUIController>();
		hitterGroup = hitterUIController.GetComponent<CanvasGroup>();
		if (hitterGroup == null)
		{
			hitterGroup = hitterUIController.gameObject.AddComponent<CanvasGroup>();
		}
		roleLabel = GameObject.Find("Network_Role_Text")?.GetComponent<Text>();
		flow.GetComponent<DemoAutoPitcher>().StopPractice();
		flow.SetAutomaticPitching(value: false);
		if (NetworkGameSession.IsRemote)
		{
			ball.Stop();
			ball.enabled = false;
			ballBody.isKinematic = true;
			ballBody.detectCollisions = false;
			ballBody.interpolation = RigidbodyInterpolation.None;
			batBody.interpolation = RigidbodyInterpolation.None;
			ball.GetComponent<PitchCurve>().enabled = false;
			batSwing.enabled = false;
			batSwing.SetContactEnabled(value: false);
			batBody.detectCollisions = false;
			Pitch.enabled = false;
			Trap.enabled = false;
			flow.GetComponent<GameController>().enabled = false;
			flow.GetComponent<GameModeController>().enabled = false;
			flow.GetComponent<DemoAutoPitcher>().enabled = false;
			preview.enabled = false;
			result.enabled = false;
			roulette.enabled = false;
		}
	}

	private void Start()
	{
		if (session == null)
		{
			GameObject gameObject = GameObject.Find("Network_Role_Text");
			if (gameObject != null)
			{
				gameObject.SetActive(value: false);
			}
		}
	}

	public GameFrameMessage Capture(uint sequence, uint play)
	{
		GameState state = Managers.GameState.State;
		GameFrameMessage frame = new GameFrameMessage
		{
			sequence = sequence,
			play = play,
			ballPosition = ballBody.position,
			ballRotation = ballBody.rotation,
			batRotation = batBody.rotation,
			trapRotation = Trap.NetworkRotation,
			live = ball.IsLive,
			settling = ball.IsSettling,
			settled = ball.HasSettled,
			prepared = Flow.Preparation.IsPrepared,
			revealed = Flow.Preparation.IsPositionRevealed,
			prediction = Flow.Preparation.PredictionIndex,
			charging = Pitch.IsCharging,
			mistake = (mistake != null && mistake.IsVisible),
			resultVisible = result.IsShowing,
			resultLogoElapsed = result.NetworkLogoElapsed,
			extraBases = state.ExtraBases,
			advancedRunnerBases = state.AdvancedRunnerBases,
			awayRunsOnPlay = state.AwayRunsOnPlay,
			homeRunsOnPlay = state.HomeRunsOnPlay,
			halfInningRunnerBases = state.HalfInningRunnerBases,
			halfInningChangeVisible = result.IsShowingHalfInningChange,
			inning = state.Inning,
			isTop = state.IsTop,
			balls = state.Balls,
			strikes = state.Strikes,
			outs = state.Outs,
			gameFinished = state.IsFinished,
			endedByMercyRule = state.EndedByMercyRule,
			startingInning = state.StartingInning,
			finalInning = state.FinalInning,
			first = state.FirstBase,
			second = state.SecondBase,
			third = state.ThirdBase,
			awayScore = state.AwayScore,
			homeScore = state.HomeScore,
			awayHits = state.AwayHits,
			homeHits = state.HomeHits,
			inningRuns = state.InningRuns,
			completedPlays = state.CompletedPlays,
			completedBatters = state.CompletedBatters,
			homeCompletedBatters = state.HomeCompletedBatters,
			awayCompletedBatters = state.AwayCompletedBatters,
			homeAtBats = state.HomeAtBats,
			awayAtBats = state.AwayAtBats,
			homePitchingOuts = state.HomePitchingOuts,
			awayPitchingOuts = state.AwayPitchingOuts,
			stateResult = (int)(state.LastResult.HasValue ? state.LastResult.Value : ((PlayResult)(-1))),
			plateSkills = layout.Bonus?.Packet,
            outfield = layout.Slots.Select((OutfieldResultLayout.Slot s) => (byte)s.trigger.Kind).ToArray()
		};
		Flow.CaptureNetwork(ref frame);
		preview.CaptureNetwork(ref frame);
		roulette.CaptureNetwork(ref frame);
		frame.forkLocked = Trap.IsMistakeLocked;
		frame.pitchCountdown = Flow.GetComponent<GameController>().CountdownSeconds;
		return frame;
	}

	public void Receive(GameFrameMessage frame)
	{
		if (hasFrame && frame.sequence <= current.sequence)
		{
			return;
		}
		bool flag = !hasFrame || frame.play != current.play;
		previous = (flag ? frame : current);
		current = frame;
		hasFrame = true;
		receivedAt = Time.unscaledTime;
		var priorState=Managers.GameState.State;
		Managers.GameState.ApplyNetworkSnapshot(new GameState
		{
			Inning = frame.inning,
			IsTop = frame.isTop,
			Balls = frame.balls,
			Strikes = frame.strikes,
			Outs = frame.outs,
			IsFinished = frame.gameFinished,
			UseMultiplayerEndRules = true,
			EndedByMercyRule = frame.endedByMercyRule,
			StartingInning = frame.startingInning,
			FinalInning = frame.finalInning,
			FirstBase = frame.first,
			SecondBase = frame.second,
			ThirdBase = frame.third,
			AwayScore = frame.awayScore,
			HomeScore = frame.homeScore,
			AwayHits = frame.awayHits,
			HomeHits = frame.homeHits,
			InningRuns = frame.inningRuns,
			CompletedPlays = frame.completedPlays,
			CompletedBatters = frame.completedBatters,
			HomeCompletedBatters = frame.homeCompletedBatters,
			AwayCompletedBatters = frame.awayCompletedBatters,
			HomeAtBats = frame.homeAtBats,
			AwayAtBats = frame.awayAtBats,
			HomePitchingOuts = frame.homePitchingOuts,
			AwayPitchingOuts = frame.awayPitchingOuts,
			ExtraBases = frame.extraBases,
			AdvancedRunnerBases = frame.advancedRunnerBases,
			AwayRunsOnPlay = frame.awayRunsOnPlay,
			HomeRunsOnPlay = frame.homeRunsOnPlay,
			HalfInningRunnerBases = frame.halfInningRunnerBases,
			LastResult = ((frame.stateResult >= 0) ? new PlayResult?((PlayResult)frame.stateResult) : ((PlayResult?)null))
		});
		var updatedState=Managers.GameState.State;
		if(priorState!=null && updatedState.CompletedBatters!=priorState.CompletedBatters &&
			updatedState.LastResult.HasValue && Flow.TryGetComponent<BroadcastOverlay>(out var overlay))
			overlay.Record(priorState,updatedState,updatedState.LastResult.Value);
		Flow.ApplyNetwork(frame, flag);
		Flow.Preparation.ApplyNetwork(frame.prediction, frame.prepared, frame.revealed);
		Pitch.ApplyNetwork(frame.charging, frame.previewCharge);
		ball.ApplyNetwork(frame.live, frame.settling, frame.settled);
		Flow.GetComponent<PitchCountdownUI>()?.ApplyNetwork(frame.pitchCountdown);
		layout.ApplyNetwork(frame.plateSkills,frame.outfield, frame.completedBatters, Flow.IsReady && !frame.resultVisible);
		result.ApplyNetwork(frame.resultVisible, Flow.LastResult, frame.halfInningChangeVisible);
		result.ApplyNetworkLogo(frame.resultLogoElapsed);
		roulette.ApplyNetwork(frame);
		if (mistake != null)
		{
			if (frame.mistake)
			{
				mistake.Show(Flow.PitchOrigin);
			}
			else
			{
				mistake.Hide();
			}
		}
	}

	private void LateUpdate()
	{
		if (!(session == null) && NetworkGameSession.IsActive)
		{
			bool localIsBatter = NetworkGameSession.LocalIsBatter;
			hitterGroup.alpha = (localIsBatter && !Flow.RollingSlots ? 1f : 0f);
			CanvasGroup canvasGroup = hitterGroup;
			bool interactable = (hitterGroup.blocksRaycasts = localIsBatter && !Flow.RollingSlots && session.MatchReady);
			canvasGroup.interactable = interactable;
			if (roleLabel != null)
			{
				roleLabel.gameObject.SetActive(value: true);
				roleLabel.text = ((!session.MatchReady) ? "WAITING FOR BOTH PLAYERS..." : (localIsBatter ? "타격" : "투구"));
			}
			if (NetworkGameSession.IsRemote && hasFrame)
			{
				float t = Mathf.Clamp01((Time.unscaledTime - receivedAt) * 30f);
				ballBody.position = Vector3.Lerp(previous.ballPosition, current.ballPosition, t);
				ballBody.rotation = Quaternion.Slerp(previous.ballRotation, current.ballRotation, t);
				batBody.position = Vector3.Lerp(Flow.Preparation.BatPositionFor(previous.prediction), Flow.Preparation.BatPositionFor(current.prediction), t);
				batBody.rotation = Quaternion.Slerp(previous.batRotation, current.batRotation, t);
				Trap.ApplyNetwork(Quaternion.Slerp(previous.trapRotation, current.trapRotation, t), current.forkLocked);
				preview.ApplyNetwork(current);
				result.RefreshPitchHudVisibility();
			}
		}
	}
}

}
