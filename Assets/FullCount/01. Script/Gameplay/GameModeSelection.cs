using UnityEngine.SceneManagement;

namespace FullCount {

public static class GameModeSelection
{
	public static GameMode Current { get; set; }
	internal static bool? DebugPitcher { get; set; }

	internal static bool IsSingleMatch
	{
		get
		{
			if (Current == GameMode.Single)
			{
				var scene = SceneManager.GetActiveScene().name;
				return scene == "GameScene" || (UnityEngine.Application.isEditor && scene == "TestScene");
			}
			return false;
		}
	}

	internal static bool ComputerIsBatting
	{
		get
		{
			if (IsSingleMatch)
			{
				return DebugPitcher ?? (Managers.GameState.IsAwayBatting != TutorialSession.Active);
			}
			return false;
		}
	}
}

}

