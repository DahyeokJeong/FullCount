using UnityEngine;

namespace FullCount {

public sealed class PitchAimController : MonoBehaviour
{
	[SerializeField]
	[Min(0.1f)]
	private float adjustmentSpeed = 0.75f;

	[SerializeField]
	[Min(0.05f)]
	private float outsidePitchMargin = 0.45f;

	private PlayerController flow;

	private int axis;
	private int heldDirections;

	internal void HoldDirection(int direction, bool down)
	{
		int bit = direction < 0 ? 1 : 2;
		if (down)
		{
			if (PauseMenuUI.IsPaused) return;
			heldDirections |= bit;
			SetAxis(direction);
		}
		else if ((heldDirections & bit) != 0)
		{
			heldDirections &= ~bit;
			if (heldDirections == 0) ReleaseAxis();
			else SetAxis(heldDirections == 1 ? -1 : 1);
		}
	}

	public float Course { get; private set; }

	public bool Slider { get; private set; }

	public bool IsCentralStraight
	{
		get
		{
			if (!Slider)
			{
				return Mathf.Abs(Course) < 0.001f;
			}
			return false;
		}
	}

	private void Awake()
	{
		flow = GetComponent<PlayerController>();
	}

	public void SetAxis(int direction)
	{
		direction = Mathf.Clamp(direction, -1, 1);
		if (!NetworkGameSession.Route(GameNetworkAction.Aim, direction))
		{
			axis = (flow.CanChoosePitchCurve ? direction : 0);
		}
	}

	public void ToggleType()
	{
		if (!NetworkGameSession.Route(GameNetworkAction.PitchType) && flow.CanChoosePitchCurve)
		{
			Slider = !Slider;
		}
	}

	private void Update()
	{
		if (!NetworkGameSession.IsRemote)
		{
			if (!flow.CanChoosePitchCurve)
			{
				axis = 0;
			}
			else if (axis != 0)
			{
				Course = Mathf.Clamp(Course + (float)axis * adjustmentSpeed * Time.deltaTime, -1f, 1f);
			}
		}
	}

	public void Center()
	{
		heldDirections = 0;
		Course = 0f;
		axis = 0;
		Slider = false;
	}

	public void ApplyNetwork(float course, bool slider)
	{
		Course = course;
		Slider = slider;
	}

	public float TargetX(PitchCurve curve, float referenceZ)
	{
		float x = flow.PitchOrigin.x;
		if (Mathf.Abs(Course) < 0.0001f)
		{
			return x;
		}
		int num = ((!(Course < 0f)) ? 1 : (-1));
		Vector3 center;
		float halfWidth;
		float b = ((!flow.TryGetStrikeZone(out center, out halfWidth)) ? curve.EstimateArrival(flow.PitchOrigin, referenceZ, referenceZ, num, 1f).x : (center.x + (float)num * (halfWidth + flow.BallRadius + outsidePitchMargin)));
		return Mathf.Lerp(x, b, Mathf.Abs(Course));
	}

	public void ReleaseAxis()
	{
		heldDirections = 0;
		SetAxis(0);
		if (!NetworkGameSession.IsRemote && Mathf.Abs(Course) < 0.04f)
		{
			Course = 0f;
		}
	}
}

}
