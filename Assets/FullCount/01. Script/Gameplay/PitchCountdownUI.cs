using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class PitchCountdownUI : MonoBehaviour
{
	[SerializeField]
	private Text label;

	[SerializeField]
	private bool renderOnHud = true;

	private GameController game;

	public int DisplayedSeconds { get; private set; }

	public void Configure(Text text)
	{
		label = text;
	}

	private void Awake()
	{
		game = GetComponent<GameController>();
	}

	public void ApplyNetwork(int seconds)
	{
		Show(seconds);
	}

	private void Update()
	{
		if (!NetworkGameSession.IsRemote)
		{
			Show(game.CountdownSeconds);
		}
	}

	private void Show(int seconds)
	{
		DisplayedSeconds = Mathf.Clamp(seconds, 0, 5);
		label.gameObject.SetActive(renderOnHud && DisplayedSeconds > 0);
		label.text = ((DisplayedSeconds > 0) ? DisplayedSeconds.ToString() : "");
	}

	private void OnDisable()
	{
		if (label != null)
		{
			label.gameObject.SetActive(value: false);
		}
	}
}

}
