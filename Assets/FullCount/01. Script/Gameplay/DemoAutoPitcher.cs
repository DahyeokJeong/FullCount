using UnityEngine;

namespace FullCount {

// One policy for normal solo games. Practice, tutorials and remote play keep their own controls.
internal static class SoloOpponent
{
    internal static bool Active => GameModeSelection.IsSingleMatch && !NetworkGameSession.IsActive &&
        !TutorialSession.Active && !GameModeSelection.DebugPitcher.HasValue;

    internal static (int lane, bool slider, bool chase, float charge) Pitch(GameState state, int lastLane, float stamina)
    {
        bool behind = state.Balls >= 3;
        bool ahead = state.Strikes == 2 && !behind;
        bool chase = !behind && Random.value < (ahead ? .32f : .09f);
        int lane = Random.Range(0, 3);
        if (lane == 1 && (chase || (ahead && Random.value < .65f)))
            lane = Random.value < .5f ? 0 : 2;
        if (lane == lastLane && Random.value < .62f)
            lane = chase ? 2 - lane : (lane + Random.Range(1, 3)) % 3;
        bool slider = lane != 1 && Random.value < (behind ? .25f : ahead ? .74f : .48f);
        float charge = Random.Range(.28f, .83f) + (ahead ? .09f : 0f);
        return (lane, slider, chase, Mathf.Min(charge, stamina < .30f ? .52f : .92f));
    }

    internal static bool SwingAt(bool strike, bool close, int balls, int strikes, float roll)
    {
        if (strike) return roll < (strikes == 2 ? .96f : balls == 3 ? .69f : .84f);
        return close && roll < (strikes == 2 ? .29f : balls == 3 ? .04f : .12f);
    }
}

public sealed class DemoAutoPitcher : MonoBehaviour
{
	[SerializeField]
	[Min(0.2f)]
	private float readySeconds = 1.2f;

	[SerializeField]
	[Min(0.2f)]
	private float resultSeconds = 3f;

	[SerializeField]
	[Min(1f)]
	private float maximumSettleWait = 15f;

	[Header("Prepared Batter Delay")]
	[SerializeField]
	[Min(2f)]
	private float minimumPreparedDelay = 2f;

	[SerializeField]
	[Min(2f)]
	private float maximumPreparedDelay = 6f;

	private PlayerController flow;

	private PinballBall ball;

	private BatterPositionController preparation;

	private float timer;

	private float settlingTime;

	private float scheduledReadyAt = -1f;

	private bool resultObserved;

	private int plannedDirection;

	private float plannedCharge;
    private System.Guid match;
    private int lastLane = -1;
    internal float? PlannedX { get; private set; }

	public bool Running { get; private set; }

	public int PitchCount { get; private set; }

	public float LastCharge { get; private set; }

	public int LastDirection { get; private set; }

	public float LastScheduledDelay { get; private set; } = -1f;

	private float Deadline => flow.GetComponent<GameController>().PitchTimeLimit;

	public int PlannedDirection
	{
		get
		{
			if (!(LastScheduledDelay > Deadline))
			{
				return plannedDirection;
			}
			return 0;
		}
	}

	public float PlannedCharge
	{
		get
		{
			if (!(LastScheduledDelay > Deadline))
			{
				return plannedCharge;
			}
			return 0f;
		}
	}

	private float WindupDuration => 0.75f + PlannedCharge;

	public bool IsPreparingPitch
	{
		get
		{
			if (Running && flow != null && flow.IsReady && preparation != null && preparation.IsPrepared && LastScheduledDelay >= 0f)
			{
				return Time.time - preparation.PreparedAt >= Mathf.Min(Deadline, LastScheduledDelay) - WindupDuration;
			}
			return false;
		}
	}

	public float PreviewCharge
	{
		get
		{
			if (!IsPreparingPitch)
			{
				return 0f;
			}
			return PlannedCharge * Mathf.Clamp01((Time.time - preparation.PreparedAt - (Mathf.Min(Deadline, LastScheduledDelay) - WindupDuration)) / WindupDuration);
		}
	}

	public void Configure(PlayerController game, PinballBall target)
	{
		Unsubscribe();
		flow = game;
		ball = target;
		preparation = game.GetComponent<BatterPositionController>();
		if (base.isActiveAndEnabled)
		{
			Subscribe();
		}
	}

	private void OnEnable()
	{
		if (flow != null)
		{
			Subscribe();
		}
	}

	private void Subscribe()
	{
		Unsubscribe();
		flow.PlayReset += ResetSchedule;
		flow.Pitched += RecordPitch;
		if (preparation != null)
		{
			preparation.ReadyConfirmed += Schedule;
		}
	}

	private void Unsubscribe()
	{
		if (flow != null)
		{
			flow.PlayReset -= ResetSchedule;
			flow.Pitched -= RecordPitch;
		}
		if (preparation != null)
		{
			preparation.ReadyConfirmed -= Schedule;
		}
	}

	private void ResetSchedule()
	{
		scheduledReadyAt = -1f;
		PlannedX = null;
		LastScheduledDelay = -1f;
		timer = readySeconds;
		resultObserved = false;
		settlingTime = 0f;
	}

	private void Schedule()
	{
		if (!(preparation == null) && preparation.IsPrepared && scheduledReadyAt != preparation.PreparedAt)
		{
			scheduledReadyAt = preparation.PreparedAt;
			float num = Mathf.Max(2f, minimumPreparedDelay);
			LastScheduledDelay = Random.Range(num, Mathf.Max(num, maximumPreparedDelay));
			PlannedX = null;
            if (!SoloOpponent.Active || GameModeSelection.ComputerIsBatting ||
                !flow.TryGetStrikeZone(out var center, out float width))
            {
                (plannedDirection, plannedCharge) = RollPitch();
                return;
            }
            var game = Managers.GameState;
            if (match != game.MatchId) { match = game.MatchId; lastLane = -1; }
            var plan = SoloOpponent.Pitch(game.State, lastLane, flow.Stamina ? flow.Stamina.Remaining : 1f);
            lastLane = plan.lane;
            plannedDirection = plan.slider ? plan.lane - 1 : 0;
            plannedCharge = plan.charge;
            PlannedX = center.x + (plan.lane - 1) * (plan.chase ? width + flow.BallRadius + .07f : width * .88f);
		}
	}

	private void RecordPitch(float speed)
	{
		if (Running)
		{
			LastDirection = flow.PitchCurveDirection;
			LastCharge = flow.CurrentPitchCharge;
			PitchCount++;
			resultObserved = false;
			settlingTime = 0f;
		}
	}

	public static (int direction, float charge) RollPitch()
	{
		return (direction: Random.Range(-1, 2), charge: Random.value);
	}

	public void TogglePractice()
	{
		if (Running)
		{
			StopPractice();
		}
		else
		{
			StartPractice();
		}
	}

	public void StartPractice()
	{
		if (!Running && !(flow == null))
		{
			if (preparation == null || !flow.IsReady)
			{
				flow.ResetPlay();
			}
			flow.SetAutomaticPitching(value: true);
			Running = true;
			PitchCount = 0;
			timer = readySeconds;
			settlingTime = 0f;
			resultObserved = false;
			if (preparation != null && preparation.IsPrepared)
			{
				Schedule();
			}
		}
	}

	public void StopPractice()
	{
		if (Running)
		{
			Running = false;
			if (flow != null && flow.isActiveAndEnabled)
			{
				flow.SetAutomaticPitching(value: false);
			}
		}
	}

	private void Update()
	{
		if (PauseMenuUI.IsPaused || GameModeSelection.DebugPitcher.HasValue) return;
		if (TutorialSession.Active && (!TutorialSession.View || TutorialSession.View.Step != Lesson.Bat)) return;
		if (!Running)
		{
			return;
		}
		if (flow.IsReady)
		{
			if (preparation != null)
			{
				if (!preparation.IsPrepared)
				{
					return;
				}
				Schedule();
				if (Time.time - preparation.PreparedAt < LastScheduledDelay)
				{
					return;
				}
			}
			else
			{
				timer -= Time.deltaTime;
				if (timer > 0f)
				{
					return;
				}
			}
			if (flow.CanPitch)
			{
				(int, float) tuple = ((preparation != null) ? (plannedDirection, plannedCharge) : RollPitch());
				flow.TryAutomaticPitch(tuple.Item1, tuple.Item2);
			}
		}
		else
		{
			if (!flow.IsResolved || ball.HoldRearPitchResult || (TryGetComponent<PlayResultDisplay>(out var component) && component.isActiveAndEnabled))
			{
				return;
			}
			if (!resultObserved)
			{
				resultObserved = true;
				timer = resultSeconds;
			}
			settlingTime += Time.deltaTime;
			if (!ball.IsSettling || !(settlingTime < maximumSettleWait))
			{
				timer -= Time.deltaTime;
				if (!(timer > 0f))
				{
					flow.ResetPlay();
					timer = readySeconds;
				}
			}
		}
	}

	private void OnDisable()
	{
		StopPractice();
		Unsubscribe();
	}
}

}
