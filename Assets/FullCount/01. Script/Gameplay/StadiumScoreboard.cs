using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class StadiumScoreboard : MonoBehaviour
{
	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private PlayResultDisplay results;

	[SerializeField]
	private Text homeName;

	[SerializeField]
	private Text awayName;

	[SerializeField]
	private Text[] homeInnings;

	[SerializeField]
	private Text[] awayInnings;

	[SerializeField]
	private Text homeRuns;

	[SerializeField]
	private Text awayRuns;

	[SerializeField]
	private Text homeHits;

	[SerializeField]
	private Text awayHits;

	[SerializeField]
	private Text inning;

	[SerializeField]
	private Text pitchSpeed;

	[SerializeField]
	private Text resultText;

	[SerializeField]
	private Image resultImage;

	[SerializeField]
	private Image[] balls;

	[SerializeField]
	private Image[] strikes;

	[SerializeField]
	private Image[] outs;

	[SerializeField]
	private Image[] bases;

	[SerializeField]
	private Text[] homeBatterMarkers;

	[SerializeField]
	private Text[] awayBatterMarkers;

	[SerializeField]
	private Color amber = new Color32(byte.MaxValue, 188, 78, byte.MaxValue);

	[SerializeField]
	private Color inactive = new Color32(34, 29, 24, byte.MaxValue);

	[SerializeField]
	private Color screen = new Color32(18, 20, 23, byte.MaxValue);

	private GameStateManager stateManager;

	private GameState state;

	private float lastPitchSpeed = -1f;

	private bool hadPitch;

	private void OnEnable()
	{
		Managers.Initialize();
		stateManager = Managers.GameState;
		stateManager.DisplayedStateChanged += RefreshScore;
		RefreshScore(stateManager.DisplayedState);
	}

	private void Start()
	{
        if (NetworkGameSession.IsActive && gameObject.scene.name == "GameScene")
        {
            DrawRoster(true, null);
            DrawRoster(false, null);
        }
		else if (!NetworkGameSession.IsActive && (GameModeSelection.IsSingleMatch || gameObject.scene.name == "LobbyScene"))
			if (!TutorialSession.Active) ShowLineup(TeamLineup.Load());
	}

	internal void SetAwayPitcher(string name)
    {
        if (awayBatterMarkers == null || awayBatterMarkers.Length == 0 || !awayBatterMarkers[0]) return;
        var label = awayBatterMarkers[0].transform.parent.parent.Find("Pitcher/Player_Name");
        if (label && label.TryGetComponent<Text>(out var text)) text.text = name;
    }

    internal string AwayName(int slot)
	{
		if (awayBatterMarkers == null || awayBatterMarkers.Length == 0 || !awayBatterMarkers[0]) return null;
		var root = awayBatterMarkers[0].transform.parent.parent;
		var row = root.Find(slot == 9 ? "Pitcher" : "Batter_" + (slot+1));
		return row ? row.Find("Player_Name")?.GetComponent<Text>()?.text : null;
	}

	public void ShowLineup(TeamLineup team)
	{
        DrawRoster(!TutorialSession.Active, team);
    }

    private void DrawRoster(bool home, TeamLineup team)
    {
		var markers = home ? homeBatterMarkers : awayBatterMarkers;
		if (markers == null || markers.Length < 9 || !markers[0]) return;
		var root = markers[0].transform.parent.parent;
		for (int i = 0; i < 10; i++)
		{
			var row = root.Find(i == 9 ? "Pitcher" : "Batter_" + (i+1));
			var label = row ? row.Find("Player_Name")?.GetComponent<Text>() : null;
			if (!label) continue;
			label.resizeTextForBestFit = true;
			label.resizeTextMinSize = 10;
			label.resizeTextMaxSize = 28;
			label.text = team == null ? NetworkGameSession.Instance.MatchPlayer(home,i) : team.players[i].name;
		}
	}

	private void OnDisable()
	{
		if (stateManager != null)
		{
			stateManager.DisplayedStateChanged -= RefreshScore;
		}
	}

	public void SetTeamNames(string home, string away)
	{
		SetText(homeName, home);
		SetText(awayName, away);
	}

	public void SetResultArtwork(Sprite artwork)
	{
		resultImage.sprite = artwork;
		resultImage.enabled = artwork != null;
	}

	private void RefreshScore(GameState next)
	{
		if (next == null)
		{
			return;
		}
		string value = PlayerProfile.MatchName(home: true);
		string value2 = PlayerProfile.MatchName(home: false);
		if (!string.IsNullOrEmpty(value))
		{
			SetText(homeName, value);
		}
		if (!string.IsNullOrEmpty(value2))
		{
			SetText(awayName, value2);
		}
		if (state == null || next.CompletedPlays < state.CompletedPlays)
		{
			lastPitchSpeed = -1f;
			SetText(pitchSpeed, "");
		}
		bool num = state == null || next.CompletedPlays != state.CompletedPlays || next.StartingInning != state.StartingInning || next.Inning != state.Inning || next.IsTop != state.IsTop || next.IsFinished != state.IsFinished;
		state = next;
		if (num)
		{
			for (int i = 0; i < homeInnings.Length; i++)
			{
				SetText(homeInnings[i], state.RunsInInning(i + 1, away: false)?.ToString() ?? "");
			}
			for (int j = 0; j < awayInnings.Length; j++)
			{
				SetText(awayInnings[j], state.RunsInInning(j + 1, away: true)?.ToString() ?? "");
			}
			SetText(homeRuns, state.HomeScore.ToString());
			SetText(awayRuns, state.AwayScore.ToString());
			SetText(homeHits, state.HomeHits.ToString());
			SetText(awayHits, state.AwayHits.ToString());
			SetText(inning, state.Inning + (state.IsTop ? "회 초" : "회 말"));
			SetLamps(balls, state.Balls);
			SetLamps(strikes, state.Strikes);
			SetLamps(outs, state.Outs);
			SetBatterMarker(homeBatterMarkers, (!state.IsFinished && !state.IsTop) ? state.HomeCompletedBatters : (-1));
			SetBatterMarker(awayBatterMarkers, (!state.IsFinished && state.IsTop) ? state.AwayCompletedBatters : (-1));
			bases[0].color = (state.FirstBase ? amber : screen);
			bases[1].color = (state.SecondBase ? amber : screen);
			bases[2].color = (state.ThirdBase ? amber : screen);
		}
	}

	private static void SetBatterMarker(Text[] markers, int batters)
	{
		if (markers != null && markers.Length != 0)
		{
			int num = ((batters < 0) ? (-1) : (batters % markers.Length));
			for (int i = 0; i < markers.Length; i++)
			{
				SetText(markers[i], (i == num) ? "●" : "");
			}
		}
	}

	private void LateUpdate()
	{
		if (flow.HasPitchReviewLocation && (!hadPitch || lastPitchSpeed != flow.PitchReviewSpeed))
		{
			lastPitchSpeed = flow.PitchReviewSpeed;
			SetText(pitchSpeed, lastPitchSpeed.ToString("0.0", CultureInfo.InvariantCulture) + " km/h");
		}
		hadPitch = flow.HasPitchReviewLocation;
		string value = "";
		if (results.IsShowingHalfInningChange)
		{
			value = "공수교대";
		}
		else if (results.IsShowing)
		{
			GameState gameState = stateManager.State;
			value = ((gameState == null || !gameState.IsFinished) ? (flow.LastResult.HasValue ? PlayResultDisplay.Caption(flow.LastResult.Value) : "") : (gameState.EndedByMercyRule ? "콜드게임" : "경기 종료"));
		}
		SetText(resultText, value);
	}

	private void SetLamps(Image[] lamps, int count)
	{
		for (int i = 0; i < lamps.Length; i++)
		{
			lamps[i].color = ((i < count) ? amber : inactive);
		}
	}

	private static void SetText(Text label, string value)
	{
		if (label.text != value)
		{
			label.text = value;
		}
	}
}

}

