using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class BattingPreparationUI : MonoBehaviour
{
	[Header("Component")]
	[SerializeField]
	private BatterPositionController batter;

	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private GameController game;

	[SerializeField]
	private Button left;

	[SerializeField]
	private Button right;

	[SerializeField]
	private Button ready;

	[SerializeField]
	private Text status;

	public void Configure(BatterPositionController position, PlayerController player, GameController controller, Button leftButton, Button rightButton, Button readyButton, Text label)
	{
		batter = position;
		flow = player;
		game = controller;
		left = leftButton;
		right = rightButton;
		ready = readyButton;
		status = label;
	}

	private void OnEnable()
	{
		left.onClick.AddListener(batter.MoveLeft);
		right.onClick.AddListener(batter.MoveRight);
		if (ready != null)
		{
			ready.gameObject.SetActive(value: false);
		}
	}

	private void OnDisable()
	{
		left.onClick.RemoveListener(batter.MoveLeft);
		right.onClick.RemoveListener(batter.MoveRight);
	}

	private void Update()
	{
		left.interactable = batter.CanSelect && batter.SelectedIndex > 0;
		right.interactable = batter.CanSelect && batter.SelectedIndex < 2;
		string text = (new string[3] { "LEFT", "CENTER", "RIGHT" })[batter.SelectedIndex];
		status.text = ((!flow.IsReady) ? "" : (game.IsTimeoutPending ? "!  MISSED PITCH CLOCK" : ((!batter.RequiresReadyInput) ? ("PREDICT " + text) : (batter.IsPrepared ? $"PREDICT {text}  |  READY  |  PITCH CLOCK {game.RemainingPitchTime:F1}" : ("PREDICT " + text + "  |  CHOOSE LANE")))));
	}
}

}

