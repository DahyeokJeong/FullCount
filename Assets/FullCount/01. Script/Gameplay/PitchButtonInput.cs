using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FullCount {

[RequireComponent(typeof(Button))]
public sealed class PitchButtonInput : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler, IPointerExitHandler, ICancelHandler
{
	[SerializeField]
	private PitchInput input;

	private bool held;

	private int pointer;

	public void Configure(PitchInput target)
	{
		input = target;
	}

	public void OnPointerDown(PointerEventData e)
	{
		if (!held && !PauseMenuUI.IsPaused && !input.IsCharging && e.button == PointerEventData.InputButton.Left && GetComponent<Button>().IsInteractable())
		{
			held = true;
			pointer = e.pointerId;
			input.BeginCharge(pointer);
		}
	}

	public void OnPointerUp(PointerEventData e)
	{
		if (held && e.pointerId == pointer)
		{
			held = false;
			input.EndCharge(pointer);
		}
	}

	public void OnPointerExit(PointerEventData e)
	{
		if (held && e.pointerId == pointer)
		{
			Cancel();
		}
	}

	public void OnCancel(BaseEventData e)
	{
		Cancel();
	}

	private void Cancel()
	{
		if (held)
		{
			held = false;
			if (input != null)
			{
				input.CancelCharge();
			}
		}
	}

	private void OnDisable()
	{
		Cancel();
	}

	private void OnApplicationFocus(bool focused)
	{
		if (!focused)
		{
			Cancel();
		}
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused)
		{
			Cancel();
		}
	}
}

}
