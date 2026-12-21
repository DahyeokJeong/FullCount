using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class SceneLoadingView : MonoBehaviour
{
	[SerializeField]
	private RectTransform progressFill;

	[SerializeField]
	private RectTransform logo;

	[SerializeField]
	private Text percentage;

	private int previousPercentage = -1;

	private Vector3 logoScale;

	private void Awake()
	{
		if (logo != null)
		{
			logoScale = logo.localScale;
		}
	}

	private void Update()
	{
		float progress = Managers.Loading.Progress;
		if (progressFill != null)
		{
			progressFill.anchorMax = new Vector2(progress, 1f);
		}
		if (logo != null)
		{
			logo.localScale = logoScale * (1f + 0.025f * Mathf.Sin(Time.unscaledTime * 2f));
		}
		int num = Mathf.RoundToInt(progress * 100f);
		if (percentage != null && num != previousPercentage)
		{
			percentage.text = $"LOADING... ( {num} / 100 )";
		}
		previousPercentage = num;
	}
}

}
