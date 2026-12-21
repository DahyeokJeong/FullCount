using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class PitchCurveSelector : MonoBehaviour
{
	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private Button left;

	[SerializeField]
	private Button right;

	[SerializeField]
	private Text label;

	public void Configure(PlayerController game, Button a, Button b, Text status)
	{
		flow = game;
		left = a;
		right = b;
		label = status;
	}

	private void OnEnable()
	{
		left.onClick.AddListener(Left);
		right.onClick.AddListener(Right);
	}

	private void OnDisable()
	{
		left.onClick.RemoveListener(Left);
		right.onClick.RemoveListener(Right);
	}

	private void Left()
	{
		flow.TogglePitchCurve(-1);
	}

	private void Right()
	{
		flow.TogglePitchCurve(1);
	}

	private void Update()
	{
		Button button = left;
		bool interactable = (right.interactable = flow.CanChoosePitchCurve);
		button.interactable = interactable;
		left.image.color = ((flow.PitchCurveDirection == -1) ? new Color(0.12f, 0.55f, 0.85f) : new Color(0.2f, 0.2f, 0.2f));
		right.image.color = ((flow.PitchCurveDirection == 1) ? new Color(0.12f, 0.55f, 0.85f) : new Color(0.2f, 0.2f, 0.2f));
		label.text = ((flow.PitchCurveDirection == 0) ? "STRAIGHT" : ((flow.PitchCurveDirection < 0) ? "LEFT CURVE" : "RIGHT CURVE"));
	}
}

}
