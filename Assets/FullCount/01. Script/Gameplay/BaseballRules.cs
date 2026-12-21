using System;

namespace FullCount {

public static class BaseballRules
{
	private const int MercyRunDifference = 10;

	public static PlayResult ResolvePlay(PocketKind kind, bool contactedBat, bool swung)
	{
		if (!contactedBat)
		{
			if (!swung && kind != PocketKind.Strike)
			{
				return PlayResult.Ball;
			}
			return PlayResult.Strike;
		}
		return kind switch
		{
			PocketKind.Out => PlayResult.Out, 
			PocketKind.Single => PlayResult.Single, 
			PocketKind.Double => PlayResult.Double, 
			PocketKind.Triple => PlayResult.Triple, 
			PocketKind.HomeRun => PlayResult.HomeRun, 
			PocketKind.Foul => PlayResult.Foul, 
			_ => throw new ArgumentOutOfRangeException("kind", "A batted result must identify a resolved pocket."), 
		};
	}

	public static GameState Apply(GameState previous, PlayResult result, out PlayResult resolved, int runnerBase = 0, byte extra = 0)
	{
		if (previous == null)
		{
			throw new ArgumentNullException("previous");
		}
		if (previous.IsFinished)
		{
			throw new InvalidOperationException("The game has ended.");
		}
		if ((result == PlayResult.SacrificeFly || result == PlayResult.RunnersHold) && !CanAttemptSacrifice(previous))
		{
			throw new ArgumentException("Sacrifice roulette requires a runner on second or third and fewer than two outs.", nameof(result));
		}
		GameState gameState = previous.Copy();
		gameState.AdvancedRunnerBases = gameState.ExtraBases = 0;
		gameState.HalfInningRunnerBases = 0;
		resolved = result;
		bool flag = false;
		switch (result)
		{
		case PlayResult.Strike:
			gameState.Strikes++;
			if (gameState.Strikes >= 3)
			{
				gameState.Outs++;
				flag = true;
				resolved = PlayResult.Strikeout;
			}
			break;
		case PlayResult.Ball:
			gameState.Balls++;
			if (gameState.Balls >= 4)
			{
				Walk(gameState);
				flag = true;
				resolved = PlayResult.Walk;
			}
			break;
		case PlayResult.Foul:
			gameState.Strikes = Math.Min(2, gameState.Strikes + 1);
			break;
		case PlayResult.Out:
			gameState.Outs++;
			flag = true;
			break;
		case PlayResult.RunnersHold:
			gameState.AdvancedRunnerBases = OccupiedBases(previous);
			gameState.Outs++;
			flag = true;
			break;
		case PlayResult.DoublePlay:
			ValidateRunnerPlay(gameState, runnerBase);
			if (runnerBase == 1)
			{
				gameState.FirstBase = false;
			}
			else
			{
				gameState.SecondBase = false;
			}
			gameState.Outs += 2;
			flag = true;
			break;
		case PlayResult.RunnerAdvance:
			ValidateRunnerPlay(gameState, runnerBase);
			goto case PlayResult.SacrificeFly;
		case PlayResult.SacrificeFly:
			gameState.AdvancedRunnerBases = OccupiedBases(previous);
			if (gameState.ThirdBase)
			{
				Score(gameState);
			}
			gameState.ThirdBase = gameState.SecondBase;
			gameState.SecondBase = gameState.FirstBase;
			gameState.FirstBase = false;
			gameState.Outs++;
			flag = true;
			break;
		case PlayResult.Single:
			Advance(gameState, 1, extra);
			flag = true;
			break;
		case PlayResult.Double:
			Advance(gameState, 2, extra);
			flag = true;
			break;
		case PlayResult.Triple:
			Advance(gameState, 3);
			flag = true;
			break;
		case PlayResult.HomeRun:
			Advance(gameState, 4);
			flag = true;
			break;
		default:
			throw new ArgumentOutOfRangeException("result", "Use a raw play result; the rules calculate walks and strikeouts.");
		}
		if (flag)
		{
			int balls = (gameState.Strikes = 0);
			gameState.Balls = balls;
			gameState.CompletedBatters++;
			if (previous.IsTop)
			{
				gameState.AwayCompletedBatters++;
			}
			else
			{
				gameState.HomeCompletedBatters++;
			}
			if (resolved != PlayResult.Walk && resolved != PlayResult.SacrificeFly && resolved != PlayResult.RunnerAdvance)
			{
				if (previous.IsTop)
				{
					gameState.AwayAtBats++;
				}
				else
				{
					gameState.HomeAtBats++;
				}
			}
		}
		int num2 = Math.Min(3, gameState.Outs) - previous.Outs;
		if (previous.IsTop)
		{
			gameState.HomePitchingOuts += num2;
		}
		else
		{
			gameState.AwayPitchingOuts += num2;
		}
		if (!gameState.training && !gameState.IsTop && gameState.Inning >= gameState.FinalInning && previous.HomeScore <= previous.AwayScore && gameState.HomeScore > gameState.AwayScore)
		{
			if (resolved != PlayResult.HomeRun)
			{
				gameState.HomeScore = gameState.AwayScore + 1;
			}
			gameState.IsFinished = true;
		}
		else if (gameState.Outs >= 3)
		{
			CompleteHalfInning(gameState);
		}
		if (resolved != PlayResult.Single && resolved != PlayResult.Double) UpdateRunners(previous,gameState,resolved);
        gameState.CompletedPlays++;
		gameState.LastResult = resolved;
		gameState.AwayRunsOnPlay = (byte)(gameState.AwayScore - previous.AwayScore);
		gameState.HomeRunsOnPlay = (byte)(gameState.HomeScore - previous.HomeScore);
		gameState.RecordInningRuns(previous.Inning, previous.IsTop, gameState.AwayRunsOnPlay + gameState.HomeRunsOnPlay);
		PlayResult playResult = resolved;
		if (playResult == PlayResult.Single || playResult == PlayResult.Double || playResult == PlayResult.Triple || playResult == PlayResult.HomeRun)
		{
			gameState.AdvancedRunnerBases = OccupiedBases(previous);
			if (previous.IsTop)
			{
				gameState.AwayHits++;
			}
			else
			{
				gameState.HomeHits++;
			}
		}
		return gameState;
	}

	private static void UpdateRunners(GameState before,GameState next,PlayResult result)
    {
        byte hitter=(byte)((before.IsTop?before.AwayCompletedBatters:before.HomeCompletedBatters)%9+1);
        byte a=before.firstSlot,b=before.secondSlot,c=before.thirdSlot;
        switch(result){
            case PlayResult.Walk:
                if(before.FirstBase && before.SecondBase)c=b;
                if(before.FirstBase)b=a;
                a=hitter;break;
            case PlayResult.Triple: c=hitter;break;
            case PlayResult.SacrificeFly:
            case PlayResult.RunnerAdvance:c=b;b=a;break;
        }
        next.firstSlot=next.FirstBase?a:(byte)0;
        next.secondSlot=next.SecondBase?b:(byte)0;
        next.thirdSlot=next.ThirdBase?c:(byte)0;
    }

    private static byte OccupiedBases(GameState state)
	{
		return (byte)((state.FirstBase ? 1 : 0) | (state.SecondBase ? 2 : 0) | (state.ThirdBase ? 4 : 0));
	}

	internal static bool CanAttemptSacrifice(GameState state) =>
		state != null && !state.IsFinished && state.Outs < 2 && (state.SecondBase || state.ThirdBase);

	public static int DoublePlayRunner(GameState state, FielderPosition fielder)
	{
		if (state == null || state.IsFinished || state.Outs >= 2)
		{
			return 0;
		}
		if (((fielder != FielderPosition.Shortstop && fielder != FielderPosition.SecondBase) || (!state.FirstBase && !state.SecondBase)) && (fielder != FielderPosition.ThirdBase || !state.SecondBase))
		{
			return 0;
		}
		if (!state.FirstBase)
		{
			return 2;
		}
		return 1;
	}

	public static GameState RecoverCompletedHalfInning(GameState previous)
	{
		GameState gameState = previous.Copy();
		if (gameState.Outs >= 3)
		{
			CompleteHalfInning(gameState);
		}
		return gameState;
	}

	private static void CompleteHalfInning(GameState state)
	{
		state.HalfInningRunnerBases = OccupiedBases(state);
		state.firstSlot = state.secondSlot = state.thirdSlot = 0;
		int num = (state.Strikes = 0);
		int outs = (state.Balls = num);
		state.Outs = outs;
		bool flag = (state.ThirdBase = false);
		bool firstBase = (state.SecondBase = flag);
		state.FirstBase = firstBase;
		int num4 = state.HomeScore - state.AwayScore;
		bool flag4 = state.Inning >= state.FinalInning;
		state.EndedByMercyRule = state.UseMultiplayerEndRules && !state.IsTop && Math.Abs(num4) >= 10;
		state.IsFinished = state.training ? !state.IsTop : state.EndedByMercyRule || (flag4 && (state.IsTop ? (num4 > 0) : (num4 != 0 || !state.UseMultiplayerEndRules || !state.AllowExtraInnings || state.Inning >= 11)));
		if (!state.IsFinished)
		{
			if (!state.IsTop)
			{
				state.Inning++;
			}
			state.IsTop = !state.IsTop;
		}
	}

	private static void ValidateRunnerPlay(GameState state, int runnerBase)
	{
		if (state.Outs >= 2 || ((runnerBase != 1 || !state.FirstBase) && (runnerBase != 2 || !state.SecondBase)))
		{
			throw new ArgumentException("Runner roulette requires an eligible runner and fewer than two outs.", "runnerBase");
		}
	}

	private static void Walk(GameState state)
	{
		if (state.FirstBase)
		{
			if (state.SecondBase)
			{
				if (state.ThirdBase)
				{
					Score(state);
				}
				state.ThirdBase = true;
			}
			state.SecondBase = true;
		}
		state.FirstBase = true;
	}

	private static void Advance(GameState state, int bases, byte extra = 0)
	{
		byte hitter = (byte)((state.IsTop ? state.AwayCompletedBatters : state.HomeCompletedBatters) % 9 + 1);
		byte[] slots = { hitter, state.firstSlot, state.secondSlot, state.thirdSlot };
		state.firstSlot = state.secondSlot = state.thirdSlot = 0;
		bool[] array = new bool[4] { true, state.FirstBase, state.SecondBase, state.ThirdBase };
		bool flag = (state.ThirdBase = false);
		bool firstBase = (state.SecondBase = flag);
		state.FirstBase = firstBase;
		for (int num = 3; num >= 0; num--)
		{
			if (array[num])
			{
				int num2 = num + bases;
				if (num2 < 4 && (extra & (1 << num)) != 0 &&
					(num2 == 3 || (num2 == 2 ? !state.ThirdBase : !state.SecondBase)))
				{
					state.ExtraBases |= (byte)(1 << num);
					num2++;
				}
				if (num2 == 1) state.firstSlot = slots[num];
				if (num2 == 2) state.secondSlot = slots[num];
				if (num2 == 3) state.thirdSlot = slots[num];
				if (num2 >= 4)
				{
					Score(state);
				}
				else
				{
					switch (num2)
					{
					case 3:
						state.ThirdBase = true;
						break;
					case 2:
						state.SecondBase = true;
						break;
					default:
						state.FirstBase = true;
						break;
					}
				}
			}
		}
	}

	private static void Score(GameState state)
	{
		if (state.IsTop)
		{
			state.AwayScore++;
		}
		else
		{
			state.HomeScore++;
		}
	}
}

}
