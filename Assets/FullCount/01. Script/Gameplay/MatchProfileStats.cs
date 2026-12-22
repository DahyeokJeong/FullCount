using System;
using UnityEngine;

namespace FullCount {

[Serializable]
internal struct MatchProfileStats
{
	public int games;

	public int wins;

	public int hits;

	public int atBats;

	public int pitchingOuts;

	public int runsAllowed;

	public double? WinRate
	{
		get
		{
			if (games <= 0)
			{
				return null;
			}
			return 100.0 * (double)wins / (double)games;
		}
	}

	public double? Average
	{
		get
		{
			if (atBats <= 0)
			{
				return null;
			}
			return (double)hits / (double)atBats;
		}
	}

	public double? Era
	{
		get
		{
			if (pitchingOuts <= 0)
			{
				return null;
			}
			return 27.0 * (double)runsAllowed / (double)pitchingOuts;
		}
	}

	private static string Key(bool multiplayer)
	{
		return AccountSave.Key("FullCount.Demo.Stats." + (multiplayer ? "Friendly" : "Single") + "." + PlayerProfile.DisplayName);
	}

	public static MatchProfileStats Load(bool multiplayer)
	{
		string text = PlayerPrefs.GetString(Key(multiplayer), "");
		if (string.IsNullOrEmpty(text))
		{
			return default(MatchProfileStats);
		}
		try
		{
			return JsonUtility.FromJson<MatchProfileStats>(text);
		}
		catch (ArgumentException)
		{
			return default(MatchProfileStats);
		}
	}

	public void Stage(bool multiplayer)
	{
		PlayerPrefs.SetString(Key(multiplayer), JsonUtility.ToJson(this));
		AccountSave.Changed();
	}

	public MatchProfileStats WithResult(GameState state, bool home, int margin)
	{
		MatchProfileStats result = this;
		result.games++;
		if (margin > 0)
		{
			result.wins++;
		}
		result.hits += (home ? state.HomeHits : state.AwayHits);
		result.atBats += (home ? state.HomeAtBats : state.AwayAtBats);
		result.pitchingOuts += (home ? state.HomePitchingOuts : state.AwayPitchingOuts);
		result.runsAllowed += (home ? state.AwayScore : state.HomeScore);
		return result;
	}
}

}
