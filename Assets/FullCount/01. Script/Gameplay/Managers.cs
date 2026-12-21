using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FullCount {

public sealed class Managers : MonoBehaviour
{
	private static Managers instance;

	private readonly GameStateManager gameState = new GameStateManager();

	private readonly MatchRecordStore matchRecords = new MatchRecordStore();

	private LoadingManager loading;

	public static GameStateManager GameState
	{
		get
		{
			Initialize();
			return TutorialSession.Match ?? instance.gameState;
		}
	}

	public static bool IsInitialized => instance != null;

	public static LoadingManager Loading
	{
		get
		{
			Initialize();
			Managers managers = instance;
			LoadingManager loadingManager = managers.loading;
			if ((object)loadingManager == null)
			{
				LoadingManager obj = instance.GetComponent<LoadingManager>() ?? instance.gameObject.AddComponent<LoadingManager>();
				LoadingManager loadingManager2 = obj;
				managers.loading = obj;
				loadingManager = loadingManager2;
			}
			return loadingManager;
		}
	}

	public static void Initialize()
	{
		if (instance == null)
		{
			instance = UnityEngine.Object.FindFirstObjectByType<Managers>(FindObjectsInactive.Include);
			if (instance == null)
			{
				GameObject gameObject = GameObject.Find("@Managers") ?? new GameObject("@Managers");
				instance = gameObject.GetComponent<Managers>() ?? gameObject.AddComponent<Managers>();
			}
		}
		instance.gameState.Init();
	}

	private void Awake()
	{
		if (instance != null && instance != this)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		instance = this;
		base.transform.SetParent(null);
		UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		gameState.Init();
		gameState.MatchCompleted += SaveMatchRecord;
	}

	private void SaveMatchRecord(Guid matchId, GameState state)
	{
		if (SceneManager.GetActiveScene().name == "GameScene")
		{
			matchRecords.SaveCompleted(matchId, state, GameModeSelection.Current);
		}
	}

	private void OnDestroy()
	{
		if (!(instance != this))
		{
			gameState.Clear();
			instance = null;
		}
	}
}

}
