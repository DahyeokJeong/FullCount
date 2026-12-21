namespace FullCount {

public static class PlayRules
{
	public static PlayResult Judge(PocketKind pocket, bool contactedBat, bool swung, ref int strikes, ref int balls)
	{
		if (!contactedBat && (swung || pocket == PocketKind.Strike))
		{
			if (++strikes < 3)
			{
				return PlayResult.Strike;
			}
			return PlayResult.Strikeout;
		}
		if (!contactedBat)
		{
			if (++balls < 4)
			{
				return PlayResult.Ball;
			}
			return PlayResult.Walk;
		}
		switch (pocket)
		{
		case PocketKind.Hit:
			return PlayResult.Hit;
		case PocketKind.Out:
			return PlayResult.Out;
		case PocketKind.Single:
			return PlayResult.Single;
		case PocketKind.Double:
			return PlayResult.Double;
		case PocketKind.Triple:
			return PlayResult.Triple;
		case PocketKind.HomeRun:
			return PlayResult.HomeRun;
		default:
			if (strikes < 2)
			{
				strikes++;
			}
			return PlayResult.Foul;
		}
	}
}

}
