using UnityEngine;

namespace FullCount {

public static class PlayerProfile
{
	private const string NameKey = "FullCount.Demo.PlayerName";

	public const int NameLimit = 8;

	public static string DisplayName => NormalizeDemoName(PlayerPrefs.GetString(NameKey, ""));

	public static string MatchName(bool home)
	{
		if (TutorialSession.Active) return home ? "COM" : DisplayName;
		if (NetworkGameSession.IsActive)
		{
			if (!home)
			{
				return NetworkGameSession.Instance.AwayPlayerName;
			}
			return NetworkGameSession.Instance.HomePlayerName;
		}
		if (GameModeSelection.IsSingleMatch)
		{
			if (!home)
			{
				return "COM";
			}
			return DisplayName;
		}
		if (home || GameModeSelection.Current != GameMode.Single)
		{
			return null;
		}
		return DisplayName;
	}

	internal static string NormalizeDemoName(string value)
	{
		string text = value?.Trim() ?? "";
		if (text.Length <= 8)
		{
			return text;
		}
		return text[..(char.IsHighSurrogate(text[7]) ? 7 : 8)];
	}

	internal static bool ValidTeamName(string value)
	{
		string text = value?.Trim() ?? "";
		if (text.Length == 0 || text.Length > NameLimit) return false;
		foreach (char c in text)
			if (!char.IsLetterOrDigit(c) && c != ' ') return false;
		return true;
	}

	internal static bool CreateTeam(string value, bool red)
	{
		if (DisplayName.Length != 0 || !ValidTeamName(value)) return false;
		TeamLineup.EnsureLocalRoster();
		Portraits.Red = red;
		PlayerPrefs.SetString(NameKey, value.Trim());
		PlayerPrefs.Save();
		return true;
	}
}

}
