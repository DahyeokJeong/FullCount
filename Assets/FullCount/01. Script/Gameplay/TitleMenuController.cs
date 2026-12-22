using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace FullCount {

public sealed partial class TitleMenuController : MonoBehaviour
{
	[Serializable]
	private sealed class StartupManifest
	{
		public string minimumVersion;

		public string bundleUrl;

		public string bundleHash;
	}

	private const string TestScene = "TestScene";

	[SerializeField]
	private GameObject signInOverlay;

	[SerializeField]
	private GameObject namePanel;

	[SerializeField]
	private Button enterButton;

	[SerializeField]
	private Button confirmName;

	[SerializeField]
	private Text enterLabel;

	[SerializeField]
	private Text nameFeedback;

	[SerializeField]
	private InputField nameInput;

	[SerializeField]
	private RectTransform titleLogo;

	[SerializeField]
	private GameObject startupProgress;

	[SerializeField]
	private RectTransform progressFill;

	[SerializeField]
	private string updateManifestUrl;

    [SerializeField] Button[] uniformButtons;
    ClubButtonFace[] uniformFaces;
    public Image previewBatter, previewPitcher;
    byte uniform;

    void PreviewUniform(byte value)
    {
        uniform = Portraits.Valid(value);
        Portraits.Set(previewBatter, false, uniform);
        Portraits.Set(previewPitcher, true, uniform);
        for (int i = 0; i < uniformFaces.Length; i++)
            uniformFaces[i].SelectSwatch(i == uniform);
    }

    bool BindUniforms()
    {
        if (uniformButtons == null || uniformButtons.Length != Portraits.Palette.Length ||
            !previewBatter || !previewPitcher) return false;
        uniformFaces = new ClubButtonFace[uniformButtons.Length];
        for (int i = 0; i < uniformButtons.Length; i++)
        {
            var button = uniformButtons[i];
            if (!button || !(button.targetGraphic is ClubButtonFace face)) return false;
            uniformFaces[i] = face;
            face.color = Portraits.Palette[i];
            byte index = (byte)i;
            button.onClick.AddListener(() => PreviewUniform(index));
        }
        PreviewUniform(Portraits.Uniform);
        return true;
    }
    private bool initialized;

	private bool retryStartup;

	private Vector3 logoScale;

	private float readyAt;

	private bool signedIn;

	private IEnumerator Start()
	{
		if (signInOverlay == null)
		{
			signedIn = true;
			yield break;
		}
        enterButton.interactable = false;
        if (!BindUniforms())
        {
            enterLabel.text = "타이틀 화면을 다시 열어 주세요";
            Debug.LogError("[FullCount] 유니폼 선택 UI 연결 누락 · Play를 중지하고 TitleScene을 다시 열어 주세요.");
            yield break;
        }
		confirmName.interactable = false;
		if (!BindAccount())
		{
			startupProgress.SetActive(false);
			enterLabel.text = "계정 화면을 불러오지 못했습니다";
			Debug.LogError("[FullCount] TitleScene 계정 UI 누락. Play를 중지하고 저장된 TitleScene을 다시 열어 주세요.", this);
			yield break;
		}
		BindDeviceDebug();
		enterButton.onClick.AddListener(HandleStartClick);
		confirmName.onClick.AddListener(RegisterName);
		nameInput.onValueChanged.AddListener(UpdateNameFeedback);
		nameInput.characterLimit = PlayerProfile.NameLimit;
		logoScale = ((titleLogo != null) ? titleLogo.localScale : Vector3.one);
		yield return PrepareStartup();
	}

	private void HandleStartClick()
	{
		if (initialized)
		{
			if (signedIn || Managers.Loading.IsLoading) return;
			RunAccount(ActionType.Resume);
		}
		else if (retryStartup)
		{
			StartCoroutine(PrepareStartup());
		}
	}

	private IEnumerator PrepareStartup()
	{
		retryStartup = false;
		enterButton.interactable = false;
		startupProgress.SetActive(value: true);
		SetProgress(0f);
		enterLabel.text = "버전 " + Application.version + " 확인 중";
		yield return null;
		Managers.Initialize();
		if (!string.IsNullOrWhiteSpace(updateManifestUrl))
		{
			if (!IsHttpsUrl(updateManifestUrl))
			{
				ShowStartupError("업데이트 주소를 확인해 주세요");
				yield break;
			}
			using UnityWebRequest manifestRequest = UnityWebRequest.Get(updateManifestUrl);
			manifestRequest.timeout = 10;
			yield return manifestRequest.SendWebRequest();
			StartupManifest manifest = null;
			if (manifestRequest.result == UnityWebRequest.Result.Success)
			{
				try
				{
					manifest = JsonUtility.FromJson<StartupManifest>(manifestRequest.downloadHandler.text);
				}
				catch (ArgumentException)
				{
				}
			}
			if (manifest == null || !Version.TryParse(manifest.minimumVersion, out var result) || !Version.TryParse(Application.version, out var result2))
			{
				ShowStartupError("버전 확인 실패 · 눌러서 다시 시도");
				yield break;
			}
			if (result2 < result)
			{
				ShowStartupError("최신 게임 버전을 설치해 주세요");
				yield break;
			}
			if (!string.IsNullOrEmpty(manifest.bundleUrl))
			{
				Hash128 hash = Hash128.Parse(manifest.bundleHash ?? "");
				if (!IsHttpsUrl(manifest.bundleUrl) || !hash.isValid)
				{
					ShowStartupError("리소스 버전 확인 실패 · 눌러서 다시 시도");
					yield break;
				}
				float cacheDeadline = Time.realtimeSinceStartup + 5f;
				while (!Caching.ready && Time.realtimeSinceStartup < cacheDeadline)
				{
					yield return null;
				}
				if (!Caching.ready)
				{
					ShowStartupError("리소스 저장소 준비 실패 · 눌러서 다시 시도");
					yield break;
				}
				if (!Caching.IsVersionCached(manifest.bundleUrl, hash))
				{
					enterLabel.text = "리소스 다운로드 중";
					using UnityWebRequest download = UnityWebRequestAssetBundle.GetAssetBundle(manifest.bundleUrl, hash);
					download.timeout = 60;
					UnityWebRequestAsyncOperation operation = download.SendWebRequest();
					while (!operation.isDone)
					{
						SetProgress(0.1f + 0.9f * Mathf.Clamp01(download.downloadProgress));
						yield return null;
					}
					if (download.result != UnityWebRequest.Result.Success)
					{
						ShowStartupError("다운로드 실패 · 눌러서 다시 시도");
						yield break;
					}
					AssetBundle content = DownloadHandlerAssetBundle.GetContent(download);
					if (content == null)
					{
						ShowStartupError("리소스를 읽을 수 없어요 · 눌러서 다시 시도");
						yield break;
					}
					content.Unload(unloadAllLoadedObjects: true);
				}
			}
		}
		SetProgress(1f);
		yield return null;
		while (busy) yield return null;
		startupProgress.SetActive(value: false);
		enterLabel.text = "TOUCH TO START";
		readyAt = Time.unscaledTime;
		TitleMenuController titleMenuController = this;
		Button button = enterButton;
		bool flag = true;
		button.interactable = true;
		titleMenuController.initialized = flag;
	}

	private static bool IsHttpsUrl(string value)
	{
		if (Uri.TryCreate(value, UriKind.Absolute, out var result))
		{
			return result.Scheme == "https";
		}
		return false;
	}

	private void SetProgress(float value)
	{
		progressFill.anchorMax = new Vector2(value, 1f);
	}

	private void ShowStartupError(string message)
	{
		startupProgress.SetActive(value: false);
		enterLabel.text = message;
		bool flag = (enterButton.interactable = true);
		retryStartup = flag;
	}

	private void Update()
	{
		UpdateOtp();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
		UpdateDeviceDebug();
#endif
		if (titleLogo != null)
		{
			titleLogo.localScale = logoScale * (1f + 0.025f * Mathf.Sin(Time.unscaledTime * 2f));
		}
		if (initialized && !signedIn && !busy)
		{
			Color color = enterLabel.color;
			color.a = ((Mathf.Repeat(Time.unscaledTime - readyAt, 1.35f) < 0.95f) ? 1f : 0.18f);
			enterLabel.color = color;
		}
	}

	private void ShowTeamCreation()
	{
		namePanel.SetActive(value: true);
		nameInput.SetTextWithoutNotify("");
		UpdateNameFeedback(nameInput.text);
		if (!Application.isMobilePlatform) StartCoroutine(FocusNameInput());
	}

	private IEnumerator FocusNameInput()
	{
		yield return null;
		nameInput.Select();
		nameInput.ActivateInputField();
	}

	private void UpdateNameFeedback(string value)
	{
		bool valid = PlayerProfile.ValidTeamName(value);
		confirmName.interactable = valid;
		if (!(nameFeedback == null))
		{
			nameFeedback.text = valid ? "팀명과 유니폼을 확인해 주세요" :
				string.IsNullOrWhiteSpace(value) ? "팀명은 1~8자로 입력해 주세요" : "사용할 수 없는 팀명입니다. 다른 이름을 입력하세요.";
		}
	}

	private void RegisterName()
	{
		if (!signedIn || !namePanel.activeSelf || Managers.Loading.IsLoading ||
			!PlayerProfile.CreateTeam(nameInput.text, uniform)) return;
		confirmName.interactable = false;
		namePanel.SetActive(false);
		TutorialSession.TeamCreated();
		if (!TutorialSession.Active) EnterLobby();
	}

	public void StartSingle()
	{
		if (signedIn && !Managers.Loading.IsLoading)
		{
			GameModeSelection.Current = GameMode.Single;
			Managers.GameState.NewGame(9, 9, useMultiplayerEndRules: false, allowExtraInnings: false);
			Managers.Loading.TryLoad((Application.isEditor && Application.CanStreamedLevelBeLoaded("TestScene")) ? "TestScene" : "GameScene");
		}
	}

	public void StartMultiplayer()
	{
		if (signedIn)
		{
			Managers.Loading.TryLoad("RoomScene");
		}
	}

	public void EnterLobby()
	{
		if (!signedIn || string.IsNullOrEmpty(PlayerProfile.DisplayName))
		{
			return;
		}
		if (Application.CanStreamedLevelBeLoaded("LobbyScene"))
		{
			Managers.Loading.TryLoad("LobbyScene", showLoadingScene: true);
			return;
		}
		if (namePanel != null)
		{
			namePanel.SetActive(value: false);
		}
		if (enterButton != null)
		{
			enterButton.gameObject.SetActive(value: true);
			enterButton.interactable = false;
			enterLabel.text = "로비 준비 중";
		}
	}
}

}
