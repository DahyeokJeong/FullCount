using UnityEngine;

namespace FullCount {

public static class PlayerProfile
{
	private static string NameKey => AccountSave.Key("FullCount.Demo.PlayerName");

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

    internal const int PlayerNameLimit = 4;
    // Match short or ambiguous abbreviations only as a whole name.
    private static readonly string[] BlockedParts = {
        "시발","씨발","시팔","씨팔","씹","좆","존나","병신","븅신","개새끼","개새기",
        "지랄","미친놈","미친년","꺼져","엿먹","새끼","ㅅㅂ","ㅆㅂ","ㅂㅅ","ㅈㄹ",
        "FUCK","SHIT","CUNT","DICK","PISS","FUK","FCK"
    };

    internal static bool BlockedName(string value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        var key = new System.Text.StringBuilder();
        foreach (char c in value.ToUpperInvariant())
        {
            if (char.IsLetter(c)) key.Append(c);
        }
        string word = key.ToString();
        foreach (var part in BlockedParts)
            if (word.Contains(part)) return true;
        return word=="ㅗ" || word=="ㅈㅅㄲ" || word=="ASS";
    }

    internal static string PlayerName(string value) => CheckedName(value, PlayerNameLimit);

    private static string CheckedName(string value, int limit)
    {
        if (string.IsNullOrEmpty(value) || value.Length > limit) return "";
        foreach (char c in value)
            if (!char.IsLetterOrDigit(c) && c != ' ') return "";
        if (BlockedName(value)) return "";
        var name = value.Normalize(System.Text.NormalizationForm.FormKC).Trim();
        if (name.Length > limit || BlockedName(name)) return "";
        foreach (char c in name)
            if ((!char.IsLetterOrDigit(c) && c != ' ') || (c >= '\u1100' && c <= '\u11ff')) return "";
        return name;
    }

    internal static bool ValidTeamName(string value) => CheckedName(value, NameLimit).Length > 0;

    // Keep the original save key for existing teams and mask only the public name.
    internal static string PublicTeamName(string value) =>
        ValidTeamName(value) ? value.Trim() : "야구팀";

	internal static bool CreateTeam(string value, byte uniform)
	{
		if (DisplayName.Length != 0 || !ValidTeamName(value)) return false;
		TeamLineup.EnsureLocalRoster();
		Portraits.Uniform = uniform;
		PlayerPrefs.SetString(NameKey, value.Trim());
		PlayerPrefs.Save();
		AccountSave.Changed();
		return true;
	}
}

}
