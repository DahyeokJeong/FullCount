using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FullCount {

public sealed class PauseMenuUI : MonoBehaviour
{
	[SerializeField]
	private GameObject panel;

	[SerializeField]
	private Button open;
	internal Button PauseButton => open;

	[SerializeField]
	private Button resume;
    [SerializeField] private Button settingsButton;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private AudioClip matchMusic;

    private void Start() => GameSettingsPanel.PlayMusic(gameObject, matchMusic);
    private void OpenSettings() => settingsPanel.SetActive(true);
    private void HideSettings()
    {
        if (settingsPanel && settingsPanel.activeSelf) settingsPanel.SetActive(false);
    }

	[SerializeField]
	private Button newGame;

	[SerializeField]
	private Button title;

	[SerializeField]
	private GameController game;

	[SerializeField]
	private GameModeController mode;

	private float previousScale = 1f;

	private bool pausedGameTime;

	private Text reservationLabel;
	[SerializeField, Min(1)] internal int pauseLimit = 5;
	[SerializeField, Min(1)] internal float pauseSeconds = 30;
	private System.Guid localMatch;
	private int used;
	private bool pending;
	private double deadline;
	private double suspendedAt = -1;

	private bool systemPause, background, lostFocus;
	private TapGuard toggleGuard;

	private void OnApplicationFocus(bool focused)
	{
		if (!Application.isMobilePlatform) return;
		lostFocus = !focused;
		UpdateSuspension();
	}

	private void OnApplicationPause(bool paused)
	{
		background = paused;
		UpdateSuspension();
	}

	private void UpdateSuspension()
	{
		if (NetworkGameSession.IsActive || !isActiveAndEnabled) return;
		double now = Time.realtimeSinceStartupAsDouble;
		if (!background && !lostFocus)
		{
			if (suspendedAt >= 0 && pausedGameTime) deadline += now - suspendedAt;
			suspendedAt = -1;
			return;
		}
		if (suspendedAt >= 0) return;
		suspendedAt = now;
		if (!game || !panel || IsPaused || Managers.Loading.IsLoading ||
			!Managers.GameState.HasGame || Managers.GameState.IsFinished) return;
		game.GetComponent<PitchInput>()?.Cancel();
		if (TutorialSession.View && (TutorialSession.View.ConfirmingSkip || Time.timeScale == 0f)) return;
		CheckMatch();
		systemPause = true;
		OpenLocalMenu();
	}

	private void CheckMatch()
	{
		if (localMatch == Managers.GameState.MatchId) return;
		localMatch = Managers.GameState.MatchId;
		used = 0;
		pending = false;
	}

	private void TryPause()
	{
		var flow = game.GetComponent<PlayerController>();
		if (!pending || IsPaused || (!TutorialSession.Active && (!flow.IsReady || flow.RollingSlots || flow.ReturningToPlay ||
			flow.EffectsPreview || game.GetComponent<PitchInput>().IsCharging))) return;
		if (!TutorialSession.Active) used++;
		else game.GetComponent<PitchInput>().Cancel();
		OpenLocalMenu();
	}

	private void OpenLocalMenu()
	{
		pending = false;
		deadline = Time.realtimeSinceStartupAsDouble + pauseSeconds;
		previousScale = Time.timeScale;
		IsPaused = pausedGameTime = true;
		Time.timeScale = 0f;
		panel.transform.SetAsLastSibling();
		panel.SetActive(true);
	}

	private void Status(bool queued, int left, double seconds)
	{
		ShowReservation(queued || IsPaused || left <= 0);
		if (!reservationLabel || !reservationLabel.gameObject.activeSelf) return;
		var rect = reservationLabel.rectTransform;
		var parent = IsPaused ? panel.transform : open.transform;
		if (rect.parent != parent) rect.SetParent(parent, false);
		rect.anchorMin = rect.anchorMax = new Vector2(.5f, IsPaused ? 1f : 0f);
		rect.anchoredPosition = new Vector2(0, IsPaused ? -32 : -18);
		rect.sizeDelta = new Vector2(300,34);
		reservationLabel.text = IsPaused ? $"남은 정지 {left}회   /   {Mathf.Max(0, Mathf.CeilToInt((float)seconds))}초" :
			queued ? $"일시정지 예약  {left}회" : "정지 횟수 소진";
	}

	[SerializeField]
	private Button quit;

	[SerializeField]
	private Button close;

	[SerializeField]
	private Button cancelForfeit;

	[SerializeField]
	private Button confirmForfeit;

	[SerializeField]
	private GameObject forfeitConfirmation;

	public static bool IsPaused { get; private set; }

	public void ConfigureQuit(Button button)
	{
		quit = button;
	}

	public void Configure(GameObject root, Button pauseButton, Button resumeButton, Button newGameButton, Button titleButton, GameController controller, GameModeController modes)
	{
		panel = root;
		open = pauseButton;
		resume = resumeButton;
		newGame = newGameButton;
		title = titleButton;
		game = controller;
		mode = modes;
	}

	private void OnEnable()
	{
		if (TutorialSession.Active)
		{
			newGame.gameObject.SetActive(false);
			if (quit) quit.gameObject.SetActive(false);
			var text = title.GetComponentInChildren<Text>(true);
			if (text) text.text = "건너뛰기";
		}
		open.onClick.AddListener(Toggle);
		resume.onClick.AddListener(Resume);
        if (settingsButton) settingsButton.onClick.AddListener(OpenSettings);
		newGame.onClick.AddListener(NewGame);
		title.onClick.AddListener(RequestForfeit);
		if (close != null)
		{
			close.onClick.AddListener(Resume);
		}
		if (cancelForfeit != null)
		{
			cancelForfeit.onClick.AddListener(CancelForfeit);
		}
		if (confirmForfeit != null)
		{
			confirmForfeit.onClick.AddListener(ConfirmForfeit);
		}
		if (quit != null)
		{
			quit.onClick.AddListener(Quit);
		}
		HideSettings();
		panel.SetActive(false);
	}

	private void OnDisable()
	{
		open.onClick.RemoveListener(Toggle);
		resume.onClick.RemoveListener(Resume);
        if (settingsButton) settingsButton.onClick.RemoveListener(OpenSettings);
		newGame.onClick.RemoveListener(NewGame);
		title.onClick.RemoveListener(RequestForfeit);
		if (close != null)
		{
			close.onClick.RemoveListener(Resume);
		}
		if (cancelForfeit != null)
		{
			cancelForfeit.onClick.RemoveListener(CancelForfeit);
		}
		if (confirmForfeit != null)
		{
			confirmForfeit.onClick.RemoveListener(ConfirmForfeit);
		}
		if (quit != null)
		{
			quit.onClick.RemoveListener(Quit);
		}
		CloseMenu();
		if (reservationLabel != null)
		{
			reservationLabel.gameObject.SetActive(value: false);
		}
	}

	public void Quit()
	{
		CloseMenu();
		NetworkManager singleton = NetworkManager.singleton;
		if (singleton != null)
		{
			if (NetworkServer.active)
			{
				singleton.StopHost();
			}
			else if (NetworkClient.active)
			{
				singleton.StopClient();
			}
		}
		Application.Quit();
	}

	private void Update()
	{
		if (NetworkGameSession.IsActive)
		{
			NetworkGameSession instance = NetworkGameSession.Instance;
			IsPaused = instance.MatchPaused;
			if (!IsPaused) HideSettings();
            panel.SetActive(IsPaused);
			if (!IsPaused)
			{
				CancelForfeit();
			}
			Status(instance.PausePending, instance.PausesLeft, instance.PauseRemaining);
		}
		else
		{
			CheckMatch();
			if (Managers.GameState.IsFinished) pending = false;
			TryPause();
			double left = deadline - Time.realtimeSinceStartupAsDouble;
			if (suspendedAt >= 0 || TutorialSession.Active) { ShowReservation(false); return; }
			if (systemPause) ShowReservation(false);
			else
			{
				if (pausedGameTime && left <= 0) CloseMenu();
				Status(pending, pauseLimit - used, left);
			}
		}
		if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
		{
			Toggle();
		}
	}

	public void Toggle()
	{
		if (suspendedAt >= 0 || !toggleGuard.Accept()) return;
		if (TutorialSession.View && TutorialSession.View.ConfirmingSkip) return;
		if (IsPaused && settingsPanel && settingsPanel.activeSelf) { HideSettings(); return; }
        if(IsPaused && TryGetComponent<SubstitutionMenu>(out var menu) && menu.CloseIfOpen())return;
        if (!IsPaused && Managers.GameState.IsFinished)
		{
			return;
		}
		if (forfeitConfirmation != null && forfeitConfirmation.activeSelf)
		{
			CancelForfeit();
		}
		else if (NetworkGameSession.IsActive)
		{
			NetworkGameSession instance = NetworkGameSession.Instance;
			if (instance.MatchPaused)
			{
				Resume();
			}
			else if (!instance.PausePending)
			{
				NetworkGameSession.Route(GameNetworkAction.PauseRequest);
			}
		}
		else if (IsPaused)
		{
			Resume();
		}
		else
		{
			CheckMatch();
			if (used >= pauseLimit || pending) return;
			pending = true;
			TryPause();
		}
	}

	public void Resume()
	{
		if (NetworkGameSession.IsActive)
		{
			NetworkGameSession.Route(GameNetworkAction.PauseResume);
		}
		else
		{
			CloseMenu();
		}
	}

	private void CloseMenu()
	{
		systemPause = false;
		suspendedAt = -1;
		pending = false;
		if (IsPaused && pausedGameTime)
		{
			Time.timeScale = previousScale;
		}
		GetComponent<SubstitutionMenu>()?.CloseIfOpen();
        IsPaused = false;
		pausedGameTime = false;
		CancelForfeit();
		if (panel != null)
		{
			HideSettings();
			panel.SetActive(false);
		}
	}

	internal void RestoreDeferredTimeScale(float slow, float normal)
	{
		if (pausedGameTime && Mathf.Approximately(previousScale, slow))
		{
			previousScale = normal;
		}
	}

	private void NewGame()
	{
		if (!IsPaused || Managers.Loading.IsLoading) return;
		if (!NetworkGameSession.Route(GameNetworkAction.NewGame))
		{
			CloseMenu();
			game.NewGame();
		}
	}

	private void ConfirmForfeit()
	{
		if (!IsPaused || Managers.Loading.IsLoading) return;
		CloseMenu();
		mode.ReturnToLobby();
	}

	private void RequestForfeit()
	{
		if(TutorialSession.Active){TutorialSession.View.AskSkip();return;}
		if (forfeitConfirmation != null)
		{
			forfeitConfirmation.SetActive(value: true);
		}
		else
		{
			ConfirmForfeit();
		}
	}

	private void CancelForfeit()
	{
		if (forfeitConfirmation != null && forfeitConfirmation.activeSelf)
		{
			forfeitConfirmation.SetActive(value: false);
		}
	}

	private void ShowReservation(bool visible)
	{
		if (reservationLabel == null && visible)
		{
			GameObject gameObject = new GameObject("Pause_Reservation", typeof(RectTransform), typeof(Text), typeof(Outline));
			RectTransform obj = (RectTransform)gameObject.transform;
			obj.SetParent(open.transform, worldPositionStays: false);
			Vector2 anchorMin = (obj.anchorMax = new Vector2(0.5f, 0f));
			obj.anchorMin = anchorMin;
			obj.anchoredPosition = new Vector2(0f, -18f);
			obj.sizeDelta = new Vector2(180f, 34f);
			reservationLabel = gameObject.GetComponent<Text>();
			reservationLabel.font = panel.GetComponentInChildren<Text>(includeInactive: true)?.font ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			reservationLabel.text = "일시정지 예약";
			reservationLabel.color = new Color32(byte.MaxValue, 237, 201, byte.MaxValue);
			reservationLabel.alignment = TextAnchor.MiddleCenter;
			reservationLabel.fontSize = 19;
			reservationLabel.raycastTarget = false;
		}
		if (reservationLabel != null)
		{
			reservationLabel.gameObject.SetActive(visible);
		}
	}
}

}
