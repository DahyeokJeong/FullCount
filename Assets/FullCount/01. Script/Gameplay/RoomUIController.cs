using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class RoomUIController : MonoBehaviour
{
	[SerializeField]
	private Button create;

	[SerializeField]
	private Button start;

	[SerializeField]
	private Button copy;

	[SerializeField]
	private Button leave;

	[SerializeField]
	private Dropdown addressChoice;

	[SerializeField]
	private Text code;

	[SerializeField]
	private Text status;

	[SerializeField]
	private Text awayName;

	[SerializeField]
	private Text loadingText;

	[SerializeField]
	private Text directCode;

	[SerializeField]
	private Button copyDirectCode;

	[SerializeField]
	private GameObject loading;

	[SerializeField]
	private Button inningsLeft;

	[SerializeField]
	private Button inningsRight;

	[SerializeField]
	private Text inningsLabel;

	[SerializeField]
	private Button invite;

	[SerializeField]
	private Button closeInvite;

	[SerializeField]
	private Button extraOn;

	[SerializeField]
	private Button extraOff;

	[SerializeField]
	private Button swapSides;

	[SerializeField]
	private Text startLabel;

	[SerializeField]
	private Text extraOnText;

	[SerializeField]
	private Text extraOffText;

	[SerializeField]
	private Text homeName;

	[SerializeField]
	private GameObject invitePanel;

	[SerializeField]
	private GameObject homePortrait;

	[SerializeField]
	private GameObject awayPortrait;

	[SerializeField]
	private GameObject homeHostBadge;

	[SerializeField]
	private GameObject awayHostBadge;

	[SerializeField]
	private GameObject homeInfo;

	[SerializeField]
	private GameObject awayInfo;

	[SerializeField]
	private GameObject homeDivider;

	[SerializeField]
	private GameObject awayDivider;

	private string homeDisplayName;

	private NetworkConnectionController connection;

	private NetworkGameSession session;

	private string[] addresses;

	public void ConfigureInnings(Button left, Button right, Text label)
	{
		inningsLeft = left;
		inningsRight = right;
		inningsLabel = label;
	}

	public void Configure(Button createButton, Button startButton, Button copyButton, Button leaveButton, Dropdown selector, Text roomCode, Text state, Text away, GameObject overlay, Text progress)
	{
		create = createButton;
		start = startButton;
		copy = copyButton;
		leave = leaveButton;
		addressChoice = selector;
		code = roomCode;
		status = state;
		awayName = away;
		loading = overlay;
		loadingText = progress;
	}

	private void Start()
	{
		NetworkManager singleton = NetworkManager.singleton;
		leave.onClick.AddListener(Leave);
		if (singleton == null || !singleton.TryGetComponent<NetworkConnectionController>(out connection) || !singleton.TryGetComponent<NetworkGameSession>(out session))
		{
			Debug.LogError("RoomScene needs its Network_System.", this);
			return;
		}
		if (Application.CanStreamedLevelBeLoaded("LobbyScene"))
		{
			singleton.offlineScene = "Assets/FullCount/09. Scenes/LobbyScene.unity";
		}
		homeDisplayName = ((homeName != null) ? homeName.text : "");
		addresses = NetworkConnectionController.GetLocalIPv4Addresses();
		if (addressChoice != null)
		{
			addressChoice.ClearOptions();
			List<string> list = new List<string> { "4글자 방 코드" };
			string[] array = addresses;
			foreach (string text in array)
			{
				list.Add("주소 코드 · " + text);
			}
			addressChoice.AddOptions(list);
		}
		if (create != null)
		{
			create.onClick.AddListener(Create);
		}
		start.onClick.AddListener(StartMatch);
		copy.onClick.AddListener(Copy);
		if (copyDirectCode != null)
		{
			copyDirectCode.onClick.AddListener(CopyDirect);
		}
		if (inningsLeft != null)
		{
			inningsLeft.gameObject.SetActive(false);
			inningsRight.gameObject.SetActive(false);
		}
		if (invite != null)
		{
			invite.onClick.AddListener(OpenInvite);
			closeInvite.onClick.AddListener(delegate
			{
				invitePanel.SetActive(value: false);
			});
			extraOn.onClick.AddListener(delegate
			{
				session.SetExtraInnings(enabled: true);
			});
			extraOff.onClick.AddListener(delegate
			{
				session.SetExtraInnings(enabled: false);
			});
			swapSides.gameObject.SetActive(false);
		}
		loading.SetActive(value: false);
		Update();
	}

	private void OnDestroy()
	{
		if (create != null)
		{
			create.onClick.RemoveListener(Create);
		}
		start.onClick.RemoveListener(StartMatch);
		copy.onClick.RemoveListener(Copy);
		if (copyDirectCode != null)
		{
			copyDirectCode.onClick.RemoveListener(CopyDirect);
		}
		leave.onClick.RemoveListener(Leave);
	}

	private void Create()
	{
		connection.TryCreateRoom();
	}

	private void StartMatch()
	{
		session.StartRoomMatch();
	}

	private void OpenInvite()
	{
		if (!connection.CanStart || connection.TryCreateRoom())
		{
			invitePanel.SetActive(value: true);
		}
	}

	private void Copy()
	{
		GUIUtility.systemCopyBuffer = code.text;
	}

	private void CopyDirect()
	{
		GUIUtility.systemCopyBuffer = directCode.text;
	}

	private string Code()
	{
		int num = ((addressChoice == null) ? (-1) : (addressChoice.value - 1));
		if (num < 0 && !string.IsNullOrEmpty(connection.HostedRoomCode))
		{
			return connection.HostedRoomCode;
		}
		if (addresses.Length == 0)
		{
			return "—";
		}
		return RoomConnectionCode.Encode(addresses[Mathf.Max(0, num)], connection.Port);
	}

	private void Leave()
	{
		bool num = NetworkClient.active || NetworkServer.active;
		if (connection != null)
		{
			connection.Disconnect();
		}
		if (!num)
		{
			Managers.Loading.TryLoad(Application.CanStreamedLevelBeLoaded("LobbyScene") ? "LobbyScene" : "TitleScene");
		}
	}

	private void Update()
	{
		if (connection == null || session == null)
		{
			return;
		}
		if (inningsLeft != null)
		{
			SetLabel(inningsLabel, session.RoomInnings + " 이닝");
		}
		if (create != null)
		{
			create.interactable = connection.CanStart;
		}
		start.interactable = session.CanStartMatch;
		if (addressChoice != null)
		{
			addressChoice.gameObject.SetActive(connection.IsHost || connection.CanStart);
		}
		if (invitePanel == null || invitePanel.activeSelf)
		{
			string text = (connection.IsHost ? Code() : connection.JoinedRoomCode);
			SetLabel(code, string.IsNullOrEmpty(text) ? "—" : text);
			copy.interactable = text != "—" && !string.IsNullOrEmpty(text);
			if (directCode != null && copyDirectCode != null)
			{
				bool flag2 = connection.IsHost && addresses.Length != 0;
				SetLabel(directCode, flag2 ? RoomConnectionCode.Encode(addresses[0], connection.Port) : "—");
				copyDirectCode.interactable = flag2;
			}
		}
		if (invite != null)
		{
			RefreshFriendlyRoom();
		}
		else
		{
			SetLabel(awayName, (session.RoomPlayers >= 2) ? "AWAY · 접속 완료" : "AWAY · 참가 대기");
		}
		SetLabel(status, (!string.IsNullOrEmpty(connection.LastError)) ? connection.LastError : ((connection.IsConnected && !connection.IsHost) ? "방장이 경기를 시작하기를 기다리는 중" : ""));
		bool flag3 = session.IsLoadingMatch || NetworkManager.loadingSceneAsync != null;
		loading.SetActive(flag3);
		if (flag3)
		{
			loadingText.text = "경기장 로딩 중… " + Mathf.RoundToInt(Managers.Loading.Progress * 100f) + "%";
		}
	}

	private void RefreshFriendlyRoom()
	{
		SetLabel(startLabel, "경기 시작");
		bool flag = session.RoomPlayers >= 2;
		bool hostPlaysAway = session.HostPlaysAway;
		string text = ((connection.CanStart && !hostPlaysAway) ? PlayerProfile.DisplayName : session.HomePlayerName);
		string text2 = ((connection.CanStart && hostPlaysAway) ? PlayerProfile.DisplayName : session.AwayPlayerName);
		bool active = !hostPlaysAway || flag;
		bool active2 = hostPlaysAway || flag;
		SetLabel(homeName, text ?? ((!hostPlaysAway) ? homeDisplayName : ""));
		SetLabel(awayName, text2 ?? (hostPlaysAway ? homeDisplayName : ""));
		homePortrait.SetActive(active);
		awayPortrait.SetActive(active2);
		if (homeInfo != null)
		{
			homeInfo.SetActive(active);
		}
		if (awayInfo != null)
		{
			awayInfo.SetActive(active2);
		}
		if (homeDivider != null)
		{
			homeDivider.SetActive(active);
		}
		if (awayDivider != null)
		{
			awayDivider.SetActive(active2);
		}
		homeHostBadge.SetActive(!hostPlaysAway);
		awayHostBadge.SetActive(hostPlaysAway);
		bool interactable = (connection.IsHost || connection.CanStart) && !session.IsLoadingMatch;

		extraOn.interactable = interactable;
		extraOff.interactable = interactable;
		SetOption(extraOn, extraOnText, session.AllowExtraInnings);
		SetOption(extraOff, extraOffText, !session.AllowExtraInnings);
	}

	private static void SetOption(Button button, Text label, bool selected)
	{
		Color32 color = new Color32(12, 24, 46, byte.MaxValue);
		Color32 color2 = new Color32(byte.MaxValue, 249, 235, byte.MaxValue);
		button.targetGraphic.color = (selected ? color : color2);
		label.color = (selected ? color2 : color);
	}

	private static void SetLabel(Text label, string value)
	{
		if (label.text != value)
		{
			label.text = value;
		}
	}
}

}
