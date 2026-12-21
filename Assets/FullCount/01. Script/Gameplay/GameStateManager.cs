using System;

namespace FullCount {

public sealed class GameStateManager
{
	private GameState state;

	private GameState displayedState;

	private Guid activePlay;

	private Guid matchId;
	internal Guid MatchId => matchId;

	internal bool FirstLessonBatter => state != null && state.IsTop && state.AwayCompletedBatters == 3;
	public bool HasGame => state != null;
	internal bool IsFinished => state != null && state.IsFinished;

	internal bool IsAwayBatting
	{
		get
		{
			if (state != null)
			{
				return state.IsTop;
			}
			return false;
		}
	}

	public GameState State => state?.Copy();

	internal GameState DisplayedState => (displayedState ?? state)?.Copy();

	public event Action<GameState> StateChanged;

	internal event Action<GameState> DisplayedStateChanged;

	public event Action<Guid, GameState> MatchCompleted;

	public void Init()
	{
		if (state == null)
		{
			matchId = Guid.NewGuid();
			state = new GameState();
		}
	}

	public void NewGame(int startingInning = 1, int finalInning = 9, bool useMultiplayerEndRules = false, bool allowExtraInnings = true, bool training = false)
	{
		if (startingInning < 1 || finalInning < startingInning)
		{
			throw new ArgumentOutOfRangeException("startingInning");
		}
		matchId = Guid.NewGuid();
		SetState(new GameState
		{
			training = training,
			AwayCompletedBatters = training ? 3 : 0,
			Inning = startingInning,
			StartingInning = startingInning,
			FinalInning = finalInning,
			UseMultiplayerEndRules = useMultiplayerEndRules,
			AllowExtraInnings = allowExtraInnings
		});
		RevealState();
	}

	internal void RevealState()
	{
		displayedState = state?.Copy();
		if (displayedState != null)
		{
			this.DisplayedStateChanged?.Invoke(displayedState.Copy());
		}
	}

	public Guid BeginPlay()
	{
		if (!HasGame)
		{
			NewGame();
		}
		if (state.IsFinished)
		{
			return Guid.Empty;
		}
		activePlay = Guid.NewGuid();
		return activePlay;
	}

	public void CancelPlay(Guid id)
	{
		if (activePlay == id)
		{
			activePlay = Guid.Empty;
		}
	}

	public bool RecoverCompletedHalfInning()
	{
		if (state == null || state.Outs < 3)
		{
			return false;
		}
		ApplyLocalResult(BaseballRules.RecoverCompletedHalfInning(state));
		return true;
	}

	public bool TryApplyResult(Guid id, PlayResult result, out PlayResult resolved, int runnerBase = 0, byte extra = 0)
	{
		resolved = result;
		if (!HasGame || state.IsFinished || id == Guid.Empty || id != activePlay)
		{
			return false;
		}
		GameState next = BaseballRules.Apply(state, result, out resolved, runnerBase, extra);
		ApplyLocalResult(next);
		return true;
	}

	public void Clear()
	{
		activePlay = Guid.Empty;
		state = null;
		displayedState = null;
		this.StateChanged = null;
		this.DisplayedStateChanged = null;
		this.MatchCompleted = null;
	}

	public void ApplyNetworkSnapshot(GameState snapshot)
	{
		SetState(snapshot.Copy());
	}

	private void ApplyLocalResult(GameState next)
	{
		bool num = !state.IsFinished && next.IsFinished;
		Guid arg = matchId;
		SetState(next);
		if (num)
		{
			this.MatchCompleted?.Invoke(arg, next.Copy());
		}
	}

	private void SetState(GameState next)
	{
		activePlay = Guid.Empty;
		state = next;
		this.StateChanged?.Invoke(state.Copy());
	}
}

}

