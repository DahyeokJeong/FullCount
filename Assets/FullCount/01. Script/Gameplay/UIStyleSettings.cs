using UnityEngine;

namespace FullCount {

[CreateAssetMenu(menuName = "FullCount/UI Style")]
public sealed class UIStyleSettings : ScriptableObject
{
	public Color cream = new Color32(byte.MaxValue, 240, 211, byte.MaxValue);

	public Color navy = new Color32(16, 38, 64, byte.MaxValue);

	public Color orange = new Color32(248, 142, 38, byte.MaxValue);

	public Color shadowColor = new Color(0.04f, 0.09f, 0.16f, 0.28f);

	[Min(0f)]
	public float pressedDistance = 4f;

	[Min(0f)]
	public float shadowDistance = 6f;

	public Sprite logo;

	public Sprite pitch;

	public Sprite pitchDisabled;

	public Sprite swing;

	public Sprite swingDisabled;

	public Sprite commonButton;
}

}
