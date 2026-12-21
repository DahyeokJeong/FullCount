using System;

namespace FullCount {

public sealed class GameState
{
	internal const int ScoreboardInnings = 11;

	public int Inning { get; internal set; } = 1;

	public int StartingInning { get; internal set; } = 1;

	public int FinalInning { get; internal set; } = 9;

	public bool IsFinished { get; internal set; }

	public bool UseMultiplayerEndRules { get; internal set; }

	public bool AllowExtraInnings { get; internal set; } = true;

	public bool EndedByMercyRule { get; internal set; }

	public bool IsTop { get; internal set; } = true;

	public int Balls { get; internal set; }

	public int Strikes { get; internal set; }

	public int Outs { get; internal set; }

	// One-based batting order at each occupied base. Zero denotes an empty base.
    internal byte firstSlot, secondSlot, thirdSlot;
    public bool FirstBase { get; internal set; }

	public bool SecondBase { get; internal set; }

	public bool ThirdBase { get; internal set; }

	public int AwayScore { get; internal set; }

	public int HomeScore { get; internal set; }

	public int AwayHits { get; internal set; }

	public int HomeHits { get; internal set; }

	public int HomeAtBats { get; internal set; }

	public int AwayAtBats { get; internal set; }

	public int HomePitchingOuts { get; internal set; }

	public int AwayPitchingOuts { get; internal set; }

	internal int[] InningRuns { get; set; }

	public int CompletedPlays { get; internal set; }

	public int CompletedBatters { get; internal set; }

	public int HomeCompletedBatters { get; internal set; }

	public int AwayCompletedBatters { get; internal set; }

	public PlayResult? LastResult { get; internal set; }

	internal bool training;
    internal byte ExtraBases; // One bit per origin, starting at home.
	public byte AdvancedRunnerBases { get; internal set; }

	public byte AwayRunsOnPlay { get; internal set; }

	public byte HomeRunsOnPlay { get; internal set; }

	public byte HalfInningRunnerBases { get; internal set; }

	internal bool IsWalkOffHit
	{
		get
		{
			bool flag = IsFinished && !IsTop && HomeRunsOnPlay > 0 && HomeScore > AwayScore && HomeScore - HomeRunsOnPlay <= AwayScore;
			bool flag2;
			if (flag)
			{
				PlayResult? lastResult = LastResult;
				if (lastResult.HasValue)
				{
					PlayResult valueOrDefault = lastResult.GetValueOrDefault();
					if ((uint)(valueOrDefault - 7) <= 3u)
					{
						flag2 = true;
						goto IL_006a;
					}
				}
				flag2 = false;
				goto IL_006a;
			}
			goto IL_006c;
			IL_006a:
			flag = flag2;
			goto IL_006c;
			IL_006c:
			return flag;
		}
	}

	public int? RunsInInning(int inning, bool away)
	{
		if (inning < 1 || inning > 11)
		{
			return null;
		}
		if (inning < StartingInning)
		{
			return 0;
		}
		int num = ((!away) ? 11 : 0) + inning - 1;
		if (InningRuns == null || InningRuns.Length <= num || InningRuns[num] < 0)
		{
			return null;
		}
		return InningRuns[num];
	}

	internal void RecordInningRuns(int inning, bool away, int runs)
	{
		if (inning >= 1 && inning <= 11)
		{
			if (InningRuns == null)
			{
				InningRuns = new int[22];
				Array.Fill(InningRuns, -1);
			}
			else
			{
				InningRuns = (int[])InningRuns.Clone();
			}
			int num = ((!away) ? 11 : 0) + inning - 1;
			InningRuns[num] = Math.Max(0, InningRuns[num]) + runs;
		}
	}

	public GameState Copy()
	{
		return (GameState)MemberwiseClone();
	}
}

}
