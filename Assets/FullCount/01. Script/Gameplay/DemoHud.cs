using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class DemoHud : MonoBehaviour
{
	[SerializeField]
	private Text status;

	[SerializeField]
	private Image chargeFill;

	public void Configure(Text label, Image fill)
	{
		status = label;
		chargeFill = fill;
	}

	public void Show(string message)
	{
		if (status != null)
		{
			status.text = message;
		}
	}

	public void ShowCharge(float value)
	{
		if (chargeFill != null)
		{
			chargeFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(value), 1f, 1f);
		}
	}
}

}
