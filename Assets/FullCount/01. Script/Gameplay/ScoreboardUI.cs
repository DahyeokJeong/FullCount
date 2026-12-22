using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class ScoreboardUI : MonoBehaviour
{
	[Header("Component")]
	[SerializeField]
	private Text display;

	[SerializeField]
	private Button newGameButton;

	[SerializeField]
	private GameController controller;

	[Header("PlayerCanvas scoreboard")]
	[SerializeField]
	private TMP_Text homeScore;

	[Header("PlayerCanvas scoreboard")]
	[SerializeField]
	private TMP_Text awayScore;

	[Header("PlayerCanvas scoreboard")]
	[SerializeField]
	private TMP_Text inning;

	[SerializeField]
	private Text homeScoreText;

	[SerializeField]
	private Text awayScoreText;

	[SerializeField]
	private Text inningText;

	[SerializeField]
	private Text homePlayerName;

	[SerializeField]
	private Text awayPlayerName;

	[SerializeField]
	private Image inningArrow;

	[SerializeField]
	private Image[] ballLights;

	[SerializeField]
	private Image[] strikeLights;

	[SerializeField]
	private Image[] outLights;

	[SerializeField]
	private Image[] bases;

	[SerializeField]
	private Sprite countOn;

	[SerializeField]
	private Sprite countOff;

	[SerializeField]
	private Sprite topArrow;

	[SerializeField]
	private Sprite bottomArrow;

	[SerializeField]
	private Color baseOccupied = new Color32(byte.MaxValue, 180, 0, byte.MaxValue);

	[SerializeField]
	private Color baseEmpty = new Color32(68, 71, 77, byte.MaxValue);

	public void Configure(Text text, Button button, GameController game)
	{
		display = text;
		newGameButton = button;
		controller = game;
	}

	public void ConfigureDetailed(TMP_Text home, TMP_Text away, TMP_Text inningText, Image arrow, Image[] ballImages, Image[] strikeImages, Image[] outImages, Image[] baseImages, Sprite on, Sprite off, Sprite top, Sprite bottom)
	{
		homeScore = home;
		awayScore = away;
		inning = inningText;
		inningArrow = arrow;
		ballLights = ballImages;
		strikeLights = strikeImages;
		outLights = outImages;
		bases = baseImages;
		countOn = on;
		countOff = off;
		topArrow = top;
		bottomArrow = bottom;
	}

	private void OnEnable()
	{
		Managers.GameState.DisplayedStateChanged += Refresh;
		if (newGameButton != null)
		{
			newGameButton.onClick.AddListener(NewGame);
		}
		Refresh(Managers.GameState.DisplayedState);
	}

	private void OnDisable()
	{
		if (Managers.IsInitialized)
		{
			Managers.GameState.DisplayedStateChanged -= Refresh;
		}
		if (newGameButton != null)
		{
			newGameButton.onClick.RemoveListener(NewGame);
		}
	}

	private void NewGame()
	{
		if (controller != null)
		{
			controller.NewGame();
		}
	}

	private void Refresh(GameState state)
	{
		if (state == null)
		{
			return;
		}
		ApplyName(homePlayerName, home: true);
		ApplyName(awayPlayerName, home: false);
		ShowScore(state);
		if (inning != null)
		{
			inning.text = state.Inning.ToString();
		}
		if (inningText != null)
		{
			inningText.text = state.Inning.ToString();
		}
		if (inningArrow != null)
		{
			inningArrow.sprite = (state.IsTop ? topArrow : bottomArrow);
		}
		Lights(ballLights, state.Balls, new Color32(66, 234, 72, byte.MaxValue));
		Lights(strikeLights, state.Strikes, new Color32(byte.MaxValue, 180, 20, byte.MaxValue));
		Lights(outLights, state.Outs, new Color32(241, 60, 66, byte.MaxValue));
		if (bases != null && bases.Length == 3)
		{
			bool[] array = new bool[3] { state.FirstBase, state.SecondBase, state.ThirdBase };
			for (int i = 0; i < 3; i++)
			{
				if (bases[i] != null)
				{
					bases[i].color = (array[i] ? baseOccupied : baseEmpty);
				}
			}
		}
		if (!(display == null))
		{
			display.text = string.Format("HOME  {0}     AWAY  {1}     {2}  {3}\n", state.HomeScore, state.AwayScore, state.IsTop ? "TOP" : "BOTTOM", state.Inning) + string.Format("BALL {0}   STRIKE {1}   OUT {2}      BASES: 1[{3}] 2[{4}] 3[{5}]", state.Balls, state.Strikes, state.Outs, state.FirstBase ? "X" : " ", state.SecondBase ? "X" : " ", state.ThirdBase ? "X" : " ");
		}
	}

	private static void ApplyName(Text label, bool home)
	{
		if (!(label == null))
		{
			string text = PlayerProfile.MatchName(home);
			if (!string.IsNullOrEmpty(text) && label.text != text)
			{
				label.text = text;
			}
		}
	}

	private void ShowScore(GameState state)
	{
		if (homeScore != null)
		{
			homeScore.text = state.HomeScore.ToString();
		}
		if (awayScore != null)
		{
			awayScore.text = state.AwayScore.ToString();
		}
		if (homeScoreText != null)
		{
			homeScoreText.text = state.HomeScore.ToString();
		}
		if (awayScoreText != null)
		{
			awayScoreText.text = state.AwayScore.ToString();
		}
	}

	private void Lights(Image[] lights, int count, Color color)
	{
		if (lights == null)
		{
			return;
		}
		for (int i = 0; i < lights.Length; i++)
		{
			if (lights[i] != null)
			{
				lights[i].sprite = ((i < count) ? countOn : countOff);
				lights[i].color = ((i < count) ? color : Color.white);
			}
		}
	}
}

}
