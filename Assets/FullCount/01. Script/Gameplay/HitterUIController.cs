using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class HitterUIController : MonoBehaviour
{
	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private Button swing;
	internal Button SwingKey => swing;
	internal Button Previous => left;
	internal Button Next => right;

	[SerializeField]
	private Button left;

	[SerializeField]
	private Button right;

	[SerializeField]
	private Button ready;

	[SerializeField]
	private RectTransform predictionArea;

	private Vector2 centerPosition;
	private float baseWidth,baseHeight;
	private BonusDirector bonuses;

	[SerializeField]
	[Min(0f)]
	private float laneGap = 20f;

	[SerializeField]
	private BatSwing bat;

	[SerializeField]
	private PitchCurve curve;

	[SerializeField]
	private PitchPreviewUI preview;

	private Vector3[] corners = new Vector3[4];
	private FieldCameraDirector fieldCamera;
	private Canvas predictionCanvas;

	private BatImpactProfile impact;

	private CanvasGroup group;

	private SphereCollider ballCollider;

	public RectTransform PredictionArea => predictionArea;

	public float LaneSpacing => baseWidth + laneGap;

	private void Awake()
	{
		centerPosition = predictionArea.anchoredPosition;
		baseWidth = predictionArea.rect.width;
        baseHeight=predictionArea.rect.height;
		bonuses = flow.GetComponent<BonusDirector>();
		impact = bat.GetComponent<BatImpactProfile>();
		ballCollider = curve.GetComponent<SphereCollider>();
	}

	public void Configure(PlayerController player, Button swingButton, Button leftButton, Button rightButton, Button readyButton, RectTransform area)
	{
		flow = player;
		swing = swingButton;
		left = leftButton;
		right = rightButton;
		ready = readyButton;
		predictionArea = area;
		centerPosition = area.anchoredPosition;
		baseWidth = area.rect.width;
        baseHeight=area.rect.height;
		bonuses = player.GetComponent<BonusDirector>();
		bat = Object.FindFirstObjectByType<BatSwing>();
		curve = Object.FindFirstObjectByType<PitchCurve>();
		preview = player.GetComponent<PitchPreviewUI>();
	}

	private PressAction pressInput;

	private void OnEnable()
	{
		pressInput = PressAction.Bind(swing, Swing);
		left.onClick.AddListener(Left);
		right.onClick.AddListener(Right);
		if (ready != null)
		{
			ready.onClick.AddListener(Ready);
		}
	}

	private void OnDisable()
	{
		if (pressInput) pressInput.Unbind();
		left.onClick.RemoveListener(Left);
		right.onClick.RemoveListener(Right);
		if (ready != null)
		{
			ready.onClick.RemoveListener(Ready);
		}
	}

	private void Swing()
	{
		if (!PauseMenuUI.IsPaused)
		{
			flow.Swing();
		}
	}

	private void Left()
	{
		if (!PauseMenuUI.IsPaused)
		{
			flow.Preparation.MoveLeft();
		}
	}

	private void Right()
	{
		if (!PauseMenuUI.IsPaused)
		{
			flow.Preparation.MoveRight();
		}
	}

	private void Ready()
	{
		if (!PauseMenuUI.IsPaused)
		{
			flow.Preparation.ConfirmReady();
		}
	}

	private void LateUpdate()
	{
		if (!NetworkGameSession.IsActive)
		{
			if (group == null && !TryGetComponent<CanvasGroup>(out group))
			{
				group = base.gameObject.AddComponent<CanvasGroup>();
			}
			bool flag = !flow.RollingSlots && !GameModeSelection.ComputerIsBatting && GameModeSelection.Current != GameMode.PitchingTest;
			group.alpha = (flag ? 1f : 0f);
			CanvasGroup canvasGroup = group;
			bool interactable = (group.blocksRaycasts = flag);
			canvasGroup.interactable = interactable;
		}
		BatterPositionController preparation = flow.Preparation;
		if (!(preparation == null))
		{
			if (ready != null)
			{
				ready.gameObject.SetActive(preparation.RequiresReadyInput && preparation.CanSelect);
			}
			left.interactable = preparation.CanSelect && preparation.SelectedIndex > 0 && !PauseMenuUI.IsPaused;
			right.interactable = preparation.CanSelect && preparation.SelectedIndex < 2 && !PauseMenuUI.IsPaused;
			swing.interactable = !PauseMenuUI.IsPaused;
			float scale=(bonuses?bonuses.ContactTier:0) switch {1=>1.10f,2=>1.25f,3=>1.5f,_=>1f};
            float width=baseWidth*scale;
            if(!Mathf.Approximately(predictionArea.rect.height,baseHeight*scale))
                predictionArea.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,baseHeight*scale);
			if (!Mathf.Approximately(predictionArea.rect.width, width))
				predictionArea.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
			PositionPrediction(preparation.PredictionIndex);
			bool flag3 = flow.IsReady || flow.IsPitchCommitted || flow.IsPitching;
			predictionArea.gameObject.SetActive(flag3);
			if (flag3 && (flow.IsReady || flow.IsPitchCommitted))
			{
				Calibrate();
			}
		}
	}

	private void PositionPrediction(int index)
	{
		if (!predictionCanvas) predictionCanvas = predictionArea.GetComponentInParent<Canvas>(true);
		var position = centerPosition;
		// Keep vertical safe-area placement, but align the middle lane with the full viewport.
		if (predictionCanvas && predictionArea.parent is RectTransform parent)
		{
			var root = (RectTransform)predictionCanvas.rootCanvas.transform;
			var center = parent.InverseTransformPoint(root.TransformPoint(root.rect.center));
			position.x = center.x - parent.rect.center.x;
		}
		position.x += (index - 1) * LaneSpacing;
		predictionArea.anchoredPosition = position;
	}

	public void Calibrate()
	{
		if (!predictionCanvas) predictionCanvas = predictionArea.GetComponentInParent<Canvas>();
		if (!predictionCanvas || predictionArea.rect.width <= 0f) return;
		Camera camera = Camera.main;
		if (camera == null)
		{
			return;
		}
		if (!fieldCamera) fieldCamera = Object.FindFirstObjectByType<FieldCameraDirector>();
		FieldCameraPoint fieldCameraPoint = fieldCamera ? fieldCamera.BatterPoint : null;
		Vector3 position = camera.transform.position;
		Quaternion rotation = camera.transform.rotation;
		float fieldOfView = camera.fieldOfView;
		if (fieldCameraPoint != null)
		{
			camera.transform.SetPositionAndRotation(fieldCameraPoint.transform.position, fieldCameraPoint.transform.rotation);
			camera.fieldOfView = fieldCameraPoint.FieldOfView;
		}
		try
		{
			predictionArea.GetWorldCorners(corners);
			Camera cam = predictionCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : predictionCanvas.worldCamera;
			float x = RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[2]) * 0.5f).x;
			float num = Mathf.Abs(RectTransformUtility.WorldToScreenPoint(cam, corners[3]).x - RectTransformUtility.WorldToScreenPoint(cam, corners[0]).x) * 0.5f;
			float num2 = num * 2f * LaneSpacing / predictionArea.rect.width;
			float num3 = x - (float)(flow.Preparation.PredictionIndex - 1) * num2;
			float ballScreenY = camera.WorldToScreenPoint(new Vector3(flow.PitchOrigin.x, bat.transform.position.y, bat.transform.position.z)).y;
			Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, bat.transform.position.z));
			float num4 = WorldX(num3);
			float num5 = WorldX(num3 - num2);
			float num6 = WorldX(num3 + num2);
			float num7 = Mathf.Abs(WorldX(num3 + num) - num4);
			if (!(num7 < 0.01f))
			{
				preview.ConfigurePredictionLanes(num5, num4, num6, num7);
				float WorldY(Vector3 corner)
				{
					Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, corner);
					var ray = camera.ScreenPointToRay(new Vector3(num3, screen.y, 0));
					return plane.Raycast(ray, out float length) ? ray.GetPoint(length).y : float.NaN;
				}
				preview.SetPredictionHeight(WorldY(corners[0]), WorldY(corners[2]));
				float num8 = ballCollider.radius * Mathf.Abs(ballCollider.transform.lossyScale.x);
				float num9 = impact.Length * Mathf.Abs(bat.transform.lossyScale.x);
				// Contact widens the batter's window only. Pitch locations use the original width.
				float pitchHalfWidth = Mathf.Abs(WorldX(num3 + num * baseWidth / predictionArea.rect.width) - num4);
				curve.ConfigureArrivalTargets(num5, num6, pitchHalfWidth, bat.transform.position.x + num8 * 0.4f, bat.transform.position.x + num9 + num8 * 0.5f);
			}
			float WorldX(float screenX)
			{
				Ray ray = camera.ScreenPointToRay(new Vector3(screenX, ballScreenY, 0f));
				if (!plane.Raycast(ray, out float enter))
				{
					return flow.PitchOrigin.x;
				}
				return ray.GetPoint(enter).x;
			}
		}
		finally
		{
			camera.transform.SetPositionAndRotation(position, rotation);
			camera.fieldOfView = fieldOfView;
		}
	}
}

}

