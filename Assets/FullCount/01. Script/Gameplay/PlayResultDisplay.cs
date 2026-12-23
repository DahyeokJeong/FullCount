using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

[RequireComponent(typeof(PlayerController))]
public sealed class PlayResultDisplay : MonoBehaviour
{
	[SerializeField]
	private Text label;

	[SerializeField]
	private GameObject rollFastForwardHud;
	private Text rollSpeedLabel;

	[SerializeField]
	private PitchResultHud pitchResultHud;

	[SerializeField]
	[Min(0.1f)]
	private float displaySeconds = 4f;

	[SerializeField]
	[Min(0.1f)]
	private float halfInningChangeSeconds = 2.4f;

	[SerializeField]
	[Min(0f)]
	private float maximumSettleWait = 15f;

	[SerializeField]
	private GameObject resultPreviewPanel;

	[SerializeField]
	private GameObject[] previewHiddenButtons;

	[SerializeField]
	private Text previewToggleLabel;

	[SerializeField]
	private Text testRoleLabel;

	[SerializeField]
	private GameObject testHitterUI;

	[SerializeField]
	private RectTransform previewWipe;

	[SerializeField]
	private RectTransform previewWipeLogo;

	[SerializeField]
	private GameObject runnerModel;

	[SerializeField]
	private Transform pitcherModel;

	[SerializeField]
	[Min(0.1f)]
	private float previewWipeSeconds = 2f;

	private PlayerController flow;

	private GameController game;

	private PinballBall ball;

	private PlayResultPresentation presentation;

	private bool hidePitchHudForPreview;

	private DoublePlayRoulette outcomeRoulette;

	private const float PitchReviewExtraSeconds = 2f;

	internal static float ResultHoldSeconds(PlayResult? result, float display, float minimum, bool rear)
	{
		float rearHold = rear ? 2f : 0f;
		if (PitchResultHud.IsPitchCall(result))
			return Mathf.Max(minimum, (display + PitchReviewExtraSeconds + rearHold) * .5f);
		return Mathf.Max(minimum, display + rearHold);
	}

	private float settleTime;

	private float shownAt;

	private float previewUntil;

	private GameState previewWalkOff;

	private Sequence previewWipeSequence;

	private DoublePlayRoulette previewRoulette;

	private Image previewWipeCover;

	private bool[] originalArrowStates;

	private bool previewEnabled;
    private bool scoreTest;

	private bool testPitcher;

	private float previewEnabledAt;

	private bool returningToPlay;
	private System.Action pendingCut;
	private float wipeAge;

	private bool receivedReturn;

	private bool finalWipe;

	private FieldCameraDirector returnCamera;

	[SerializeField]
	private MatchResultPanel matchResult;

	internal bool IsReturningToPlay => returningToPlay;

	internal float NetworkLogoElapsed
	{
		get
		{
			if (!returningToPlay || finalWipe || previewWipeSequence == null)
			{
				return -1f;
			}
			return previewWipeSequence.Elapsed();
		}
	}

	public bool IsShowing { get; private set; }

	public bool IsShowingHalfInningChange { get; private set; }

	private bool PreviewAvailable
	{
		get
		{
			if (Application.isEditor && resultPreviewPanel != null && (GameModeSelection.Current == GameMode.Single || testPitcher))
			{
				return !NetworkGameSession.IsActive;
			}
			return false;
		}
	}

	internal bool PreviewPanelActive
	{
		get
		{
			if (scoreTest) return true;
			if (PreviewAvailable)
			{
				return previewEnabled;
			}
			return false;
		}
	}

	public void ApplyNetwork(bool show, PlayResult? result, bool halfInningChange = false)
	{
		if (matchResult != null && matchResult.IsShowing)
		{
			return;
		}
		bool flag = show && !IsShowing;
		bool flag2 = show && halfInningChange && !IsShowingHalfInningChange;
		IsShowing = show;
		IsShowingHalfInningChange = halfInningChange;
		if(!halfInningChange && broadcast && broadcast.change.activeSelf)broadcast.NextBatters(false);
		if (!show)
		{
			presentation?.Clear();
		}
		if (label != null)
		{
			label.gameObject.SetActive(show);
		}
		if (show)
		{
			if (flag)
			{
				shownAt = Time.time;
			}
			if (label != null)
			{
				label.text = (halfInningChange ? "공수교대" : ResultCaption(result));
			}
			if (flag2)
			{
				ShowHalfInningChange();
			}
			else if (flag && !halfInningChange)
			{
				presentation?.Show(result);
			}
		}
	}

	private static string ResultCaption(PlayResult? result)
	{
		if (!result.HasValue)
		{
			return "판정 없음 · 재투구";
		}
		return Caption(result.Value);
	}

	public void Configure(Text text)
	{
		label = text;
	}

	private void Awake()
	{
		broadcast=GetComponent<BroadcastOverlay>();
		flow = GetComponent<PlayerController>();
		game = GetComponent<GameController>();
		ball = UnityEngine.Object.FindFirstObjectByType<PinballBall>();
		if (label == null)
		{
			Text[] array = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (Text text in array)
			{
				if (!(text.gameObject.scene != base.gameObject.scene) && !(text.gameObject.name != "Play_Result_Text"))
				{
					label = text;
					break;
				}
			}
		}
		if (label != null)
		{
			presentation = new PlayResultPresentation(label, VfxManager.For(base.gameObject), runnerModel, pitcherModel, GetComponent<OccupiedBaseModels>(), GetComponent<TeamUniforms>());
		}
		outcomeRoulette = GetComponent<DoublePlayRoulette>();
		if (resultPreviewPanel != null)
		{
			resultPreviewPanel.SetActive(value: false);
		}
		if (previewToggleLabel != null)
		{
			previewToggleLabel.transform.parent.gameObject.SetActive(PreviewAvailable);
		}
		if (testRoleLabel != null)
		{
			testRoleLabel.transform.parent.gameObject.SetActive(PreviewAvailable);
		}
	}

	public void ToggleTestRole()
	{
		if (PreviewAvailable && !(testRoleLabel == null) && !(testHitterUI == null) && !returningToPlay && !PauseMenuUI.IsPaused && !game.IsFinished)
		{
			StopPreviewWipe();
			Clear();
			GetComponent<DemoAutoPitcher>().StopPractice();
			testPitcher = !testPitcher;
			GameModeSelection.Current = (testPitcher ? GameMode.PitchingTest : GameMode.Single);
			flow.Preparation?.ResetSelection();
			flow.ResetPlay();
			testHitterUI.SetActive(!testPitcher);
			testRoleLabel.text = (testPitcher ? "투수 UI" : "타자 UI");
			UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>()?.ResetPreviewRoleShot();
		}
	}

	public void ToggleResultPreview()
	{
		if (PreviewAvailable && !returningToPlay)
		{
			SetResultPreview(!previewEnabled);
		}
	}

	private void SetResultPreview(bool enabled)
	{
		if (previewEnabled == enabled)
		{
			return;
		}
		previewEnabled = enabled;
        if (!enabled) scoreTest = false;
		if (resultPreviewPanel != null)
		{
			resultPreviewPanel.SetActive(enabled);
		}
		if (enabled)
		{
			previewEnabledAt = Time.time;
			originalArrowStates = new bool[previewHiddenButtons.Length];
			for (int i = 0; i < previewHiddenButtons.Length; i++)
			{
				if (!(previewHiddenButtons[i] == null))
				{
					originalArrowStates[i] = previewHiddenButtons[i].activeSelf;
					previewHiddenButtons[i].SetActive(value: false);
				}
			}
			GetComponent<PitchInput>()?.Cancel();
		}
		else
		{
			StopPreviewWipe();
			Clear();
			UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>()?.ResetPreviewRoleShot();
			flow.Preparation?.DelayPitchClock(Time.time - previewEnabledAt);
			for (int j = 0; j < previewHiddenButtons.Length; j++)
			{
				if (previewHiddenButtons[j] != null)
				{
					previewHiddenButtons[j].SetActive(originalArrowStates[j]);
				}
			}
		}
		if (previewToggleLabel != null)
		{
			previewToggleLabel.text = (enabled ? "디버그 ON" : "디버그 OFF");
		}
		if (flow.IsReady)
		{
			flow.RefreshPreparation();
		}
	}

	public void PreviewResult(int value)
	{
		if (PreviewPanelActive && presentation != null)
		{
			StopPreviewWipe();
			Clear();
			label.text = Caption((PlayResult)value);
			label.gameObject.SetActive(value: true);
			presentation.Show((PlayResult)value, preview: true);
			hidePitchHudForPreview = value == 10;
			previewUntil = Time.unscaledTime + Mathf.Max(displaySeconds, presentation.MinimumDuration);
		}
	}

	public void PreviewCameraTransition()
	{
		if (PreviewPanelActive)
		{
			FieldCameraDirector fieldCameraDirector = UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>();
			if (!(fieldCameraDirector == null))
			{
				StopPreviewWipe();
				Clear();
				PlayLogo(fieldCameraDirector.TogglePreviewRoleShot, unscaled: true);
			}
		}
	}

	private bool PlayLogo(Action atCut, bool unscaled)
	{
		if (previewWipe == null || previewWipeLogo == null || !(previewWipe.parent is RectTransform { rect: { size: var size } }))
		{
			return false;
		}
		if (size.x <= 0f || size.y <= 0f)
		{
			return false;
		}
		Sprite sprite = previewWipeLogo.GetComponent<Image>()?.sprite;
		if (sprite == null)
		{
			return false;
		}
		previewWipe.SetAsLastSibling();
		float num = sprite.rect.width / sprite.rect.height;
		float num2 = Mathf.Min(size.x * 0.72f / num, size.y * 0.78f);
		Vector2 sizeDelta = new Vector2(num2 * num, num2);
		previewWipeLogo.sizeDelta = sizeDelta;
		if (previewWipeCover == null)
		{
			GameObject gameObject = new GameObject("Camera Cut Cover", typeof(RectTransform), typeof(Image));
			gameObject.transform.SetParent(previewWipe, worldPositionStays: false);
			gameObject.transform.SetAsFirstSibling();
			previewWipeCover = gameObject.GetComponent<Image>();
			previewWipeCover.raycastTarget = false;
		}
		previewWipeCover.rectTransform.sizeDelta = new Vector2(size.x * 3f, size.y * 1.02f);
		previewWipeCover.color = new Color32(6, 20, 36, 0);
		previewWipeLogo.localScale = Vector3.one * 0.28f;
		float num3 = size.x * 0.93f;
		previewWipe.anchoredPosition = Vector2.right * num3;
		previewWipe.gameObject.SetActive(value: true);
		float num4 = previewWipeSeconds * 0.46f;
		float num5 = previewWipeSeconds * 0.08f;
		float atPosition = previewWipeSeconds * 0.5f;
		pendingCut = atCut;
		wipeAge = 0;
		previewWipeSequence = DOTween.Sequence().SetUpdate(unscaled);
		previewWipeSequence.Append(MoveLogo(0f, num4, Ease.OutQuad));
		previewWipeSequence.Join(previewWipeLogo.DOScale(1.12f, num4).SetEase(Ease.InOutSine));
		previewWipeSequence.AppendInterval(num5);
		previewWipeSequence.Append(MoveLogo(0f - num3, num4, Ease.InQuad));
		previewWipeSequence.Join(previewWipeLogo.DOScale(0.28f, num4).SetEase(Ease.InOutSine));
		float num6 = previewWipeSeconds * 0.08f;
		previewWipeSequence.Insert(num4 - num6, previewWipeCover.DOFade(1f, num6).SetEase(Ease.InOutSine));
		previewWipeSequence.Insert(num4 + num5, previewWipeCover.DOFade(0f, num6).SetEase(Ease.InOutSine));
		previewWipeSequence.InsertCallback(atPosition, delegate
		{
			RunCutOnce();
		});
		previewWipeSequence.OnComplete(delegate
		{
			previewWipeSequence = null;
			previewWipe.gameObject.SetActive(value: false);
			FinishReturn();
		});
		return true;
		Tween MoveLogo(float x, float duration, Ease ease)
		{
			return DOTween.To(() => previewWipe.anchoredPosition, delegate(Vector2 value)
			{
				previewWipe.anchoredPosition = value;
			}, Vector2.right * x, duration).SetEase(ease);
		}
	}

	private void AdvancePlay(bool halfInning)
	{
		if(halfInning && broadcast)broadcast.NextBatters(false);
		if (!UsesPocketTransition() || PreviewPanelActive)
		{
			flow.ResetPlay();
			return;
		}
		returnCamera = UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>();
		returningToPlay = true;
		if (!PlayLogo(delegate
		{
			flow.ResetPlay();
			returnCamera?.CutToReadyForLogo();
		}, unscaled: false))
		{
			FinishReturn();
			flow.ResetPlay();
		}
		else
		{
			returnCamera?.HoldForLogoReturn();
		}
	}

	private bool UsesPocketTransition()
	{
		bool flag = flow.ResultFromFieldPocket;
		if (flag)
		{
			bool flag2;
			switch (flow.LastResult)
			{
			case PlayResult.Out:
			case PlayResult.Foul:
			case PlayResult.Single:
			case PlayResult.Double:
			case PlayResult.Triple:
			case PlayResult.HomeRun:
			case PlayResult.DoublePlay:
			case PlayResult.RunnerAdvance:
			case PlayResult.SacrificeFly:
			case PlayResult.RunnersHold:
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		return flag;
	}

	private void OpenMatchResult()
	{
		if (!Managers.GameState.State.IsWalkOffHit && UsesPocketTransition() && PlayLogo(Show, unscaled: true))
		{
			finalWipe = true;
			returningToPlay = true;
		}
		else
		{
			Show();
		}
		void Show()
		{
			presentation?.Clear();
			if (label != null)
			{
				label.gameObject.SetActive(value: false);
			}
			matchResult.Show(Managers.GameState.State, presentation);
		}
	}

	internal void ApplyNetworkLogo(float elapsed)
	{
		if (elapsed < 0f)
		{
			receivedReturn = false;
		}
		else
		{
			if (receivedReturn)
			{
				return;
			}
			receivedReturn = true;
			StopPreviewWipe();
			returnCamera = UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>();
			returningToPlay = true;
			if (PlayLogo(delegate
			{
				returnCamera?.CutToReadyForLogo();
			}, unscaled: true))
			{
				returnCamera?.HoldForLogoReturn();
				if (elapsed >= previewWipeSeconds * 0.5f)
				{
					returnCamera?.CutToReadyForLogo();
				}
				previewWipeSequence.Goto(Mathf.Clamp(elapsed, 0f, previewWipeSeconds), andPlay: true);
			}
			else
			{
				FinishReturn();
			}
		}
	}

	private void RunCutOnce()
	{
		var cut = pendingCut;
		pendingCut = null;
		cut?.Invoke();
	}

	private void FinishReturn()
	{
		pendingCut = null;
		bool num = returningToPlay;
		returningToPlay = false;
		finalWipe = false;
		returnCamera?.FinishLogoReturn();
		returnCamera = null;
		if (num && flow != null && flow.IsReady && !NetworkGameSession.IsRemote)
		{
			flow.RefreshPreparation();
		}
	}

	private void StopPreviewWipe()
	{
		previewWipeSequence?.Kill();
		previewWipeSequence = null;
		if (previewWipe != null)
		{
			previewWipe.gameObject.SetActive(value: false);
		}
		FinishReturn();
	}

	private void OnEnable()
	{
		if (flow == null)
		{
			flow = GetComponent<PlayerController>();
		}
		flow.PlayReset += Clear;
		Clear();
	}

	private void OnDisable()
	{
		if (previewEnabled)
		{
			SetResultPreview(enabled: false);
		}
		if (testPitcher)
		{
			testPitcher = false;
			if (GameModeSelection.Current == GameMode.PitchingTest)
			{
				GameModeSelection.Current = GameMode.Single;
			}
		}
		StopPreviewWipe();
		flow.PlayReset -= Clear;
		Clear();
	}

	private void OnDestroy()
	{
		StopPreviewWipe();
		presentation?.Dispose();
	}

	private void Clear()
	{
		if(broadcast)broadcast.NextBatters(false);
		if (previewRoulette != null)
		{
			previewRoulette.Cancel();
		}
		previewRoulette = null;
		GetComponent<SweetSpotImpactEffect>()?.StopPreview();
		IsShowing = false;
		IsShowingHalfInningChange = false;
		settleTime = 0f;
		previewUntil = 0f;
		previewWalkOff = null;
		hidePitchHudForPreview = false;
		presentation?.Clear();
		if (label != null)
		{
			label.gameObject.SetActive(value: false);
		}
	}

	public void PreviewNormalHit()
	{
		PreviewBatImpact(0);
	}

	public void PreviewSweetSpot()
	{
		PreviewBatImpact(1);
	}

	public void PreviewStrongHit()
	{
		PreviewBatImpact(2);
	}

	public void PreviewRunnerAdvance()
	{
		PreviewResult(12);
	}

	public void PreviewSacrificeFly()
	{
		PreviewResult(13);
	}

	public void PreviewRunnersHold()
	{
		PreviewResult(14);
	}

	public void PreviewHomeHalfInning()
	{
		PreviewHalfInning(homeDefending: true);
	}

	public void PreviewAwayHalfInning()
	{
		PreviewHalfInning(homeDefending: false);
	}

	private void PreviewHalfInning(bool homeDefending)
	{
		if (PreviewPanelActive && presentation != null && !PauseMenuUI.IsPaused)
		{
			StopPreviewWipe();
			Clear();
			label.gameObject.SetActive(value: true);
			presentation.ShowHalfInningChange(homeDefending, 7);
			hidePitchHudForPreview = true;
			previewUntil = Time.unscaledTime + Mathf.Max(halfInningChangeSeconds, presentation.MinimumDuration);
		}
	}

	private BroadcastOverlay broadcast;
	internal float PreviewChangeOnField()
	{
		label.gameObject.SetActive(true);
		ShowHalfInningChange();
		return Mathf.Max(halfInningChangeSeconds,presentation?.MinimumDuration??0);
	}
	internal void EndChangePreview() => Clear();
	internal void SkipChange()
	{
		if(IsShowingHalfInningChange && !returningToPlay && !NetworkGameSession.IsActive)
			AdvancePlay(true);
	}
	private void ShowHalfInningChange()
	{
		GameState state = Managers.GameState.State;
		presentation?.ShowHalfInningChange(!state.IsTop, state.HalfInningRunnerBases);
		if(broadcast)broadcast.NextBatters(true);
	}

	internal void TestScore()
    {
        if (gameObject.scene.name != "TestScene" || PauseMenuUI.IsPaused || NetworkGameSession.IsActive ||
            !flow.IsReady || flow.RollingSlots || presentation == null || PreviewPanelActive || returningToPlay) return;
        scoreTest = true;
        SetResultPreview(true);
        PreviewScore();
    }

    public void PreviewScore()
	{
		if (PreviewPanelActive && presentation != null && !PauseMenuUI.IsPaused)
		{
			StopPreviewWipe();
			Clear();
			label.gameObject.SetActive(value: true);
			presentation.ShowScorePreview();
			hidePitchHudForPreview = true;
			previewUntil = Time.unscaledTime + presentation.MinimumDuration;
		}
	}

	public void PreviewWalkOffHit()
	{
		if (PreviewPanelActive && presentation != null && !PauseMenuUI.IsPaused)
		{
			StopPreviewWipe();
			Clear();
			GameState previous = new GameState
			{
				Inning = 9,
				StartingInning = 7,
				IsTop = false,
				ThirdBase = true,
				HomeScore = 2,
				AwayScore = 2,
				UseMultiplayerEndRules = true
			};
			previewWalkOff = BaseballRules.Apply(previous, PlayResult.Single, out var _);
			label.text = Caption(PlayResult.Single);
			label.gameObject.SetActive(value: true);
			presentation.ShowWalkOffPreview(previewWalkOff);
			hidePitchHudForPreview = true;
			previewUntil = Time.unscaledTime + presentation.MinimumDuration;
		}
	}

	public void PreviewRoulette()
	{
		PreviewOutcomeRoulette(sacrificeFly: false);
	}

	public void PreviewSacrificeRoulette()
	{
		PreviewOutcomeRoulette(sacrificeFly: true);
	}

	private void PreviewOutcomeRoulette(bool sacrificeFly)
	{
		if (PreviewPanelActive && !PauseMenuUI.IsPaused && TryGetComponent<DoublePlayRoulette>(out var component) && (!component.IsActive || !(previewRoulette != component)))
		{
			StopPreviewWipe();
			Clear();
			if (component.Show(delegate(bool selected)
			{
				previewRoulette = null;
				PlayResult value = ((!sacrificeFly) ? (selected ? PlayResult.DoublePlay : PlayResult.RunnerAdvance) : (selected ? PlayResult.SacrificeFly : PlayResult.RunnersHold));
				PreviewResult((int)value);
			}, sacrificeFly))
			{
				previewRoulette = component;
			}
		}
	}

	private void PreviewBatImpact(int grade)
	{
		if (PreviewPanelActive && !PauseMenuUI.IsPaused)
		{
			StopPreviewWipe();
			Clear();
			GetComponent<SweetSpotImpactEffect>()?.Preview(grade);
		}
	}

	private void Update()
	{
		if (returningToPlay && !PauseMenuUI.IsPaused && !NetworkGameSession.IsActive)
		{
			wipeAge += finalWipe ? Time.unscaledDeltaTime : Time.deltaTime;
			if (previewWipeSequence == null || !previewWipeSequence.IsActive() || wipeAge > previewWipeSeconds + 1f)
			{
				RunCutOnce();
				StopPreviewWipe();
			}
		}
		if (previewUntil > 0f)
		{
			if (scoreTest && presentation.IsShowingScore) return;
            if (scoreTest && Time.unscaledTime >= previewUntil) { SetResultPreview(false); return; }
            if (!PreviewPanelActive || Time.unscaledTime >= previewUntil)
			{
				GameState gameState = (PreviewPanelActive ? previewWalkOff : null);
				Clear();
				if (gameState != null && matchResult != null)
				{
					matchResult.Show(gameState, presentation, Clear);
				}
			}
		}
		else
		{
			if ((matchResult != null && matchResult.IsShowing) || PreviewPanelActive || returningToPlay || !flow.IsResolved)
			{
				return;
			}
			if (!IsShowing)
			{
				settleTime += Time.deltaTime;
				if (!ball.IsSettling || !(settleTime < maximumSettleWait))
				{
					shownAt = Time.time;
					IsShowing = true;
					if (label != null)
					{
						label.text = ResultCaption(flow.LastResult);
						label.gameObject.SetActive(value: true);
					}
					presentation?.Show(flow.LastResult);
				}
				return;
			}
			float num = PitchResultHud.IsPitchCall(flow.LastResult) ? PitchReviewExtraSeconds : 0f;
			float num2 = Time.time - shownAt;
			GameState state = Managers.GameState.State;
			if (state.IsFinished)
			{
				float num3 = presentation?.MinimumDuration ?? 0f;
				float num4 = (state.IsWalkOffHit ? num3 : (Mathf.Max(displaySeconds, num3 + 3f) + num));
				if (num2 >= num4)
				{
					if (matchResult == null)
					{
						GetComponent<GameModeController>().ReturnToLobby();
					}
					else
					{
						OpenMatchResult();
					}
				}
			}
			else
			{
				if (NetworkGameSession.IsRemote)
				{
					return;
				}
				if (IsShowingHalfInningChange)
				{
					if (Time.time - shownAt >= Mathf.Max(halfInningChangeSeconds, presentation?.MinimumDuration ?? 0f))
					{
						AdvancePlay(halfInning: true);
					}
				}
				else if (num2 >= ResultHoldSeconds(flow.LastResult, displaySeconds, presentation?.MinimumDuration ?? 0f, ball.HoldRearPitchResult))
				{
					if (game != null && game.IsHalfInningChangePending)
					{
						IsShowingHalfInningChange = true;
						shownAt = Time.time;
						ShowHalfInningChange();
					}
					else
					{
						AdvancePlay(halfInning: false);
					}
				}
			}
		}
	}

	private void LateUpdate()
	{
		RefreshPitchHudVisibility();
	}

	internal void RefreshPitchHudVisibility()
	{
		if (rollFastForwardHud != null)
		{
			bool showSpeed = flow.IsRollFastForward && !PauseMenuUI.IsPaused;
			if (showSpeed)
			{
				if (!rollSpeedLabel) rollSpeedLabel = rollFastForwardHud.GetComponentInChildren<Text>(true);
				if (rollSpeedLabel) rollSpeedLabel.text = flow.RollSpeed > 2f ? "X4" : "X2";
			}
			rollFastForwardHud.SetActive(showSpeed);
		}
		int num;
		if (!hidePitchHudForPreview && !IsShowingHalfInningChange && (!IsShowing || flow.LastResult != PlayResult.HomeRun))
		{
			PlayResultPresentation playResultPresentation = presentation;
			if (playResultPresentation == null || !playResultPresentation.IsShowingScore)
			{
				num = ((outcomeRoulette?.IsVisible ?? false) ? 1 : 0);
				goto IL_0095;
			}
		}
		num = 1;
		goto IL_0095;
		IL_0095:
		bool flag = (byte)num != 0;
		if (pitchResultHud != null)
		{
			pitchResultHud.Refresh(flow, flow.HasPitchReviewLocation && !flag && !flow.RollingSlots);
		}
	}

	public static string Caption(PlayResult result)
	{
		return result switch
		{
			PlayResult.Out => "아웃", 
			PlayResult.Strike => "스트라이크", 
			PlayResult.Ball => "볼", 
			PlayResult.Strikeout => "스트라이크\n아웃", 
			PlayResult.Walk => "볼넷", 
			PlayResult.Foul => "파울", 
			PlayResult.Single => "1루타", 
			PlayResult.Double => "2루타", 
			PlayResult.Triple => "3루타", 
			PlayResult.HomeRun => "홈런", 
			PlayResult.DoublePlay => "병살타", 
			PlayResult.RunnerAdvance => "주자 진루", 
			PlayResult.SacrificeFly => "희생 플라이", 
			PlayResult.RunnersHold => "주자 진루 실패", 
			_ => "안타", 
		};
	}
}

}
