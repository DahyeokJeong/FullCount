using UnityEngine;

namespace FullCount {

[DisallowMultipleComponent]
public sealed class SceneObjectId : MonoBehaviour
{
	[SerializeField]
	[HideInInspector]
	private string originalName;

	public void Initialize(string value)
	{
		if (string.IsNullOrEmpty(originalName))
		{
			originalName = value;
		}
	}

	public static string GetName(Object value)
	{
		if (value == null)
		{
			return "";
		}
		GameObject gameObject = value as GameObject;
		if (value is Component component)
		{
			gameObject = component.gameObject;
		}
		if (gameObject != null && gameObject.TryGetComponent<SceneObjectId>(out var component2) && !string.IsNullOrEmpty(component2.originalName))
		{
			return component2.originalName;
		}
		return value.name;
	}
}

}
