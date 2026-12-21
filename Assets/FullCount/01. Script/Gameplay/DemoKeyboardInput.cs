using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FullCount {

public sealed class DemoKeyboardInput : MonoBehaviour
{
	private const int KeyboardSource = int.MinValue;

	private PlayerController flow;

	private PitchInput pitch;

	private DemoAutoPitcher automatic;

	public void Configure(PlayerController game, PitchInput input, params Button[] buttons)
	{
		flow = game;
		pitch = input;
		automatic = game.GetComponent<DemoAutoPitcher>();
		foreach (Button button in buttons)
		{
			if (!(button == null))
			{
				CanvasGroup canvasGroup = button.GetComponent<CanvasGroup>();
				if (canvasGroup == null)
				{
					canvasGroup = button.gameObject.AddComponent<CanvasGroup>();
				}
				canvasGroup.alpha = 0f;
				canvasGroup.interactable = false;
				canvasGroup.blocksRaycasts = false;
				Navigation navigation = button.navigation;
				navigation.mode = Navigation.Mode.None;
				button.navigation = navigation;
			}
		}
	}

	private void Update()
	{
		Keyboard current = Keyboard.current;
		if (TutorialSession.Active || current == null || flow == null || pitch == null || !Application.isFocused || PauseMenuUI.IsPaused)
		{
			return;
		}
		if (NetworkGameSession.IsActive)
		{
			UpdateLan(current);
			return;
		}
		if (GameModeSelection.ComputerIsBatting || GameModeSelection.Current == GameMode.PitchingTest)
		{
			UpdatePitchAim(current);
			if (current.spaceKey.wasPressedThisFrame)
			{
				pitch.BeginCharge(int.MinValue);
			}
			if (current.spaceKey.wasReleasedThisFrame)
			{
				pitch.EndCharge(int.MinValue);
			}
			if (current.qKey.wasPressedThisFrame)
			{
				flow.GetComponent<PitchTrapdoor>().ToggleManual();
			}
			return;
		}
		if (current.spaceKey.wasPressedThisFrame)
		{
			if (flow.Preparation != null && flow.Preparation.RequiresReadyInput && flow.Preparation.CanSelect)
			{
				flow.Preparation.ConfirmReady();
				return;
			}
			flow.Swing();
		}
		if (current.qKey.wasPressedThisFrame)
		{
			flow.GetComponent<PitchTrapdoor>()?.ToggleManual();
		}
		if (GameModeSelection.Current == GameMode.LocalMultiplayer)
		{
			UpdatePitchAim(current);
			if (current.rightShiftKey.wasPressedThisFrame)
			{
				pitch.BeginCharge(int.MinValue);
			}
			if (current.rightShiftKey.wasReleasedThisFrame)
			{
				pitch.EndCharge(int.MinValue);
			}
		}
		else if (current.tKey.wasPressedThisFrame)
		{
			automatic.TogglePractice();
		}
		else if (flow.Preparation != null)
		{
			if (current.leftArrowKey.wasPressedThisFrame)
			{
				flow.Preparation.MoveLeft();
			}
			if (current.rightArrowKey.wasPressedThisFrame)
			{
				flow.Preparation.MoveRight();
			}
		}
	}

	private void OnDisable()
	{
		if (pitch != null)
		{
			pitch.Cancel();
		}
	}

	private void OnApplicationFocus(bool focused)
	{
		if (!focused && pitch != null)
		{
			pitch.CancelCharge();
			flow.Aim?.ReleaseAxis();
		}
	}

	private void UpdatePitchAim(Keyboard keyboard)
	{
		if (keyboard.sKey.wasPressedThisFrame)
		{
			flow.Aim?.ToggleType();
		}
		if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame || keyboard.leftArrowKey.wasReleasedThisFrame || keyboard.rightArrowKey.wasReleasedThisFrame)
		{
			int num = (keyboard.leftArrowKey.isPressed ? 1 : 0) - (keyboard.rightArrowKey.isPressed ? 1 : 0);
			if (num == 0)
			{
				flow.Aim?.ReleaseAxis();
			}
			else
			{
				flow.Aim?.SetAxis(num);
			}
		}
	}

	private void UpdateLan(Keyboard keyboard)
	{
		if (NetworkGameSession.LocalIsBatter)
		{
			if (keyboard.leftArrowKey.wasPressedThisFrame)
			{
				flow.Preparation.MoveLeft();
			}
			if (keyboard.rightArrowKey.wasPressedThisFrame)
			{
				flow.Preparation.MoveRight();
			}
			if (keyboard.spaceKey.wasPressedThisFrame)
			{
				if (flow.Preparation.RequiresReadyInput && flow.Preparation.CanSelect)
				{
					flow.Preparation.ConfirmReady();
				}
				else
				{
					flow.Swing();
				}
			}
		}
		else
		{
			UpdatePitchAim(keyboard);
			if (keyboard.spaceKey.wasPressedThisFrame)
			{
				pitch.BeginCharge(int.MinValue);
			}
			if (keyboard.spaceKey.wasReleasedThisFrame)
			{
				pitch.EndCharge(int.MinValue);
			}
			if (keyboard.qKey.wasPressedThisFrame)
			{
				flow.GetComponent<PitchTrapdoor>()?.ToggleManual();
			}
		}
	}
}

}
