using UnityEngine;
using UnityEngine.Device;

namespace FullCount {

[RequireComponent(typeof(RectTransform))]
[ExecuteAlways]
public sealed class SafeAreaLayout : MonoBehaviour
{
	[SerializeField]
	private Vector2 referenceLayoutSize;

	private Rect last;

	private Vector2Int size;

	private Vector2 lastParentSize;

	private DrivenRectTransformTracker previewLayout;

	private bool UsesReferenceLayout
	{
		get
		{
			if (referenceLayoutSize.x > 0f)
			{
				return referenceLayoutSize.y > 0f;
			}
			return false;
		}
	}

	private Vector2 ParentSize => ((RectTransform)base.transform.parent).rect.size;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void ConfigureMobile()
	{
		if (!UnityEngine.Application.isMobilePlatform) return;
		UnityEngine.Application.targetFrameRate = 60;
		UnityEngine.Application.runInBackground = false;
	}

	private void OnEnable()
	{
		if (UnityEngine.Application.isPlaying || UsesReferenceLayout)
		{
			Refresh();
			Canvas.preWillRenderCanvases += RefreshIfChanged;
		}
	}

	private void OnDisable()
	{
		Canvas.preWillRenderCanvases -= RefreshIfChanged;
		previewLayout.Clear();
	}

	private void OnApplicationPause(bool paused)
	{
		if (!paused && isActiveAndEnabled && UnityEngine.Application.isPlaying) Refresh();
	}

	private void RefreshIfChanged()
	{
		if (last != UnityEngine.Device.Screen.safeArea || size.x != UnityEngine.Device.Screen.width || size.y != UnityEngine.Device.Screen.height || (UsesReferenceLayout && lastParentSize != ParentSize))
		{
			Refresh();
		}
	}

	public void Refresh()
	{
		if (UnityEngine.Device.Screen.width > 0 && UnityEngine.Device.Screen.height > 0)
		{
			last = UnityEngine.Device.Screen.safeArea;
			size = new Vector2Int(UnityEngine.Device.Screen.width, UnityEngine.Device.Screen.height);
			Apply(last, size);
		}
	}

	public void Apply(Rect safeArea, Vector2 screenSize)
	{
		if (screenSize.x <= 0f || screenSize.y <= 0f || safeArea.width <= 0f || safeArea.height <= 0f)
		{
			return;
		}
		RectTransform rectTransform = (RectTransform)base.transform;
		if (UsesReferenceLayout)
		{
			lastParentSize = ParentSize;
			Vector2 vector = Vector2.Scale(b: new Vector2(safeArea.width / screenSize.x, safeArea.height / screenSize.y), a: lastParentSize);
			float num = Mathf.Min(vector.x / referenceLayoutSize.x, vector.y / referenceLayoutSize.y);
			if (!(num <= 0f))
			{
				previewLayout.Clear();
				if (!UnityEngine.Application.isPlaying)
				{
					previewLayout.Add(this, rectTransform, DrivenTransformProperties.Anchors | DrivenTransformProperties.Scale | DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.SizeDelta);
				}
				Vector2 vector2 = new Vector2(safeArea.center.x / screenSize.x, safeArea.center.y / screenSize.y);
				Vector2 anchorMin = (rectTransform.anchorMax = vector2);
				rectTransform.anchorMin = anchorMin;
				rectTransform.sizeDelta = referenceLayoutSize;
				rectTransform.anchoredPosition = Vector2.zero;
				rectTransform.localScale = new Vector3(num, num, 1f);
			}
		}
		else
		{
			rectTransform.anchorMin = new Vector2(safeArea.xMin / screenSize.x, safeArea.yMin / screenSize.y);
			rectTransform.anchorMax = new Vector2(safeArea.xMax / screenSize.x, safeArea.yMax / screenSize.y);
			Vector2 anchorMin = (rectTransform.offsetMax = Vector2.zero);
			rectTransform.offsetMin = anchorMin;
		}
	}
}

}
