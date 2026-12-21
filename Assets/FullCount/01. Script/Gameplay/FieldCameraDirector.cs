using UnityEngine;

namespace FullCount {

public sealed class FieldCameraDirector : MonoBehaviour
{
	[SerializeField]
	private Camera output;

	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private FieldCameraPoint batter;

	[SerializeField]
	private FieldCameraPoint overview;

	[SerializeField]
	private FieldCameraPoint pitcher;

	[SerializeField]
	[Min(0.05f)]
	private float blendDuration = 0.35f;

	private FieldCameraPoint current;

	private float blendTime;

	private Vector3 blendPosition;

	private Quaternion blendRotation;

	private float blendFov;

	private bool homeRunCloseUp;

	private bool sweetSpotShot;

	private bool logoReturnShot;

	private bool previewPitcherShot;
	private bool showingReels;

	public FieldCameraPoint BatterPoint => batter;

	private FieldCameraPoint ReadyPoint
	{
		get
		{
			if (!(pitcher != null) || (!previewPitcherShot && !GameModeSelection.ComputerIsBatting && GameModeSelection.Current != GameMode.PitchingTest && (!NetworkGameSession.IsActive || NetworkGameSession.LocalIsBatter)))
			{
				return batter;
			}
			return pitcher;
		}
	}

	public Camera Output => output;
	internal bool ShowsPlate => current && current != overview && !homeRunCloseUp && !logoReturnShot &&
		!showingReels && (!flow.HasBatContact || sweetSpotShot);

	public string CurrentShot
	{
		get
		{
			if (!(current != null))
			{
				return "";
			}
			return SceneObjectId.GetName(current);
		}
	}

	public void ConfigurePitcher(FieldCameraPoint point)
	{
		pitcher = point;
	}

	public void Configure(Camera camera, PlayerController game, FieldCameraPoint batterPoint, FieldCameraPoint overviewPoint)
	{
		output = camera;
		flow = game;
		batter = batterPoint;
		overview = overviewPoint;
	}

	private void Start()
	{
		if (output == null || flow == null || batter == null || overview == null)
		{
			Debug.LogError("Field camera points are missing.", this);
			base.enabled = false;
		}
		else
		{
			output.orthographic = false;
			Switch(ReadyPoint, instant: true);
		}
	}

	private void LateUpdate()
	{
		if (homeRunCloseUp || sweetSpotShot || logoReturnShot)
		{
			return;
		}
		if (flow.RollingSlots && flow.IsReady)
		{
			// Frame the entire arc from home plate, including both foul-line seats.
			showingReels = true;
			float halfFov = Mathf.Atan(1.05f / Mathf.Max(.6f, output.aspect));
			output.fieldOfView = 2f * halfFov * Mathf.Rad2Deg;
			output.transform.SetPositionAndRotation(new Vector3(0f, 7f, 0f), Quaternion.Euler(14f, 0f, 0f));
			return;
		}
		if (showingReels)
		{
			showingReels = false;
			Switch(ReadyPoint, instant: true);
		}
		if (flow.HasBatContact)
		{
			if (current != overview)
			{
				Switch(overview, instant: true);
			}
			return;
		}
		FieldCameraPoint readyPoint = ReadyPoint;
		if (current != readyPoint)
		{
			if (flow.IsResolved)
			{
				return;
			}
			Switch(readyPoint, instant: false);
		}
		Blend();
	}

	public void SetHomeRunCloseUp(Vector3 thirdBase, Vector3 home)
	{
		if (!(output == null))
		{
			Vector3 vector = thirdBase - home;
			Vector3 vector2 = home + vector * 0.42f + Vector3.up * 0.65f;
			Vector3 vector3 = Vector3.Cross(Vector3.up, vector.normalized);
			Vector3 vector4 = vector2 + vector3 * vector.magnitude * 0.62f + Vector3.up * vector.magnitude * 0.34f;
			output.transform.SetPositionAndRotation(vector4, Quaternion.LookRotation(vector2 - vector4));
			output.fieldOfView = 44f;
			homeRunCloseUp = true;
		}
	}

	[Header("Side change")]
	[SerializeField] private Vector3 changePosition=new Vector3(0,8,-3);
	[SerializeField] private float changeTilt=24f;
	[SerializeField] private float changeFov=40f;
	internal void BeginChangeShot()
	{
		BeginHomeRunOverview();
		if(!output)return;
		output.transform.SetPositionAndRotation(changePosition,Quaternion.Euler(changeTilt,0,0));
		output.fieldOfView=changeFov;
	}

	public void BeginHomeRunOverview()
	{
		if (!(output == null) && !(overview == null))
		{
			Switch(overview, instant: true);
			homeRunCloseUp = true;
		}
	}

	public void EndHomeRunCloseUp()
	{
		if (homeRunCloseUp)
		{
			homeRunCloseUp = false;
			if(!output || !flow || !overview || !batter)return;
			Switch(flow.HasBatContact ? overview : ReadyPoint, instant: true);
		}
	}

	internal void TogglePreviewRoleShot()
	{
		if (!(output == null) && !(pitcher == null) && !(batter == null))
		{
			previewPitcherShot = !previewPitcherShot;
			Switch(ReadyPoint, instant: true);
		}
	}

	internal void ResetPreviewRoleShot()
	{
		if (previewPitcherShot)
		{
			previewPitcherShot = false;
			if (output != null && ReadyPoint != null && !flow.HasBatContact)
			{
				Switch(ReadyPoint, instant: true);
			}
		}
	}

	internal void BeginSweetSpotShot()
	{
		if (!(output == null) && !(ReadyPoint == null) && !homeRunCloseUp)
		{
			Switch(ReadyPoint, instant: true);
			sweetSpotShot = true;
		}
	}

	internal void EndSweetSpotShot()
	{
		if (sweetSpotShot)
		{
			sweetSpotShot = false;
			// Effect teardown can run after the scene camera has already been destroyed.
			if (!homeRunCloseUp && output && flow && isActiveAndEnabled)
			{
				var point = flow.HasBatContact ? overview : ReadyPoint;
				if (point) Switch(point, instant: true);
			}
		}
	}

	internal void CutToReadyForLogo()
	{
		if (!(output == null) && !(ReadyPoint == null))
		{
			logoReturnShot = true;
			Switch(ReadyPoint, instant: true);
		}
	}

	internal void HoldForLogoReturn()
	{
		logoReturnShot = true;
	}

	internal void FinishLogoReturn()
	{
		logoReturnShot = false;
	}

	private void Switch(FieldCameraPoint point, bool instant)
	{
		current = point;
		blendPosition = output.transform.position;
		blendRotation = output.transform.rotation;
		blendFov = output.fieldOfView;
		blendTime = (instant ? blendDuration : 0f);
		if (instant)
		{
			output.transform.SetPositionAndRotation(point.transform.position, point.transform.rotation);
			output.fieldOfView = point.FieldOfView;
		}
	}

	private void Blend()
	{
		blendTime = Mathf.Min(blendDuration, blendTime + Time.deltaTime);
		float t = Mathf.SmoothStep(0f, 1f, blendTime / blendDuration);
		output.transform.SetPositionAndRotation(Vector3.Lerp(blendPosition, current.transform.position, t), Quaternion.Slerp(blendRotation, current.transform.rotation, t));
		output.fieldOfView = Mathf.Lerp(blendFov, current.FieldOfView, t);
	}
}

}

