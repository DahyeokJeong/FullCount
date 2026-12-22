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
		if (code != null)
		{
			code.resizeTextMaxSize = code.fontSize;
			code.resizeTextMinSize = 14;
			code.resizeTextForBestFit = true;
		}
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

    private GameObject modePicker;

    private void OpenInvite()
    {
        if (!connection.CanStart) { invitePanel.SetActive(true); return; }
        if (modePicker) { modePicker.SetActive(true); return; }
        modePicker=new GameObject("ConnectionMode",typeof(RectTransform),typeof(Image));
        var root=(RectTransform)modePicker.transform;
        root.SetParent(invitePanel.transform.parent,false);
        root.anchorMin=Vector2.zero; root.anchorMax=Vector2.one;
        root.offsetMin=root.offsetMax=Vector2.zero;
        root.GetComponent<Image>().color=new Color(0.02f,.06f,.14f,0f);
        void Choice(string title,int y,UnityEngine.Events.UnityAction action)
        {
            var rect=(RectTransform)new GameObject(title,typeof(RectTransform),typeof(Image),typeof(Button)).transform;
            rect.SetParent(root,false);
            rect.sizeDelta=new Vector2(480,86);
            rect.anchoredPosition=new Vector2(0,y);
            var b=rect.GetComponent<Button>();
            b.targetGraphic=rect.GetComponent<Image>();
            b.targetGraphic.color=y>0 ? new Color32(255,198,56,255) : new Color32(44,76,122,255);
            var label=new GameObject("Label",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(rect,false);
            label.rectTransform.sizeDelta=rect.sizeDelta;
            label.font=startLabel ? startLabel.font : status.font;
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=17;
            label.fontSize=label.resizeTextMaxSize=41;
            label.alignment=TextAnchor.MiddleCenter;
            label.color=y>0 ? new Color32(12,28,51,255) : Color.white;
            label.text=title;
            label.raycastTarget=false;
            b.onClick.AddListener(()=>{modePicker.SetActive(false);action?.Invoke();});
        }
        Choice("인터넷 친선전",108,()=>{
            if(connection.StartInternet()) invitePanel.SetActive(true);
        });
        Choice("같은 Wi-Fi 친선전",0,OpenLocalInvite);
        Choice("취소",-108,null);
    }

	private void OpenLocalInvite()
	{
		if (!connection.CanStart || connection.TryCreateRoom())
		{
			if (addressChoice == null) addresses = NetworkConnectionController.GetLocalIPv4Addresses();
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
        if(connection.Online) return connection.Invite ?? "—";
		int num = ((addressChoice == null) ? (-1) : (addressChoice.value - 1));
		if (num < 0 && !string.IsNullOrEmpty(connection.HostedRoomCode))
		{
			return connection.HostedRoomCode;
		}
		if (addresses.Length == 0)
		{
			return "—";
		}
		if (num < 0 && NetworkConnectionController.DirectOnly && connection.Port == 7777)
			return addresses[0];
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
			Managers.Loading.TryLoad("LobbyScene");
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
			SetLabel(code, connection.Online && text=="—" ? "연결 중…" : string.IsNullOrEmpty(text) ? "—" : text);
			copy.interactable = text != "—" && !string.IsNullOrEmpty(text);
			if (directCode != null && copyDirectCode != null)
			{
				bool flag2 = !connection.Online && connection.IsHost && addresses.Length != 0;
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
		string hint = "";
        if(connection.Online && connection.IsHost && session.RoomPlayers<2)
            hint=connection.Invite==null ? "인터넷 방을 만드는 중…" : "8자리 초대 코드를 상대에게 알려주세요.";
		else if (connection.IsHost && session.RoomPlayers < 2)
			hint = addresses.Length == 0 ? "Wi-Fi 연결을 확인해 주세요." :
				connection.Port == 7777 ? "같은 Wi-Fi  ·  방장 IP  " + addresses[0] : "FC- 주소 코드로 참가하세요.";
		else if (connection.IsConnected && !connection.IsHost)
			hint = "방장이 경기를 시작하기를 기다리는 중";
		SetLabel(status, string.IsNullOrEmpty(connection.LastError) ? hint : connection.LastError);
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
		label.color = selected ? Color.white : (Color)color;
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
