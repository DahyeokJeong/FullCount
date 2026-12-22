using System;
using System.Diagnostics;
using UnityEngine;

namespace FullCount {

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(PlayerController))]
public sealed class GameController : MonoBehaviour
{
	[Header("Component")]
	[SerializeField]
	private PlayerController playController;

	[SerializeField]
	private BatterPositionController batter;

	[SerializeField]
	private PitchMistakeIndicator mistakeIndicator;

	[SerializeField]
	private DoublePlayRoulette roulette;

	[Header("Pitch Clock")]
	[SerializeField]
	[Min(0.1f)]
	private float pitchTimeLimit = 10f;

	[SerializeField]
	[Min(0f)]
	private float mistakeWarningSeconds = 0.4f;

	private float warningEndsAt;

	public float PitchTimeLimit => pitchTimeLimit;

	public int CountdownSeconds
	{
		get
		{
			if (GameModeSelection.Current == GameMode.PitchingTest || EffectsPreview || !(batter != null) || !batter.IsPrepared || !playController.IsReady || playController.RollingSlots || IsTimeoutPending || IsFinished || !(RemainingPitchTime > 0f) || !(RemainingPitchTime <= 5f))
			{
				return 0;
			}
			return Mathf.CeilToInt(RemainingPitchTime);
		}
	}

	private bool EffectsPreview
	{
		get
		{
			if (TryGetComponent<PlayResultDisplay>(out var component))
			{
				return component.PreviewPanelActive;
			}
			return false;
		}
	}

	public bool IsTimeoutPending { get; private set; }

	public bool IsHalfInningChangePending { get; private set; }

	public float RemainingPitchTime
	{
		get
		{
			if (!(batter != null) || !batter.IsPrepared || !playController.IsReady)
			{
				return 0f;
			}
			if (TutorialSession.Active) return pitchTimeLimit;
			return Mathf.Max(0f, pitchTimeLimit - (Time.time - batter.PreparedAt));
		}
	}

	public GameState State => Managers.GameState.State;
	internal bool IsFinished => Managers.GameState.IsFinished;

	private void Awake()
	{
		Managers.Initialize();
		if (!Managers.GameState.HasGame)
		{
			Managers.GameState.NewGame();
		}
		GameState state = State;
		if (GameModeSelection.Current == GameMode.Single && state.CompletedPlays == 0 && state.Inning == 1)
		{
			Managers.GameState.NewGame(9, 9, useMultiplayerEndRules: false, allowExtraInnings: false);
		}
		if (playController == null)
		{
			playController = GetComponent<PlayerController>();
		}
		if (batter == null)
		{
			batter = GetComponent<BatterPositionController>();
		}
	}

	public void ConfigurePreparation(BatterPositionController position, PitchMistakeIndicator indicator)
	{
		batter = position;
		mistakeIndicator = indicator;
	}

	private void OnEnable()
	{
		if (playController == null)
		{
			playController = GetComponent<PlayerController>();
		}
		playController.PlayReset += ResetClock;
	}

	private void OnDisable()
	{
		if (playController != null)
		{
			playController.PlayReset -= ResetClock;
		}
		ResetClock();
	}

	private void ResetClock()
	{
		if (roulette != null)
		{
			roulette.Cancel();
		}
		IsTimeoutPending = false;
		IsHalfInningChangePending = false;
		if (mistakeIndicator != null)
		{
			mistakeIndicator.Hide();
		}
	}

	public bool RequestForcedMistake()
	{
		if (NetworkGameSession.IsRemote || !playController.CanPitch)
		{
			return false;
		}
		IsTimeoutPending = true;
		warningEndsAt = Time.time + mistakeWarningSeconds;
		playController.GetComponent<PitchTrapdoor>()?.LockForMistake();
		playController.Aim?.Center();
		playController.GetComponent<PitchInput>().Cancel();
		playController.RefreshPreparation();
		if (mistakeIndicator != null)
		{
			mistakeIndicator.Show(playController.PitchOrigin);
		}
		return true;
	}

	private void Update()
	{
		if ((TryGetComponent<PlayResultDisplay>(out var component) && component.IsReturningToPlay) || (NetworkGameSession.IsActive && (NetworkGameSession.IsRemote || !NetworkGameSession.Instance.MatchReady)))
		{
			return;
		}
		if (NetworkGameSession.IsActive)
		{
			NetworkGameSession.Instance.ApplyPendingPause();
		}
		if (Managers.GameState.RecoverCompletedHalfInning())
		{
			UnityEngine.Debug.LogWarning("Recovered an incomplete three-out transition on the authoritative game state.");
			playController.ResetPlay();
		}
		else
		{
			if (IsFinished || PauseMenuUI.IsPaused || (NetworkGameSession.IsActive && NetworkGameSession.Instance.MatchPaused))
			{
				return;
			}
			if (playController.RollingSlots)
			{
				batter?.DelayPitchClock(Time.deltaTime);
				return;
			}
			batter?.StartAutomaticPitchWindow();
			// PreparedAt also drives the CPU windup. Suppress only the timeout during lessons.
			if (TutorialSession.Active) return;
			if (GameModeSelection.DebugPitcher.HasValue && playController.IsReady)
			{
				batter?.DelayPitchClock(Time.deltaTime);
				return;
			}
			if (batter == null || !batter.IsPrepared || !playController.IsReady)
			{
				return;
			}
			if (!IsTimeoutPending && RemainingPitchTime <= 0f && GameModeSelection.Current != GameMode.PitchingTest)
			{
				RequestForcedMistake();
			}
			if (IsTimeoutPending && Time.time >= warningEndsAt)
			{
				playController.TryTimeoutPitch();
				IsTimeoutPending = false;
				if (mistakeIndicator != null)
				{
					mistakeIndicator.Hide();
				}
			}
		}
	}

	public bool TryBeginDoublePlay(Guid id, PocketTrigger pocket, Action<PlayResult> onComplete)
	{
		if (pocket.Kind != PocketKind.Out || roulette == null)
		{
			return false;
		}
		int num = BaseballRules.DoublePlayRunner(State, pocket.Fielder);
		if (num == 0)
		{
			return false;
		}
		return ShowOutcomeRoulette(id, num, PlayResult.DoublePlay, PlayResult.RunnerAdvance, sacrificeFly: false, onComplete);
	}

	public bool TryBeginSacrificeFly(Guid id, PocketTrigger pocket, Action<PlayResult> onComplete)
	{
		GameState state = State;
		if (roulette == null || pocket.Kind != PocketKind.Out || pocket.Fielder != FielderPosition.Outfield || !BaseballRules.CanAttemptSacrifice(state))
		{
			return false;
		}
		return ShowOutcomeRoulette(id, 0, PlayResult.SacrificeFly, PlayResult.RunnersHold, sacrificeFly: true, onComplete);
	}

	private bool ShowOutcomeRoulette(Guid id, int runnerBase, PlayResult success, PlayResult failure, bool sacrificeFly, Action<PlayResult> onComplete)
	{
		return roulette.Show(delegate(bool selected)
		{
			PlayResult result = (selected ? success : failure);
			GameState state = State;
			if (Managers.GameState.TryApplyResult(id, result, out var resolved, runnerBase))
			{
				AfterResult(state, resolved);
				onComplete(resolved);
			}
		}, sacrificeFly,runnerBase);
	}

	internal bool HasLiveRoulette => roulette && roulette.isActiveAndEnabled && roulette.IsActive;

	// An out was already captured before the optional roulette started.
	internal bool TryFinishInterruptedOut(Guid id, out PlayResult resolved)
	{
		var before = State;
		if (!Managers.GameState.TryApplyResult(id, PlayResult.Out, out resolved)) return false;
		AfterResult(before, resolved);
		return true;
	}

	public Guid BeginPlay()
	{
		fielderDefense = 40;
		return Managers.GameState.BeginPlay();
	}

	public void CancelPlay(Guid id)
	{
		Managers.GameState.CancelPlay(id);
	}

	private int fielderDefense = 40;
	internal void SetFielder(PocketTrigger pocket)
	{
		if (!pocket) return;
		int position = (int)pocket.Fielder;
		if (pocket.Fielder == FielderPosition.Outfield)
		{
			float closest = float.PositiveInfinity;
			int index = 5;
			foreach (string anchor in new[]{"FielderAnchor_LF","FielderAnchor_CF","FielderAnchor_RF"})
			{
				var fielder = GameObject.Find(anchor);
				if (fielder)
				{
					float distance = (fielder.transform.position - pocket.transform.position).sqrMagnitude;
					if (distance < closest) { closest = distance; position = index; }
				}
				index++;
			}
		}
		bool hostAway = TutorialSession.Active || NetworkGameSession.IsActive && NetworkGameSession.Instance.HostPlaysAway;
		if (State.IsTop != hostAway)
		{
			var team = FieldTeam;
			for (int i=0; i<9; i++)
				if (team.players[i].position == position) fielderDefense = team.players[i].stats[3];
		}
		else if (NetworkGameSession.IsActive)
			fielderDefense = NetworkGameSession.Instance.GuestDefense(position);
		var packet = GetComponent<BonusDirector>()?.Packet;
		if (packet != null) packet[3] = (byte)fielderDefense;
	}

	private byte RollAdvances(PlayResult hit)
	{
		if (hit != PlayResult.Single && hit != PlayResult.Double) return 0;
		var bonus = GetComponent<BonusDirector>();
		var packet = bonus?.Packet;
		if (packet == null) return 0;
		float defense = bonus.advanceChance[LineupPlayer.Tier(fielderDefense)];
		byte mask = 0;
		for (int origin=0; origin<=2; origin++)
		{
			if (hit == PlayResult.Double && origin != 1) continue;
			if ((origin == 1 && !State.FirstBase) || (origin == 2 && !State.SecondBase)) continue;
			int run = packet[origin == 0 ? 2 : packet.Length - 7 + (origin - 1) * 3];
			float chance = Mathf.Max(0, bonus.advanceChance[LineupPlayer.Tier(run)] - defense);
			if (chance > 0 && UnityEngine.Random.value < chance) mask |= (byte)(1 << origin);
		}
		return mask;
	}

	public PlayResult ResolvePlay(Guid id, PocketKind pocket, bool contactedBat, bool swung)
	{
		PlayResult result = BaseballRules.ResolvePlay(pocket, contactedBat, swung);
		GameState state = State;
		if (!Managers.GameState.TryApplyResult(id, result, out var resolved, 0, RollAdvances(result)))
		{
			throw new InvalidOperationException("The play was already applied or is no longer active.");
		}
		AfterResult(state, resolved);
		return resolved;
	}

	private TeamLineup matchTeam;
    internal TeamLineup GrowthBefore {get;private set;}
    internal MatchProfileStats? ProfileBeforeResult { get; private set; }
    internal TeamLineup GrowthAfter => matchTeam;
    private readonly int[] earned=new int[14];
    internal int BestGain(bool pitcher,out LineupPlayer player)
    {
        int best=pitcher?9:0;
        for(int i=0;i<earned.Length;i++)if(TeamLineup.Pitcher(i)==pitcher && earned[i]>earned[best])best=i;
        player=matchTeam?.players[best];
        return earned[best];
    }
	private Guid lineupMatch;
    private TeamLineup fieldTeam;
    private readonly int[] rosterIndex=new int[14];

    // Keep saved positions and career totals in roster order. Only the field copy moves.
    internal TeamLineup FieldTeam {
        get {
            if(matchTeam==null || lineupMatch!=Managers.GameState.MatchId){
                lineupMatch=Managers.GameState.MatchId;
                ProfileBeforeResult = null;
                matchTeam=TutorialSession.Active ? TutorialSession.Roster() : TeamLineup.Load();
                string json=JsonUtility.ToJson(matchTeam);
                GrowthBefore=TeamLineup.FromJson(json);
                fieldTeam=TeamLineup.FromJson(json);
                Array.Clear(earned,0,earned.Length);
                for(int i=0;i<14;i++)rosterIndex[i]=i;
                GetComponent<BroadcastOverlay>()?.RefreshLineup(fieldTeam);
            }
            return fieldTeam;
        }
    }
    internal bool Available(int bench)=>bench>=10 && bench<14 && rosterIndex[bench]==bench;
    internal bool CanChange=>PauseMenuUI.IsPaused && !NetworkGameSession.IsActive && !IsFinished &&
        !IsHalfInningChangePending && !IsTimeoutPending && playController.IsReady &&
        (!playController.RollingSlots || GetComponent<OutfieldResultLayout>().RosterRollPending) &&
        !playController.ReturningToPlay && !playController.EffectsPreview;
    internal bool Substitute(int slot,int bench){
        var team=FieldTeam;
        if(TutorialSession.Active && (!TutorialSession.MayReplace || slot!=9 || bench!=13))return false;
        if(!CanChange || slot<0 || slot>=10 || !Available(bench) || !team.Exchange(slot,bench))return false;
        (rosterIndex[slot],rosterIndex[bench])=(rosterIndex[bench],rosterIndex[slot]);
        if(slot==9)playController.Stamina?.ReplaceHomePitcher();
        GetComponent<BroadcastOverlay>()?.RefreshLineup(team,slot);
        GetComponent<OutfieldResultLayout>().RefreshRoster(State,team,slot);
        if(!TutorialSession.Active && !State.IsTop && slot==State.HomeCompletedBatters%9)
            GetComponent<BroadcastOverlay>().hitter.role.text=$"HOME   {slot+1}번 대타";
        return true;
    }

	private void AfterResult(GameState before, PlayResult result)
	{
		GameState state = State;
        if(TryGetComponent<BroadcastOverlay>(out var overlay))overlay.Record(before,state,result);
		if (!TutorialSession.Active && GameModeSelection.IsSingleMatch && gameObject.scene.name == "GameScene")
		{
			_ = FieldTeam;
            int slot=rosterIndex[before.IsTop?9:before.HomeCompletedBatters%9];
            var player=matchTeam.players[slot];
            matchTeam.Record(before, state, result, GrowthRules.Current,slot);
            earned[slot]=GrowthBefore.players[slot].ExperienceTo(player,GrowthRules.Current);
            if (state.IsFinished && !ProfileBeforeResult.HasValue)
            {
                // Commit the team record and player rewards before the closing animation.
                var prior = MatchProfileStats.Load(false);
                var totals = prior.WithResult(state, true, state.HomeScore - state.AwayScore);
                totals.Stage(false);
                matchTeam.Save();
                ProfileBeforeResult = prior;
            }
		}
		bool flag = before.IsTop != state.IsTop || before.Inning != state.Inning;
		IsHalfInningChangePending = !state.IsFinished && flag;
		if (flag || state.IsFinished)
		{
			playController.ResetPitchSelection();
		}
	}

	[Conditional("UNITY_EDITOR")]
	[Conditional("DEVELOPMENT_BUILD")]
	private void LogOutTransition(GameState before, GameState after, PlayResult result)
	{
		if (before.Outs != after.Outs || before.IsTop != after.IsTop || after.IsFinished)
		{
			UnityEngine.Debug.Log($"OUT TRANSITION {result}: inning={before.Inning} top={before.IsTop} outs={before.Outs} -> inning={after.Inning} top={after.IsTop} outs={after.Outs} finished={after.IsFinished}");
		}
	}

	public void NewGame()
	{
		DemoAutoPitcher component = playController.GetComponent<DemoAutoPitcher>();
		if (component != null)
		{
			component.StopPractice();
		}
		bool isActive = NetworkGameSession.IsActive;
		int num = (isActive ? NetworkGameSession.Instance.RoomInnings : GameModeSelection.Current == GameMode.Single ? 1 : 3);
		Managers.GameState.NewGame(10 - num, 9, isActive, isActive && NetworkGameSession.Instance.AllowExtraInnings);
		if (batter != null)
		{
			batter.ResetSelection();
		}
		playController.ResetPlay();
	}
}

}
