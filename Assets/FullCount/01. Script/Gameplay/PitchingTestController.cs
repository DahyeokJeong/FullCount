using UnityEngine;

namespace FullCount {

[DefaultExecutionOrder(-200)]
public sealed class PitchingTestController : MonoBehaviour
{
	private PlayerController flow;

	private void Awake()
	{
		GameModeSelection.Current = GameMode.PitchingTest;
	}

	private void Start()
	{
		flow = Object.FindFirstObjectByType<PlayerController>();
		flow.GetComponent<GameController>().NewGame();
		flow.GetComponent<DemoAutoPitcher>().StopPractice();
		flow.SetAutomaticPitching(value: false);
		HitterUIController hitterUIController = Object.FindFirstObjectByType<HitterUIController>(FindObjectsInactive.Include);
		if (hitterUIController != null)
		{
			CanvasGroup canvasGroup = hitterUIController.GetComponent<CanvasGroup>();
			if (canvasGroup == null)
			{
				canvasGroup = hitterUIController.gameObject.AddComponent<CanvasGroup>();
			}
			canvasGroup.alpha = 0f;
			CanvasGroup canvasGroup2 = canvasGroup;
			bool interactable = (canvasGroup.blocksRaycasts = false);
			canvasGroup2.interactable = interactable;
		}
	}

	private void Update()
	{
		if (flow != null && flow.IsReady && !flow.Preparation.IsPrepared)
		{
			flow.Preparation.ConfirmReady();
		}
	}
}

}
