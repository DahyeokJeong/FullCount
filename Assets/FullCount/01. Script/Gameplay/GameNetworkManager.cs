using System;
using kcp2k;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FullCount {

[DisallowMultipleComponent]
[RequireComponent(typeof(KcpTransport))]
public sealed class GameNetworkManager : NetworkManager
{
	private bool notificationPending;

	public int ConnectedPlayerCount
	{
		get
		{
			if (!NetworkServer.active)
			{
				return 0;
			}
			return NetworkServer.connections.Count;
		}
	}

	public event Action ConnectionChanged;

	public event Action<string> ConnectionError;

	public event Action ServerStarted;

	public event Action ClientStarted;

	public event Action ClientStopped;

	public event Action<NetworkConnectionToClient> PeerReady;

	public event Action<NetworkConnectionToClient> PeerLeft;

	public override void Reset()
	{
		base.Reset();
		maxConnections = 2;
		autoCreatePlayer = false;
	}

	public override void Awake()
	{
		// Each entry scene supports direct play. Keep the existing persistent host on scene changes.
		if (singleton is GameNetworkManager existing && existing && existing != this && existing.dontDestroyOnLoad)
		{
			gameObject.SetActive(false);
			Destroy(gameObject);
			return;
		}
		maxConnections = 2;
		autoCreatePlayer = false;
		if (transport == null)
		{
			transport = GetComponent<KcpTransport>();
		}
		base.Awake();
	}

	public override void LateUpdate()
	{
		base.LateUpdate();
		if (notificationPending)
		{
			notificationPending = false;
			this.ConnectionChanged?.Invoke();
		}
	}

	public override void OnStartHost()
	{
		base.OnStartHost();
		if (SceneManager.GetActiveScene().name == "RoomScene")
		{
			NetworkManager.networkSceneName = onlineScene;
		}
		notificationPending = true;
	}

	public override void OnStopHost()
	{
		base.OnStopHost();
		notificationPending = true;
	}

	public override void OnStartServer()
	{
		base.OnStartServer();
		this.ServerStarted?.Invoke();
		notificationPending = true;
	}

	public override void OnStopServer()
	{
		base.OnStopServer();
		notificationPending = true;
	}

	public override void OnStartClient()
	{
		base.OnStartClient();
		this.ClientStarted?.Invoke();
		notificationPending = true;
	}

	public override void OnStopClient()
	{
		base.OnStopClient();
		this.ClientStopped?.Invoke();
		notificationPending = true;
	}

	public override void OnServerReady(NetworkConnectionToClient connection)
	{
		base.OnServerReady(connection);
		this.PeerReady?.Invoke(connection);
	}

	public override void OnServerConnect(NetworkConnectionToClient connection)
	{
		base.OnServerConnect(connection);
		notificationPending = true;
	}

	public override void OnServerDisconnect(NetworkConnectionToClient connection)
	{
		base.OnServerDisconnect(connection);
		this.PeerLeft?.Invoke(connection);
		notificationPending = true;
	}

	public override void OnClientConnect()
	{
		base.OnClientConnect();
		NetworkGameSession.Instance?.SendLocalPlayerName();
		notificationPending = true;
	}

	public override void OnClientDisconnect()
	{
		if (NetworkGameSession.IsFinishedGameScene())
		{
			KeepCompletedMatchScene();
		}
		base.OnClientDisconnect();
		notificationPending = true;
	}

	internal void KeepCompletedMatchScene()
	{
		offlineScene = "";
		if (base.gameObject.scene.name == "DontDestroyOnLoad")
		{
			SceneManager.MoveGameObjectToScene(base.gameObject, SceneManager.GetActiveScene());
		}
	}

	public override void OnClientError(TransportError error, string reason)
	{
		base.OnClientError(error, reason);
		this.ConnectionError?.Invoke($"{error}: {reason}");
	}

	public override void OnServerError(NetworkConnectionToClient connection, TransportError error, string reason)
	{
		base.OnServerError(connection, error, reason);
		this.ConnectionError?.Invoke($"{error}: {reason}");
	}

	public override void OnClientTransportException(Exception exception)
	{
		base.OnClientTransportException(exception);
		this.ConnectionError?.Invoke(exception.Message);
	}

	public override void OnServerTransportException(NetworkConnectionToClient connection, Exception exception)
	{
		base.OnServerTransportException(connection, exception);
		this.ConnectionError?.Invoke(exception.Message);
	}
}

}
