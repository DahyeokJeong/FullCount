using System;
using System.Collections.Generic;
using System.Linq;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FullCount {

[RequireComponent(typeof(GameNetworkManager))]
public sealed class NetworkGameSession : MonoBehaviour
{
	private float scaleBeforePause = 1f;

	private string hostName;

	private string guestName;
    private string[] hostRoster, guestRoster;

    private static string[] Names(TeamLineup team) =>
        team.players.Take(10).Select(p => PlayerProfile.PlayerName(p.name)).ToArray();

    internal string MatchPlayer(bool home, int slot)
    {
        var names = home != HostPlaysAway ? hostRoster : guestRoster;
        if (names != null && (uint)slot < names.Length && !string.IsNullOrEmpty(names[slot]))
            return names[slot];
        return PlayerProfile.MatchName(home) + (slot == 9 ? " 투수" : $" {slot+1}번");
    }
    internal byte GuestUniform {get;private set;}
    private byte remoteHostUniform;
    internal byte HostUniform=>NetworkServer.active ? Portraits.Uniform : remoteHostUniform;
    private byte[] guestPositions;
    internal int GuestDefense(int position)
    {
        if (GuestSkills == null || guestPositions == null) return 40;
        int slot = Array.IndexOf(guestPositions, (byte)position);
        return slot < 0 ? 40 : GuestSkills[slot*4+3];
    }

    internal byte[] GuestSkills { get; private set; }

	private bool sentFinalFrame;

	private double nextRoomUpdate;

	private GameNetworkManager manager;

	private NetworkGameView view;

	private bool changingScene;

	private bool applying;

	private bool stopPending;

	private uint play = 1u;

	private uint inputSequence;

	private uint frameSequence;

	private uint receivedSequence;

	private double nextFrame;

	private readonly Dictionary<int, uint> sequences = new Dictionary<int, uint>();

	private readonly Dictionary<int, (double began, int count)> rates = new Dictionary<int, (double, int)>();

	private const string GameScene = "Assets/FullCount/09. Scenes/GameScene.unity";

	public static NetworkGameSession Instance { get; private set; }

	public static bool IsActive
	{
		get
		{
			if (Instance != null && GameModeSelection.Current == GameMode.LanMultiplayer)
			{
				if (!NetworkServer.active)
				{
					return NetworkClient.active;
				}
				return true;
			}
			return false;
		}
	}

	public static bool IsRemote
	{
		get
		{
			if (IsActive)
			{
				return !NetworkServer.active;
			}
			return false;
		}
	}

	public static bool LocalIsBatter
	{
		get
		{
			if (IsActive)
			{
				return Instance.IsBatter(NetworkServer.active);
			}
			return false;
		}
	}

	public bool MatchReady { get; private set; }

	private Guid pauseMatch;
	private bool pendingHost;
	private int hostUsed, guestUsed;
	private double resumeAt;
	private PauseMenuUI pauseMenu;
	private int Limit => pauseMenu ? pauseMenu.pauseLimit : 5;
	private int guestLeft;
	private float remoteSeconds;
	internal int PausesLeft => NetworkServer.active ? Limit - hostUsed : guestLeft;
	internal float PauseRemaining => NetworkServer.active ? (float)(resumeAt - Time.realtimeSinceStartupAsDouble) : remoteSeconds;
	public bool PausePending { get; private set; }

	public bool MatchPaused { get; private set; }

	public int RoomPlayers { get; private set; }

	public int RoomInnings { get; private set; } = 3;

	public bool AllowExtraInnings { get; private set; }

	public bool HostPlaysAway { get; private set; }

	public string HomePlayerName
	{
		get
		{
			if (!HostPlaysAway)
			{
				return hostName;
			}
			return guestName;
		}
	}

	public string AwayPlayerName
	{
		get
		{
			if (!HostPlaysAway)
			{
				return guestName;
			}
			return hostName;
		}
	}

	public bool LocalIsHomeAtMatch { get; private set; }

	public bool CanStartMatch
	{
		get
		{
			if (NetworkServer.active && !changingScene && SceneManager.GetActiveScene().name == "RoomScene" && NetworkServer.connections.Count == 2)
			{
				return guestRoster != null && GuestSkills != null &&
                    NetworkServer.connections.Values.All((NetworkConnectionToClient c) => c.isReady);
			}
			return false;
		}
	}

	public bool IsLoadingMatch
	{
		get
		{
			if (changingScene)
			{
				return !MatchReady;
			}
			return false;
		}
	}

	public int ReceivedFrames { get; private set; }

	public int AcceptedInputs { get; private set; }

	public int RejectedInputs { get; private set; }

	public void SetExtraInnings(bool enabled)
	{
		if (!changingScene && (!NetworkClient.active || NetworkServer.active))
		{
			AllowExtraInnings = enabled;
		}
	}

	private void Awake()
	{
		if (!(Instance != null) || !(Instance != this))
		{
			Instance = this;
			manager = GetComponent<GameNetworkManager>();
		}
	}

	private void OnEnable()
	{
		if (manager == null)
		{
			manager = GetComponent<GameNetworkManager>();
		}
		manager.ServerStarted += RegisterServer;
		manager.ClientStarted += RegisterClient;
		manager.ClientStopped += Stopped;
		manager.PeerReady += PeerReady;
		manager.PeerLeft += PeerLeft;
		SceneManager.sceneLoaded += SceneLoaded;
	}

	private void OnDisable()
	{
		ClearPause();
		if (manager != null)
		{
			manager.ServerStarted -= RegisterServer;
			manager.ClientStarted -= RegisterClient;
			manager.ClientStopped -= Stopped;
			manager.PeerReady -= PeerReady;
			manager.PeerLeft -= PeerLeft;
		}
		SceneManager.sceneLoaded -= SceneLoaded;
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private void RegisterServer()
	{
		ClearPause();
		GameModeSelection.Current = GameMode.LanMultiplayer;
		sequences.Clear();
		rates.Clear();
		play = 1u;
		frameSequence = 0u;
		sentFinalFrame = false;
		changingScene = false;
		hostName = PlayerProfile.PublicTeamName(PlayerProfile.DisplayName);
		guestName = ""; GuestSkills = null; GuestUniform=0;
		NetworkServer.RegisterHandler<GameInputMessage>(HandleInput);
        hostRoster = Names(TeamLineup.Load());
        guestRoster = null;
		NetworkServer.RegisterHandler<RoomPlayerNameMessageV2>(ReceiveRoomPlayerName);
	}

	internal void SendLocalPlayerName()
	{
		if (!NetworkServer.active && NetworkClient.isConnected)
		{
			var team = TeamLineup.Load();
            guestRoster = Names(team);
			NetworkClient.Send(new RoomPlayerNameMessageV2
			{
                names = guestRoster,
				displayName = PlayerProfile.PublicTeamName(PlayerProfile.DisplayName), uniform=Portraits.Uniform, skills = MatchSkills.Pack(team),
				positions = team.players.Take(9).Select(p => (byte)p.position).ToArray()
			});
		}
	}

	private void ReceiveRoomPlayerName(NetworkConnectionToClient peer, RoomPlayerNameMessageV2 message)
	{
		if (peer != NetworkServer.localConnection && !changingScene && !(SceneManager.GetActiveScene().name != "RoomScene"))
		{
            if (message.names?.Length != 10 || !MatchSkills.Valid(message.skills))
            {
                peer.Disconnect();
                return;
            }
            guestRoster = message.names.Select(PlayerProfile.PlayerName).ToArray();
			GuestUniform=Portraits.Valid(message.uniform);
			guestPositions = message.positions is {Length: 9} && message.positions.All(p => p < 9)
				&& message.positions.Distinct().Count() == 9 ? message.positions : null;
            GuestSkills = message.skills;
            guestName = PlayerProfile.PublicTeamName(message.displayName);
            SendRoomState();
		}
	}

	private void RegisterClient()
	{
        if (!NetworkServer.active) hostRoster = null;
		GameModeSelection.Current = GameMode.LanMultiplayer;
		MatchReady = false;
		inputSequence = (receivedSequence = 0u);
		ReceivedFrames = 0;
		NetworkClient.RegisterHandler<GameFrameMessage>(ReceiveFrame);
		NetworkClient.RegisterHandler(delegate(RoomStateMessageV2 message)
		{
			if (!NetworkServer.active)
			{
				RoomPlayers = message.players;
                if (message.hostRoster?.Length == 10)
                    hostRoster = message.hostRoster.Select(PlayerProfile.PlayerName).ToArray();
				RoomInnings = message.innings;
				AllowExtraInnings = message.extraInnings;
				HostPlaysAway = message.hostAway;
                GuestUniform=Portraits.Valid(message.guestUniform);remoteHostUniform=Portraits.Valid(message.hostUniform);
				hostName = PlayerProfile.PublicTeamName(message.hostName);
				guestName = message.players < 2 ? "" : PlayerProfile.PublicTeamName(message.guestName);
			}
		});
	}

	private void Stopped()
	{
		ClearPause();
		MatchReady = false;
		changingScene = false;
		view = null;
		Time.timeScale = 1f;
		GameModeSelection.Current = GameMode.Single;
		RoomPlayers = 0;
        if (!NetworkServer.active && !IsFinishedGameScene()) hostRoster = guestRoster = null;
		RoomInnings = 3;
		AllowExtraInnings = false;
		if (!IsFinishedGameScene())
		{
			HostPlaysAway = false;
			hostName = (guestName = "");
		}
	}

	private void PeerReady(NetworkConnectionToClient connection)
	{
		if (NetworkServer.connections.Count == 2 && !NetworkServer.connections.Values.Any((NetworkConnectionToClient c) => !c.isReady) && SceneManager.GetActiveScene().name == "GameScene")
		{
			MatchReady = true;
		}
	}

	public bool StartRoomMatch()
	{
		if (!CanStartMatch)
		{
			return false;
		}
		SendRoomState();
		changingScene = true;
		manager.ServerChangeScene("Assets/FullCount/09. Scenes/GameScene.unity");
		return true;
	}

	private void PeerLeft(NetworkConnectionToClient connection)
	{
		if (!IsFinishedGameScene())
		{
			if (connection != NetworkServer.localConnection && !changingScene)
			{
				guestName = ""; GuestSkills = null; GuestUniform=0; guestRoster = null;
			}
			if (changingScene || MatchReady)
			{
				MatchReady = false;
				stopPending = true;
			}
		}
	}

	private void SceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (IsActive && !(scene.name != "GameScene"))
		{
			LocalIsHomeAtMatch = NetworkServer.active != HostPlaysAway;
			PlayerController playerController = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
			view = playerController.GetComponent<NetworkGameView>() ?? playerController.gameObject.AddComponent<NetworkGameView>();
			view.Bind(this, playerController);
			if (NetworkServer.active)
			{
				playerController.GetComponent<GameController>().NewGame();
				playerController.PlayReset += NextPlay;
			}
		}
	}

	private void NextPlay()
	{
		sentFinalFrame = false;
		play++;
		nextFrame = 0.0;
	}

	private bool IsBatter(bool host)
	{
		bool flag = host != HostPlaysAway;
		if (!Managers.GameState.State.IsTop)
		{
			return flag;
		}
		return !flag;
	}

	private void SendRoomState(bool includeRoster = true)
	{
		NetworkServer.SendToAll(new RoomStateMessageV2
		{
            hostRoster = includeRoster ? hostRoster : null,
			players = RoomPlayers,
			innings = RoomInnings,
			extraInnings = AllowExtraInnings,
			hostAway = HostPlaysAway,hostUniform=HostUniform,guestUniform=GuestUniform,
			hostName = hostName,
			guestName = guestName
		});
	}

	public static bool Route(GameNetworkAction action, int value = 0)
	{
		if (!IsActive || Instance.applying)
		{
			return false;
		}
		if (!Instance.MatchReady || Instance.view == null)
		{
			return true;
		}
		GameInputMessage gameInputMessage = new GameInputMessage
		{
			action = action,
			value = value,
			play = Instance.play,
			sequence = ++Instance.inputSequence
		};
		if (NetworkServer.active)
		{
			Instance.HandleInput(NetworkServer.localConnection, gameInputMessage);
		}
		else if (NetworkClient.isConnected)
		{
			if (action == GameNetworkAction.Swing) gameInputMessage.value = Instance.view.SwingStamp;
            if (Instance.view.Predict(action,value)) NetworkClient.Send(gameInputMessage);
		}
		return true;
	}

	private void HandleInput(NetworkConnectionToClient connection, GameInputMessage input)
	{
		GameNetworkAction action = input.action;
		bool flag = action == GameNetworkAction.PauseRequest || action == GameNetworkAction.PauseResume;
		if (connection == null || !connection.isAuthenticated || !MatchReady || view == null || (!flag && input.play != play))
		{
			RejectedInputs++;
			return;
		}
		int connectionId = connection.connectionId;
		if (sequences.TryGetValue(connectionId, out var value) && input.sequence <= value)
		{
			RejectedInputs++;
			return;
		}
		sequences[connectionId] = input.sequence;
		double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
		if (!rates.TryGetValue(connectionId, out (double, int) value2) || realtimeSinceStartupAsDouble - value2.Item1 >= 1.0)
		{
			value2 = (realtimeSinceStartupAsDouble, 0);
		}
		rates[connectionId] = (value2.Item1, value2.Item2 + 1);
		if (value2.Item2 >= 120)
		{
			RejectedInputs++;
			return;
		}
		bool flag2 = connection == NetworkServer.localConnection;
		bool flag3 = IsBatter(flag2);
		PlayerController flow = view.Flow;
		BatterPositionController preparation = flow.Preparation;
		ApplyPendingPause();
		if (MatchPaused && !flag && (!flag2 || input.action != GameNetworkAction.NewGame))
		{
			RejectedInputs++;
			return;
		}
		bool flag4;
		switch (input.action)
		{
		case GameNetworkAction.Predict:
			flag4 = flag3 && preparation.CanSelect && input.value >= 0 && input.value <= 2;
			break;
		case GameNetworkAction.Ready:
			flag4 = flag3 && preparation.RequiresReadyInput && preparation.CanSelect;
			break;
		case GameNetworkAction.Swing:
			flag4 = flag3;
			break;
		case GameNetworkAction.ChargeBegin:
			flag4 = !flag3 && flow.CanPitch;
			break;
		case GameNetworkAction.ChargeEnd:
			flag4 = !flag3 && view.Pitch.IsCharging;
			break;
		case GameNetworkAction.Curve:
			flag4 = !flag3 && flow.CanChoosePitchCurve && (input.value == -1 || input.value == 1);
			break;
		case GameNetworkAction.Fork:
			flag4 = !flag3 && view.Trap.CanOperate;
			break;
		case GameNetworkAction.Aim:
			flag4 = !flag3 && flow.CanChoosePitchCurve && input.value >= -1 && input.value <= 1;
			break;
		case GameNetworkAction.PitchType:
			flag4 = !flag3 && flow.CanChoosePitchCurve;
			break;
		case GameNetworkAction.ChargeCancel:
			flag4 = !flag3 && view.Pitch.IsCharging;
			break;
		case GameNetworkAction.Reset:
		case GameNetworkAction.NewGame:
			flag4 = flag2;
			break;
		case GameNetworkAction.PauseRequest:
			flag4 = (flag2 ? hostUsed : guestUsed) < Limit && !MatchPaused && !PausePending && !Managers.GameState.State.IsFinished;
			break;
		case GameNetworkAction.PauseResume:
			flag4 = MatchPaused;
			break;
		default:
			flag4 = false;
			break;
		}
		if (!flag4)
		{
			RejectedInputs++;
			return;
		}
		applying = true;
		try
		{
			switch (input.action)
			{
			case GameNetworkAction.Predict:
				preparation.Select(input.value);
				break;
			case GameNetworkAction.Ready:
				preparation.ConfirmReady();
				break;
			case GameNetworkAction.Swing:
				if (flag2) flow.Swing();
                else view.GuestSwing(input, connection.rtt);
				break;
			case GameNetworkAction.ChargeBegin:
				view.Pitch.BeginCharge(int.MinValue);
				break;
			case GameNetworkAction.ChargeEnd:
				view.Pitch.EndCharge(int.MinValue);
				break;
			case GameNetworkAction.Curve:
				flow.TogglePitchCurve(input.value);
				break;
			case GameNetworkAction.Fork:
				view.Trap.ToggleManual();
				break;
			case GameNetworkAction.Aim:
				if (input.value == 0)
				{
					flow.Aim.ReleaseAxis();
				}
				else
				{
					flow.Aim.SetAxis(input.value);
				}
				break;
			case GameNetworkAction.PitchType:
				flow.Aim.ToggleType();
				break;
			case GameNetworkAction.ChargeCancel:
				view.Pitch.Cancel();
				break;
			case GameNetworkAction.Reset:
				flow.ResetPlay();
				break;
			case GameNetworkAction.NewGame:
				ClearPause();
				flow.GetComponent<GameController>().NewGame();
				break;
			case GameNetworkAction.PauseRequest:
				pendingHost = flag2;
				PausePending = true;
				ApplyPendingPause();
				nextFrame = 0.0;
				break;
			case GameNetworkAction.PauseResume:
				ClearPause();
				nextFrame = 0.0;
				break;
			}
			AcceptedInputs++;
		}
		finally
		{
			applying = false;
		}
	}

	private void Update()
	{
		if (stopPending)
		{
			stopPending = false;
			if (NetworkServer.active)
			{
				manager.StopHost();
			}
			return;
		}
		if (NetworkServer.active && SceneManager.GetActiveScene().name == "RoomScene" && Time.unscaledTimeAsDouble >= nextRoomUpdate)
		{
			nextRoomUpdate = Time.unscaledTimeAsDouble + 0.2;
			RoomPlayers = NetworkServer.connections.Count;
			SendRoomState(false);
		}
		if (!NetworkServer.active || !MatchReady || view == null)
		{
			return;
		}
		ApplyPendingPause();
		if (Time.unscaledTimeAsDouble < nextFrame)
		{
			return;
		}
		// Accumulate the deadline so a small frame overrun does not halve the send rate.
        nextFrame = System.Math.Max(nextFrame + 1.0 / 30.0, Time.unscaledTimeAsDouble + .001);
		GameFrameMessage message = view.Capture(++frameSequence, play);
		view.SavePitch(frameSequence,play);
		message.pausesLeft = Limit - guestUsed;
		message.pauseRemaining = MatchPaused ? PauseRemaining : 0;
		message.pausePending = PausePending;
		message.matchPaused = MatchPaused;
		if (IsBatter(host: true) && !message.revealed)
		{
			message.prediction = -1;
		}
		int channelId = ((!message.gameFinished || sentFinalFrame) ? 1 : 0);
		foreach (NetworkConnectionToClient value in NetworkServer.connections.Values)
		{
			if (value != NetworkServer.localConnection && value.isReady)
			{
				value.Send(message, channelId);
			}
		}
		sentFinalFrame |= message.gameFinished;
	}

	private void ReceiveFrame(GameFrameMessage frame)
	{
		if (!NetworkServer.active && !(view == null) && frame.sequence > receivedSequence)
		{
			receivedSequence = frame.sequence;
			MatchReady = true;
			guestLeft = frame.pausesLeft;
			remoteSeconds = frame.pauseRemaining;
			PausePending = frame.pausePending;
			MatchPaused = frame.matchPaused;
			play = frame.play;
			ReceivedFrames++;
			view.Receive(frame);
		}
	}

	internal void ApplyPendingPause()
	{
		if (pauseMatch != Managers.GameState.MatchId)
		{
			pauseMatch = Managers.GameState.MatchId;
			hostUsed = guestUsed = 0;
			pauseMenu = UnityEngine.Object.FindFirstObjectByType<PauseMenuUI>();
		}
		if (MatchPaused && PauseRemaining <= 0) ClearPause();
		if (PausePending)
		{
			if (Managers.GameState.State.IsFinished)
			{
				PausePending = false;
				nextFrame = 0.0;
			}
			else if (view.Flow.IsReady && !view.Flow.RollingSlots && !view.Flow.EffectsPreview && !view.IsReturningToPlay && !view.Pitch.IsCharging)
			{
				PausePending = false;
				MatchPaused = true;
				if (pendingHost) hostUsed++; else guestUsed++;
				resumeAt = Time.realtimeSinceStartupAsDouble + (pauseMenu ? pauseMenu.pauseSeconds : 30);
				scaleBeforePause = Time.timeScale;
				Time.timeScale = 0f;
				nextFrame = 0.0;
			}
		}
	}

	private void ClearPause()
	{
		if (MatchPaused && NetworkServer.active && Time.timeScale == 0f)
		{
			Time.timeScale = scaleBeforePause;
		}
		PausePending = false;
		MatchPaused = false;
	}

	public void Leave()
	{
		GetComponent<NetworkConnectionController>().Disconnect();
	}

	internal static bool IsFinishedGameScene()
	{
		if (SceneManager.GetActiveScene().name == "GameScene" && Managers.IsInitialized)
		{
			return Managers.GameState.State.IsFinished;
		}
		return false;
	}

	public void LeaveCompletedMatch()
	{
		manager.KeepCompletedMatchScene();
		Leave();
	}
}

}
