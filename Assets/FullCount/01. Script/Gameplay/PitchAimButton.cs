using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FullCount {

[RequireComponent(typeof(Button))]
public sealed class PitchAimButton : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler, IPointerExitHandler, ICancelHandler
{
	[SerializeField]
	private PitchAimController aim;

	[SerializeField]
	private int direction;

	private int pointer;

	private bool held;

	public void Configure(PitchAimController target, int axis)
	{
		aim = target;
		direction = axis;
	}

	public void OnPointerDown(PointerEventData e)
	{
		if (!held && !PauseMenuUI.IsPaused && e.button == PointerEventData.InputButton.Left && GetComponent<Button>().IsInteractable())
		{
			held = true;
			pointer = e.pointerId;
			aim.HoldDirection(direction, true);
		}
	}

	public void OnPointerUp(PointerEventData e)
	{
		if (e.pointerId == pointer)
		{
			Stop();
		}
	}

	public void OnPointerExit(PointerEventData e)
	{
		if (e.pointerId == pointer)
		{
			Stop();
		}
	}

	public void OnCancel(BaseEventData e)
	{
		Stop();
	}

	private void Stop()
	{
		if (held)
		{
			held = false;
			if (aim != null)
			{
				aim.HoldDirection(direction, false);
			}
		}
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused) Stop();
	}

	private void Update()
	{
		if (held && PauseMenuUI.IsPaused) Stop();
	}

	private void OnDisable()
	{
		Stop();
	}

	private void OnApplicationFocus(bool focused)
	{
		if (!focused)
		{
			Stop();
		}
	}
}

}
