using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using kcp2k;
using Mirror;
using UnityEngine;

namespace FullCount {

[DisallowMultipleComponent]
[RequireComponent(typeof(GameNetworkManager))]
public sealed class NetworkConnectionController : MonoBehaviour
{
	[SerializeField]
	private GameNetworkManager manager;

	[SerializeField]
	[Range(1f, 65535f)]
	private int port = 7777;

	private bool disconnectRequested;

	private const int DiscoveryPort = 47777;
	// iOS broadcast requires a separate entitlement. Direct KCP uses unicast.
	internal static bool DirectOnly => Application.platform == RuntimePlatform.IPhonePlayer;
	internal const string DirectHint = "같은 Wi-Fi에서 방장 IP 또는 FC- 주소 코드를 입력하세요.";

	private const string DiscoveryPrefix = "FULLCOUNT/1/";

	private UdpClient discovery;

	private string pendingCode;

	private string discoveryRequest;

	private IPAddress[] discoveryBroadcasts;

	private float nextDiscoverySend;

	private float discoveryDeadline;

	private IPEndPoint discoveredRoom;

	private string discoveryHostId;

	private bool ambiguousRoom;

	public string HostedRoomCode { get; private set; } = "";

	public NetworkConnectionStatus Status { get; private set; }

	public string LastError { get; private set; } = "";

	public string JoinedRoomCode { get; private set; } = "";

	public int Port => port;
    internal bool Online => manager && manager.transport is InternetTransport && manager.isNetworkActive;
    internal string Invite => Online ? ((InternetTransport)manager.transport).Code : HostedRoomCode;

    internal bool StartInternet(string code=null)
    {
        if(!CanStart || (code!=null && !InternetTransport.IsCode(code))) return false;
        var relay=GetComponent<InternetTransport>() ?? gameObject.AddComponent<InternetTransport>();
        if(!relay.Available()) return ReportError("인터넷 친선전을 지원하지 않는 기기입니다.");
        LastError="";
        JoinedRoomCode=code ?? "";
        manager.transport=Transport.active=relay;
        try
        {
            if(code==null) manager.StartHost();
            else { manager.networkAddress=code; manager.StartClient(); }
            Refresh();
            return manager.isNetworkActive;
        }
        catch(Exception)
        {
            Disconnect();
            return ReportError("인터넷 친선전을 시작하지 못했습니다.");
        }
    }

    internal void RelayClosed(string reason)
    {
        if(!Online) return;
        Disconnect();
        ReportError(reason ?? "친선전 연결이 종료됐습니다.");
    }

	public bool IsHost
	{
		get
		{
			if (manager != null && NetworkManager.singleton == manager)
			{
				return NetworkServer.active;
			}
			return false;
		}
	}

	public bool IsConnected
	{
		get
		{
			if (manager != null && NetworkManager.singleton == manager)
			{
				return NetworkClient.isConnected;
			}
			return false;
		}
	}

	public int ConnectedPlayerCount
	{
		get
		{
			if (!IsHost)
			{
				return 0;
			}
			return manager.ConnectedPlayerCount;
		}
	}

	public bool CanStart
	{
		get
		{
			if (base.isActiveAndEnabled && manager != null && NetworkManager.singleton == manager && !manager.isNetworkActive && !disconnectRequested)
			{
				return pendingCode == null;
			}
			return false;
		}
	}

	public event Action ConnectionChanged;

	private void Awake()
	{
		if (manager == null)
		{
			manager = GetComponent<GameNetworkManager>();
		}
	}

	private void OnEnable()
	{
		if (manager == null)
		{
			manager = GetComponent<GameNetworkManager>();
		}
		manager.ConnectionChanged += Refresh;
		manager.ConnectionError += OnConnectionError;
		Refresh();
	}

	private void OnDisable()
	{
		StopDiscovery();
		if (!(manager == null))
		{
			manager.ConnectionChanged -= Refresh;
			manager.ConnectionError -= OnConnectionError;
		}
	}

	public void CreateRoom()
	{
		TryCreateRoom();
	}

	public void JoinRoom(string hostAddress)
	{
		TryJoinRoom(hostAddress);
	}

	public bool TryJoinRoomCode(string code)
	{
		if (!CanStart)
		{
			return ReportError("접속을 종료한 뒤 다시 참가하세요.");
		}
        code=code?.Trim().ToUpperInvariant();
        if(InternetTransport.IsCode(code)) return StartInternet(code);
		if (RoomConnectionCode.TryNormalizeShortCode(code, out var code2))
		{
			if (DirectOnly) return ReportError(DirectHint);
			return FindRoom(code2);
		}
		if (TryParseHostAddress(code, out var address))
		{
			return JoinEndpoint(address, port, RoomConnectionCode.Encode(address, port));
		}
		if (!RoomConnectionCode.TryDecode(code, out var address2, out var endpointPort))
		{
			return ReportError(DirectOnly ? DirectHint : "방 코드, FC- 주소 코드 또는 방장 IP를 확인하세요.");
		}
		return JoinEndpoint(address2, endpointPort, RoomConnectionCode.Encode(address2, endpointPort));
	}

	private bool JoinEndpoint(string address, int endpointPort, string code)
	{
		if (!SetPort(endpointPort))
		{
			return false;
		}
		JoinedRoomCode = code;
		if (TryJoinRoom(address))
		{
			return true;
		}
		JoinedRoomCode = "";
		return false;
	}

	public bool TryCreateRoom()
	{
		if (!PrepareConnection())
		{
			return false;
		}
		try
		{
			manager.StartHost();
			if (!NetworkServer.active)
			{
				return ReportError("방을 시작하지 못했습니다.");
			}
			if (DirectOnly)
			{
				Refresh();
				return true;
			}
			try
			{
				discovery = new UdpClient(AddressFamily.InterNetwork);
				discovery.ExclusiveAddressUse = true;
				discovery.Client.Bind(new IPEndPoint(IPAddress.Any, 47777));
				HostedRoomCode = RoomConnectionCode.GenerateShortCode();
				discoveryHostId = Guid.NewGuid().ToString("N");
			}
			catch (SocketException)
			{
				StopDiscovery();
				ReportError("4글자 방 코드를 열지 못했습니다. 주소 코드를 공유하세요.");
			}
			Refresh();
			return true;
		}
		catch (Exception ex2)
		{
			Disconnect();
			return ReportError(ex2.Message);
		}
	}

	public bool TryJoinRoom(string hostAddress)
	{
		if (!CanStart)
		{
			return ReportError("접속 중이거나 네트워크 구성이 준비되지 않았습니다.");
		}
		if (!TryParseHostAddress(hostAddress, out var address))
		{
			return ReportError("올바른 IPv4 주소를 입력하세요. 예: 192.168.0.10");
		}
		if (!PrepareConnection())
		{
			return false;
		}
		manager.networkAddress = address;
		try
		{
			manager.StartClient();
			Refresh();
			if (!NetworkClient.active)
			{
				return ReportError("접속 요청을 시작하지 못했습니다.");
			}
			return true;
		}
		catch (Exception ex)
		{
			Disconnect();
			return ReportError(ex.Message);
		}
	}

	public bool SetPort(int value)
	{
		if (!CanStart)
		{
			return ReportError("연결을 종료한 후 포트를 변경하세요.");
		}
		if (value < 1 || value > 65535)
		{
			return ReportError("포트는 1~65535 사이여야 합니다.");
		}
		port = value;
		return true;
	}

	public void Disconnect()
	{
		if (!(manager == null) && !(NetworkManager.singleton != manager))
		{
			LastError = "";
			StopDiscovery();
			JoinedRoomCode = "";
			disconnectRequested = manager.isNetworkActive;
			if (NetworkServer.active && NetworkClient.active)
			{
				manager.StopHost();
			}
			else if (NetworkClient.active)
			{
				manager.StopClient();
			}
			else if (NetworkServer.active)
			{
				manager.StopServer();
			}
			Refresh();
		}
	}

	private bool PrepareConnection()
	{
		if (!CanStart)
		{
			return ReportError("접속 중이거나 네트워크 구성이 준비되지 않았습니다.");
		}
        if(manager.transport is InternetTransport) manager.transport=Transport.active=GetComponent<KcpTransport>();
		if (!(manager.transport is KcpTransport kcpTransport))
		{
			return ReportError("GameNetworkManager에 KcpTransport를 연결하세요.");
		}
		if (!kcpTransport.Available())
		{
			return ReportError("현재 플랫폼에서 KCP 연결을 사용할 수 없습니다.");
		}
		if (port < 1 || port > 65535)
		{
			return ReportError("포트는 1~65535 사이여야 합니다.");
		}
		kcpTransport.Port = (ushort)port;
		LastError = "";
		return true;
	}

	private bool ReportError(string message)
	{
		LastError = message;
		Refresh();
		return false;
	}

	private void OnConnectionError(string message)
	{
		ReportError(message);
	}

	private void Refresh()
	{
		bool flag = manager != null && NetworkManager.singleton == manager;
		if (!flag || !manager.isNetworkActive)
		{
			disconnectRequested = false;
		}
		Status = (disconnectRequested ? NetworkConnectionStatus.Disconnecting : ((flag && NetworkServer.active) ? NetworkConnectionStatus.Hosting : ((flag && NetworkClient.isConnected) ? NetworkConnectionStatus.Connected : ((pendingCode != null || (flag && NetworkClient.active)) ? NetworkConnectionStatus.Connecting : ((!string.IsNullOrEmpty(LastError)) ? NetworkConnectionStatus.Failed : NetworkConnectionStatus.Offline)))));
		this.ConnectionChanged?.Invoke();
	}

	private bool FindRoom(string code)
	{
		try
		{
			discovery = new UdpClient(0, AddressFamily.InterNetwork);
			discovery.EnableBroadcast = true;
			discoveryBroadcasts = GetDiscoveryBroadcasts();
			pendingCode = code;
			discoveryRequest = "FULLCOUNT/1/" + code + "/" + Guid.NewGuid().ToString("N");
			nextDiscoverySend = Time.unscaledTime;
			discoveryDeadline = nextDiscoverySend + 3.5f;
			LastError = "";
			Refresh();
			return true;
		}
		catch (SocketException)
		{
			StopDiscovery();
			return ReportError("방 검색을 시작할 수 없습니다. 주소 코드로 참가하세요.");
		}
	}

	private void Update()
	{
		if (discovery == null)
		{
			return;
		}
		if (pendingCode == null && !IsHost)
		{
			StopDiscovery();
			return;
		}
		try
		{
			float unscaledTime = Time.unscaledTime;
			if (pendingCode != null && unscaledTime >= nextDiscoverySend && unscaledTime < discoveryDeadline)
			{
				byte[] bytes = Encoding.ASCII.GetBytes(discoveryRequest);
				IPAddress[] array = discoveryBroadcasts;
				foreach (IPAddress address in array)
				{
					SendDiscovery(bytes, new IPEndPoint(address, 47777));
				}
				nextDiscoverySend = unscaledTime + 0.35f;
			}
			for (int j = 0; j < 32; j++)
			{
				if (!discovery.Client.Poll(0, SelectMode.SelectRead))
				{
					break;
				}
				IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
				byte[] array2 = discovery.Receive(ref remoteEP);
				if (array2.Length <= 96)
				{
					HandleDiscovery(Encoding.ASCII.GetString(array2), remoteEP);
				}
			}
			if (pendingCode != null && !(unscaledTime < discoveryDeadline))
			{
				string code = pendingCode;
				IPEndPoint iPEndPoint = discoveredRoom;
				bool num = ambiguousRoom;
				StopDiscovery();
				if (num)
				{
					ReportError("같은 방 코드가 여러 개 있습니다. 호스트에게 주소 코드를 요청하세요.");
				}
				else if (iPEndPoint == null)
				{
					ReportError("방을 찾지 못했어요. 같은 Wi-Fi에서 방장 IP로 다시 시도하세요.");
				}
				else
				{
					JoinEndpoint(iPEndPoint.Address.ToString(), iPEndPoint.Port, code);
				}
			}
		}
		catch (SocketException)
		{
			bool isHost = IsHost;
			StopDiscovery();
			ReportError(isHost ? "방 검색이 중단되었습니다. 주소 코드를 공유하세요." : "방 검색이 중단되었습니다. 주소 코드로 참가하세요.");
		}
	}

	private void SendDiscovery(byte[] packet, IPEndPoint destination)
	{
		try
		{
			discovery.Send(packet, packet.Length, destination);
		}
		catch (SocketException)
		{
		}
	}

	private void HandleDiscovery(string message, IPEndPoint sender)
	{
		Guid result;
		if (pendingCode == null)
		{
			string text = "FULLCOUNT/1/" + HostedRoomCode + "/";
			if (message.Length == text.Length + 32 && message.StartsWith(text, StringComparison.Ordinal) && Guid.TryParseExact(message.Substring(text.Length), "N", out result))
			{
				SendDiscovery(Encoding.ASCII.GetBytes(message + "/" + discoveryHostId + "/" + port.ToString(CultureInfo.InvariantCulture)), sender);
			}
			return;
		}
		string text2 = discoveryRequest + "/";
		if (sender.Port != 47777 || !message.StartsWith(text2, StringComparison.Ordinal))
		{
			return;
		}
		string[] array = message.Substring(text2.Length).Split('/');
		if (array.Length == 2 && Guid.TryParseExact(array[0], "N", out result) && ushort.TryParse(array[1], NumberStyles.None, CultureInfo.InvariantCulture, out var result2) && result2 != 0)
		{
			IPEndPoint iPEndPoint = new IPEndPoint(sender.Address, result2);
			if (discoveredRoom == null)
			{
				discoveredRoom = iPEndPoint;
				discoveryHostId = array[0];
			}
			else if (discoveryHostId != array[0])
			{
				ambiguousRoom = true;
			}
		}
	}

	private void StopDiscovery()
	{
		discovery?.Dispose();
		discovery = null;
		pendingCode = null;
		discoveryRequest = null;
		discoveryBroadcasts = null;
		discoveredRoom = null;
		discoveryHostId = null;
		ambiguousRoom = false;
		HostedRoomCode = "";
	}

	private static IPAddress[] GetDiscoveryBroadcasts()
	{
		HashSet<IPAddress> hashSet = new HashSet<IPAddress> { IPAddress.Broadcast };
		NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
		foreach (NetworkInterface networkInterface in allNetworkInterfaces)
		{
			if (networkInterface.OperationalStatus != OperationalStatus.Up || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
			{
				continue;
			}
			foreach (UnicastIPAddressInformation unicastAddress in networkInterface.GetIPProperties().UnicastAddresses)
			{
				if (unicastAddress.Address.AddressFamily == AddressFamily.InterNetwork && unicastAddress.IPv4Mask != null)
				{
					byte[] addressBytes = unicastAddress.Address.GetAddressBytes();
					byte[] addressBytes2 = unicastAddress.IPv4Mask.GetAddressBytes();
					for (int j = 0; j < addressBytes.Length; j++)
					{
						addressBytes[j] = (byte)(addressBytes[j] | ~addressBytes2[j]);
					}
					hashSet.Add(new IPAddress(addressBytes));
				}
			}
		}
		return hashSet.ToArray();
	}

	public static bool TryParseHostAddress(string input, out string address)
	{
		address = "";
		if (string.IsNullOrWhiteSpace(input))
		{
			return false;
		}
		string text = input.Trim();
		string[] array = text.Split('.');
		if (array.Length != 4 || array.Any((string p) => p.Length == 0 || (p.Length > 1 && p[0] == '0') || p.Any((char c) => c < '0' || c > '9') || !byte.TryParse(p, out var _)))
		{
			return false;
		}
		if (!IPAddress.TryParse(text, out var address2) || address2.AddressFamily != AddressFamily.InterNetwork)
		{
			return false;
		}
		byte[] addressBytes = address2.GetAddressBytes();
		if (addressBytes[0] == 0 || addressBytes[0] >= 224 || address2.Equals(IPAddress.Broadcast))
		{
			return false;
		}
		address = address2.ToString();
		return true;
	}

	public static string[] GetLocalIPv4Addresses()
	{
		try
		{
			return NetworkInterface.GetAllNetworkInterfaces()
				.Where(a => a.OperationalStatus == OperationalStatus.Up && a.NetworkInterfaceType != NetworkInterfaceType.Loopback)
				.OrderByDescending(a => a.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ||
					a.Name == "en0" || a.Name.StartsWith("wlan", StringComparison.OrdinalIgnoreCase))
				.ThenByDescending(a => a.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
				.SelectMany(a => a.GetIPProperties().UnicastAddresses)
				.Select(info => info.Address)
				.Where(ip => ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip) && !ip.Equals(IPAddress.Any))
				.Select(ip => ip.ToString()).Distinct().ToArray();
		}
		catch (Exception e) when (e is NetworkInformationException || e is NotSupportedException ||
			e is SocketException || e is NotImplementedException)
		{
			// A guest can still connect using the host's IP.
			Debug.LogWarning("[LAN] Wi-Fi address unavailable: " + e.GetType().Name);
			return Array.Empty<string>();
		}
	}
}

}
