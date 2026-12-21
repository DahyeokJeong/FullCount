using System.Collections;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FullCount {

public sealed class LoadingManager : MonoBehaviour
{
	[SerializeField]
	private string loadingScene = "LoadingScene";

	private const float ReadyProgress = 0.9f;

	private const float ReadyHoldSeconds = 3f;

	private AsyncOperation destinationLoad;

	private bool loading;

	private bool showingLoadingScene;

	private bool readyToActivate;

	public bool IsLoading
	{
		get
		{
			if (!loading)
			{
				return NetworkManager.loadingSceneAsync != null;
			}
			return true;
		}
	}

	public float Progress
	{
		get
		{
			AsyncOperation asyncOperation = destinationLoad ?? NetworkManager.loadingSceneAsync;
			if (showingLoadingScene)
			{
				if (!readyToActivate)
				{
					return Mathf.Min(destinationLoad?.progress ?? 0f, 0.9f);
				}
				return 1f;
			}
			if (asyncOperation != null)
			{
				return Mathf.Clamp01(asyncOperation.progress / 0.9f);
			}
			return 0f;
		}
	}

	public bool TryLoad(string scene, bool showLoadingScene = false)
	{
		if (IsLoading || !Application.CanStreamedLevelBeLoaded(scene))
		{
			return false;
		}
		loading = true;
		StartCoroutine(Load(scene, showLoadingScene));
		return true;
	}

	private IEnumerator Load(string scene, bool showLoadingScene)
	{
		if (showLoadingScene && !string.IsNullOrEmpty(loadingScene) && scene != loadingScene && Application.CanStreamedLevelBeLoaded(loadingScene))
		{
			AsyncOperation asyncOperation = SceneManager.LoadSceneAsync(loadingScene, LoadSceneMode.Additive);
			if (asyncOperation != null)
			{
				showingLoadingScene = true;
				yield return asyncOperation;
				yield return null;
			}
		}
		destinationLoad = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
		if (destinationLoad != null)
		{
			if (showingLoadingScene)
			{
				destinationLoad.allowSceneActivation = false;
				while (destinationLoad.progress < 0.9f)
				{
					yield return null;
				}
				yield return new WaitForSecondsRealtime(3f);
				readyToActivate = true;
				yield return null;
				destinationLoad.allowSceneActivation = true;
			}
			yield return destinationLoad;
		}
		else if (showingLoadingScene)
		{
			yield return SceneManager.UnloadSceneAsync(loadingScene);
		}
		LoadingManager loadingManager = this;
		LoadingManager loadingManager2 = this;
		bool flag = false;
		loadingManager2.readyToActivate = false;
		loadingManager.showingLoadingScene = flag;
		destinationLoad = null;
		loading = false;
	}
}

}
