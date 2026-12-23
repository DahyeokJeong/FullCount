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

	private readonly MatchMotion motion = new MatchMotion();
    private readonly SwingHistory history = new SwingHistory();
    private BatSwing localBat;
    private float swingAt = -10, laneUntil, doorUntil, chargeUntil, chargeAt;
    private bool predictedDoor, charging, swungThisPitch;
    private int lane;
    private float statsAt;
    private int frames, packets, lastStarved;
    internal int SwingStamp => motion.Stamp;

    internal void SavePitch(uint sequence,uint play)
    {
        history.Store(sequence,play,Time.unscaledTimeAsDouble,Flow.IsPitching ? Flow.ArrivalTime : float.PositiveInfinity);
    }

    internal void GuestSwing(GameInputMessage input,double rtt)
    {
        if (history.Read(input.value,input.play,Time.unscaledTimeAsDouble,rtt,out float lead))
            Flow.SwingFromSnapshot(lead);
        else Flow.Swing();
    }

    internal bool Predict(GameNetworkAction action,int value)
    {
        float now=Time.unscaledTime;
        if(action==GameNetworkAction.PauseResume || action==GameNetworkAction.PauseRequest)return true;
        if (!hasFrame || session.MatchPaused) return false;
        switch(action)
        {
            case GameNetworkAction.Swing:
                if(!NetworkGameSession.LocalIsBatter || now-swingAt<.24f || swungThisPitch)return false;
                swungThisPitch=Flow.IsPitching;
                swingAt=now;
                MatchAudio.Swing();
                break;
            case GameNetworkAction.Predict:
                if(!Flow.Preparation.CanSelect || !NetworkGameSession.LocalIsBatter)return false;
                lane=value;
                laneUntil=now+.32f;
                Flow.Preparation.ApplyNetwork(lane,current.prepared,current.revealed);
                break;
            case GameNetworkAction.Fork:
                if(!Trap.CanOperate || NetworkGameSession.LocalIsBatter)return false;
                predictedDoor=!(doorUntil>now?predictedDoor:Trap.IsAcceptingBall);
                doorUntil=now+.25f;
                break;
            case GameNetworkAction.ChargeBegin:
                charging=true;
                chargeAt=now;
                chargeUntil=now+.4f;
                Pitch.ApplyNetwork(true,0);
                break;
            case GameNetworkAction.ChargeEnd:
            case GameNetworkAction.ChargeCancel:
                charging=false;
                chargeUntil=now+.3f;
                Pitch.ApplyNetwork(false,0);
                break;
        }
        return true;
    }

	private GameFrameMessage current;

	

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
		localBat = batSwing;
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
		bool cut = flag || frame.matchPaused != current.matchPaused || frame.live != current.live ||
            frame.contacted != current.contacted || frame.resultVisible != current.resultVisible;
        if(flag) swungThisPitch=false;
        if(flag || frame.matchPaused)
        {
            laneUntil=doorUntil=chargeUntil=0;
            swingAt=-10;
        }
        if(frame.prepared || frame.prediction==lane)laneUntil=0;
        if(frame.forkLocked || frame.contacted || frame.resultVisible)doorUntil=0;
        if (frame.live || frame.resultVisible || (!frame.charging && !charging)) chargeUntil=0;
        else if (charging && frame.charging && Time.unscaledTime < chargeUntil)
            chargeUntil=Time.unscaledTime+.4f;
        double now=Time.unscaledTimeAsDouble;
        double sent=Mirror.NetworkClient.connection?.remoteTimeStamp ?? now;
        motion.Push(frame,sent>0?sent:now,now,cut);
        packets++;
        current=frame;
        hasFrame=true;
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
		Flow.Preparation.ApplyNetwork(Time.unscaledTime < laneUntil ? lane : frame.prediction, frame.prepared, frame.revealed);
		if(Time.unscaledTime >= chargeUntil)Pitch.ApplyNetwork(frame.charging, frame.previewCharge);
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
				float now=Time.unscaledTime;
                var pose=motion.Sample(Time.unscaledTimeAsDouble,Time.unscaledDeltaTime);
                ballBody.position=pose.ball;
                ballBody.rotation=pose.spin;
                batBody.position=Flow.Preparation.BatPositionFor(localIsBatter ? Flow.Preparation.PredictionIndex : pose.lane);
                batBody.rotation=localIsBatter && now-swingAt<.52f ? localBat.PreviewRotation(now-swingAt) : pose.bat;
                Trap.ApplyNetwork(now<doorUntil ? Trap.PreviewRotation(predictedDoor,Time.unscaledDeltaTime) : pose.door,current.forkLocked);
                var display=current;
                if(now<chargeUntil)
                {
                    display.gaugeVisible=display.charging=charging;
                    display.previewCharge=charging ? Pitch.PreviewCharge(now-chargeAt) : 0;
                    Pitch.ApplyNetwork(charging,display.previewCharge);
                }
                preview.ApplyNetwork(display);
                frames++;
                if(statsAt==0) statsAt=now;
                if(now-statsAt>=5f)
                {
                    float span=now-statsAt;
                    Debug.Log($"[FullCount Net] FPS {frames/span:F1} | RTT {Mirror.NetworkTime.rtt*1000:F0} ms | snapshots {packets/span:F1}/s | jitter {motion.JitterMs:F1} ms | stalled frames {motion.Starved-lastStarved}");
                    statsAt=now;
                    lastStarved=motion.Starved;
                    frames=packets=0;
                }
                result.RefreshPitchHudVisibility();
			}
		}
	}
}

}
