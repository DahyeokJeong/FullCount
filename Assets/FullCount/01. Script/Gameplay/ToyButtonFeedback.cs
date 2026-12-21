using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FullCount {

[RequireComponent(typeof(Button))]
public sealed class ToyButtonFeedback : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler, IPointerExitHandler, ICancelHandler
{
	[SerializeField]
	private UIStyleSettings style;

	[SerializeField]
	private Image artwork;

	[SerializeField]
	private Sprite normal;

	[SerializeField]
	private Sprite disabled;

	[SerializeField]
	private Shadow shadow;

	private Button button;

	private bool held;

	private bool selected;

	public bool IsSelected => selected;

	public void SetSelected(bool value)
	{
		selected = value;
		Apply();
	}

	public void Configure(UIStyleSettings settings, Image image, Sprite idle, Sprite inactive, Shadow depth)
	{
		style = settings;
		artwork = image;
		normal = idle;
		disabled = inactive;
		shadow = depth;
		button = GetComponent<Button>();
		Apply();
	}

	private void Awake()
	{
		button = GetComponent<Button>();
	}

	private void LateUpdate()
	{
		Apply();
	}

	private void Apply()
	{
		if (!(artwork == null) && !(style == null) && !(button == null))
		{
			bool flag = button.isActiveAndEnabled && button.IsInteractable();
			if (!flag)
			{
				held = false;
			}
			artwork.sprite = ((!flag && disabled != null) ? disabled : normal);
			bool flag2 = held || selected;
			artwork.color = ((!flag && disabled == null) ? new Color(0.75f, 0.75f, 0.75f, 0.85f) : (selected ? new Color(0.92f, 0.92f, 0.92f, 1f) : Color.white));
			artwork.rectTransform.anchoredPosition = Vector2.down * (flag2 ? style.pressedDistance : 0f);
			if (shadow != null)
			{
				shadow.effectColor = style.shadowColor;
				shadow.effectDistance = Vector2.down * (flag2 ? 1f : style.shadowDistance);
			}
		}
	}

	public void OnPointerDown(PointerEventData e)
	{
		if (e.button == PointerEventData.InputButton.Left && button.IsInteractable())
		{
			held = true;
		}
	}

	public void OnPointerUp(PointerEventData e)
	{
		held = false;
	}

	public void OnPointerExit(PointerEventData e)
	{
		held = false;
	}

	public void OnCancel(BaseEventData e)
	{
		held = false;
	}

	private void OnDisable()
	{
		held = false;
		if (artwork != null)
		{
			artwork.rectTransform.anchoredPosition = Vector2.zero;
		}
	}
}

}
