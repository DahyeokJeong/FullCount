using UnityEngine;


namespace FullCount {

[RequireComponent(typeof(PlayerController))]
public sealed class GameModeController : MonoBehaviour
{
	private PlayerController flow;

	private PinballBall ball;

	private float resultTime;

	private float settleTime;

	public bool IsMultiplayer => GameModeSelection.Current != GameMode.Single;

	private void Start()
	{
		flow = GetComponent<PlayerController>();
		ball = Object.FindFirstObjectByType<PinballBall>();
		if (IsMultiplayer)
		{
			GetComponent<DemoAutoPitcher>().StopPractice();
			flow.SetAutomaticPitching(value: false);
		}
	}

	private void Update()
	{
		if (!IsMultiplayer || flow == null || (TryGetComponent<PlayResultDisplay>(out var component) && component.isActiveAndEnabled))
		{
			return;
		}
		if (!flow.IsResolved)
		{
			resultTime = (settleTime = 0f);
			return;
		}
		settleTime += Time.deltaTime;
		if (!ball.IsSettling || !(settleTime < 15f))
		{
			resultTime += Time.deltaTime;
			if (resultTime >= 1.5f)
			{
				flow.ResetPlay();
				resultTime = (settleTime = 0f);
			}
		}
	}

	public void ReturnToLobby()
	{
		if (NetworkGameSession.IsActive)
		{
			if (!NetworkGameSession.IsFinishedGameScene())
			{
				NetworkGameSession.Instance.Leave();
				return;
			}
			NetworkGameSession.Instance.LeaveCompletedMatch();
		}
		Managers.Loading.TryLoad("LobbyScene");
	}
}

}
