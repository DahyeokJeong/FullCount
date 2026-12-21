using UnityEngine;

namespace FullCount {

public sealed class OccupiedBaseModels : MonoBehaviour
{
	[SerializeField]
	private GameObject runnerModel;

	[SerializeField]
	private Transform[] baseAnchors;

	private readonly GameObject[] runners = new GameObject[3];

	private GameState pendingState;

	private GameState displayedState;

	private PlayerController flow;

	private PlayResultDisplay resultDisplay;

	private TeamUniforms uniforms;

	private bool? runnerHome;

	private bool presentationActive;

	private void OnEnable()
	{
		flow = GetComponent<PlayerController>();
		resultDisplay = GetComponent<PlayResultDisplay>();
		uniforms = GetComponent<TeamUniforms>();
		runnerHome = null;
		Managers.GameState.StateChanged += QueueState;
		QueueState(Managers.GameState.State);
	}

	private void OnDisable()
	{
		if (Managers.IsInitialized)
		{
			Managers.GameState.StateChanged -= QueueState;
		}
		GameObject[] array = runners;
		foreach (GameObject gameObject in array)
		{
			if (gameObject != null)
			{
				gameObject.SetActive(value: false);
			}
		}
	}

	internal void SetPresentationActive(bool active)
	{
		if (active != presentationActive)
		{
			presentationActive = active;
			Refresh();
		}
	}

	private void QueueState(GameState snapshot)
	{
		pendingState = snapshot;
	}

	private void LateUpdate()
	{
		if (!(flow == null) && flow.IsReady && (!(resultDisplay != null) || !resultDisplay.IsReturningToPlay) && displayedState != pendingState)
		{
			displayedState = pendingState;
			Refresh();
		}
	}

	private void Refresh()
	{
		GameState gameState = displayedState;
		if (runnerModel == null || baseAnchors == null || baseAnchors.Length != 4)
		{
			return;
		}
		bool flag = base.isActiveAndEnabled && gameState != null && !gameState.IsFinished && !presentationActive && (resultDisplay == null || !resultDisplay.IsReturningToPlay);
		if (flag && runnerHome != !gameState.IsTop)
		{
			runnerHome = !gameState.IsTop;
			GameObject[] array = runners;
			foreach (GameObject gameObject in array)
			{
				if (gameObject != null)
				{
					uniforms?.ApplyRunner(gameObject, runnerHome);
				}
			}
		}
		ShowRunner(0, flag && gameState.FirstBase);
		ShowRunner(1, flag && gameState.SecondBase);
		ShowRunner(2, flag && gameState.ThirdBase);
	}

    private void ShowRunner(int index, bool show)
	{
		if (show && runners[index] == null)
		{
			Transform transform = baseAnchors[index];
			Transform transform2 = baseAnchors[index + 1];
			if (transform == null || transform2 == null)
			{
				return;
			}
			Vector3 forward = Vector3.ProjectOnPlane(transform2.position - transform.position, Vector3.up);
			if (forward.sqrMagnitude < 0.001f)
			{
				return;
			}
			GameObject gameObject = Object.Instantiate(runnerModel, transform.position + Vector3.up * 0.025f, Quaternion.LookRotation(forward), base.transform);
			gameObject.name = $"Runner_{index + 1}B";
			runners[index] = gameObject;
		}
		GameObject gameObject2 = runners[index];
        if(show && gameObject2) uniforms?.ApplyRunner(gameObject2,runnerHome);
		if (gameObject2 != null && gameObject2.activeSelf != show)
		{
			gameObject2.SetActive(show);
		}
	}
}

}
