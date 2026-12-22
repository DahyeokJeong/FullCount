using System;
using Mirror;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class LanLobbyUI : MonoBehaviour
{
	[SerializeField]
	private GameObject panel;

	[SerializeField]
	private Button openButton;

	[SerializeField]
	private InputField address;

	[SerializeField]
	private Text status;

	[SerializeField]
	private Button host;

	[SerializeField]
	private Button join;

	[SerializeField]
	private Button back;

	[SerializeField]
	private LobbyMenuController lobby;

	private NetworkConnectionController connection;

	private float nextRefresh;

	private string hostAddresses;

	internal static string PendingRoomCode { get; set; }

	public void Configure(GameObject root, InputField input, Text label, Button create, Button enter, Button cancel)
	{
		panel = root;
		address = input;
		status = label;
		host = create;
		join = enter;
		back = cancel;
	}

	private void Start()
	{
		connection = NetworkManager.singleton?.GetComponent<NetworkConnectionController>();
		if (host != null)
		{
			host.onClick.AddListener(Host);
		}
		join.onClick.AddListener(Join);
		back.onClick.AddListener(Back);
		address.onSubmit.AddListener(SubmitCode);
		panel.SetActive(value: false);
		if (lobby == null && base.gameObject.scene.name == "RoomScene" && !string.IsNullOrEmpty(PendingRoomCode))
		{
			string pendingRoomCode = PendingRoomCode;
			PendingRoomCode = null;
			address.SetTextWithoutNotify(pendingRoomCode);
			panel.SetActive(value: true);
			Join();
		}
	}

	private void OnDestroy()
	{
		if (host != null)
		{
			host.onClick.RemoveListener(Host);
		}
		join.onClick.RemoveListener(Join);
		back.onClick.RemoveListener(Back);
		address.onSubmit.RemoveListener(SubmitCode);
	}

	public void Show()
	{
		if (!(lobby == null) || (!(connection == null) && connection.CanStart))
		{
			panel.SetActive(value: true);
			address.Select();
			if (!Application.isMobilePlatform)
			{
				address.ActivateInputField();
			}
			Refresh();
		}
	}

	private void Host()
	{
		hostAddresses = string.Join(" / ", NetworkConnectionController.GetLocalIPv4Addresses());
		connection.TryCreateRoom();
		Refresh();
	}

	private void Join()
	{
		if (lobby != null)
		{
			string text = address.text.Replace("\u200b", "").Trim();
			if (NetworkConnectionController.DirectOnly && RoomConnectionCode.TryNormalizeShortCode(text, out _))
			{
				status.text = NetworkConnectionController.DirectHint;
				return;
			}
            string code=text.ToUpperInvariant();
			if (!InternetTransport.IsCode(code) && !RoomConnectionCode.TryNormalizeShortCode(text, out code))
			{
				if (!RoomConnectionCode.TryDecode(text, out var text2, out var _) && !NetworkConnectionController.TryParseHostAddress(text, out text2))
				{
					status.text = text.StartsWith("FC-", StringComparison.OrdinalIgnoreCase) ? "주소 코드를 다시 복사해 주세요." : NetworkConnectionController.DirectHint;
					return;
				}
				code = text;
			}
			if (!lobby.TryJoinRoom(code))
			{
				status.text = "방 화면을 열 수 없어요. 잠시 후 다시 시도해 주세요.";
			}
			else
			{
				panel.SetActive(value: false);
			}
		}
		else if (connection == null)
		{
			status.text = "네트워크 연결을 초기화하지 못했어요.";
		}
		else
		{
			connection.TryJoinRoomCode(address.text);
			Refresh();
		}
	}

	private void SubmitCode(string value)
	{
		if (panel.activeSelf && join.interactable)
		{
			Join();
		}
	}

	private void Back()
	{
		if (lobby != null)
		{
			lobby.CloseRoomCode();
		}
		else if (connection != null && !connection.IsConnected)
		{
			connection.Disconnect();
		}
		panel.SetActive(value: false);
	}

	private void Update()
	{
		if (openButton != null)
		{
			openButton.interactable = connection != null && connection.CanStart && !panel.activeSelf;
		}
		if (lobby == null && panel.activeSelf && Time.unscaledTime >= nextRefresh)
		{
			nextRefresh = Time.unscaledTime + 0.25f;
			Refresh();
		}
	}

	private void Refresh()
	{
		if (lobby != null)
		{
            status.text = "인터넷 초대 코드 8자리 또는 같은 Wi-Fi의 방장 IP를 입력하세요.";
		}
		else
		{
			if (connection == null)
			{
				return;
			}
			if (connection.IsConnected && !connection.IsHost)
			{
				panel.SetActive(value: false);
				return;
			}
			Button button = join;
			bool interactable = (address.interactable = connection.CanStart);
			button.interactable = interactable;
			if (host != null)
			{
				host.interactable = connection.CanStart;
			}
			string lastError = connection.LastError;
			if (!string.IsNullOrEmpty(lastError))
			{
				status.text = lastError;
			}
			else if (connection.IsHost)
			{
				status.text = "WAITING FOR PLAYER  " + connection.ConnectedPlayerCount + "/2\nHOST IP: " + hostAddresses + "\nPORT: " + connection.Port;
			}
			else
			{
				status.text = connection.Status == NetworkConnectionStatus.Connecting ? "방에 연결하는 중…" : "인터넷 초대 코드 또는 같은 Wi-Fi의 방장 주소를 입력하세요.";
			}
		}
	}
}

}
