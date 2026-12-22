using System;
using System.IO;
using UnityEngine;

namespace FullCount {

public sealed class MatchRecordStore
{
	[Serializable]
	public sealed class Record
	{
		public int version = 1;

		public string matchId;

		public string mode;

		public string completedUtc;

		public int homeRuns;

		public int awayRuns;

		public int homeHits;

		public int awayHits;

		public int startingInning;

		public int endingInning;

		public string outcome;

		public bool mercyRule;
	}

	public string DirectoryPath => Path.Combine(Application.persistentDataPath, AccountSave.RecordFolder);

	public void SaveCompleted(Guid matchId, GameState state, GameMode mode)
	{
		Record record = new Record
		{
			matchId = matchId.ToString("N"),
			mode = mode.ToString(),
			completedUtc = DateTime.UtcNow.ToString("O"),
			homeRuns = state.HomeScore,
			awayRuns = state.AwayScore,
			homeHits = state.HomeHits,
			awayHits = state.AwayHits,
			startingInning = state.StartingInning,
			endingInning = state.Inning,
			outcome = ((state.HomeScore == state.AwayScore) ? "Draw" : ((state.HomeScore > state.AwayScore) ? "HomeWin" : "AwayWin")),
			mercyRule = state.EndedByMercyRule
		};
		string text = Path.Combine(DirectoryPath, record.matchId + ".json");
		string text2 = text + ".tmp";
		try
		{
			Directory.CreateDirectory(DirectoryPath);
			if (!File.Exists(text))
			{
				File.WriteAllText(text2, JsonUtility.ToJson(record, prettyPrint: true));
				File.Move(text2, text);
			}
		}
		catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
		{
			Debug.LogWarning("Match record could not be saved: " + ex.Message);
		}
	}
}

}
