using UnityEngine;

namespace FullCount {

public sealed class PitchMistakeIndicator : MonoBehaviour
{
	[SerializeField]
	private Renderer display;

	public bool IsVisible
	{
		get
		{
			if (display != null)
			{
				return display.enabled;
			}
			return false;
		}
	}

	public void Configure(Renderer renderer)
	{
		display = renderer;
		display.enabled = false;
	}

	public void Show(Vector3 origin)
	{
		base.transform.position = origin + Vector3.up * 0.8f;
		if (Camera.main != null)
		{
			base.transform.rotation = Camera.main.transform.rotation;
		}
		display.enabled = true;
	}

	public void Hide()
	{
		if (display != null)
		{
			display.enabled = false;
		}
	}
}

}
