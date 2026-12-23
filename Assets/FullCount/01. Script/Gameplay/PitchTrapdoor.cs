using UnityEngine;

namespace FullCount {

public sealed class PitchTrapdoor : MonoBehaviour
{
	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private Rigidbody hinge;

	[SerializeField]
	private Collider closedBoard;

	[SerializeField]
	private Collider openBoard;

	[SerializeField]
	private Collider apertureWalls;

	[SerializeField]
	[Range(0f, 1f)]
	private float automaticChance = 0.25f;

	[SerializeField]
	private float openingAngle = -60f;

	[SerializeField]
	private bool straightPitchesOnly;

	private float angle;

	private float pending = -1f;

	private BoxCollider panelCollider;

	private bool opened;

	private bool mistakeLocked;

	private Collider capturedBall;

	public bool IsMistakeLocked => mistakeLocked;

	public bool IsOpen => angle < -45f;

	public bool IsAcceptingBall
	{
		get
		{
			if (opened && !mistakeLocked && !flow.WasTimeoutPitch)
			{
				GameController component = flow.GetComponent<GameController>();
				if ((object)component == null)
				{
					return true;
				}
				return !component.IsTimeoutPending;
			}
			return false;
		}
	}

	public bool CanOperate
	{
		get
		{
			if (flow != null && !mistakeLocked && !flow.HasBatContact && !flow.WasTimeoutPitch)
			{
				GameController component = flow.GetComponent<GameController>();
				if (((object)component == null || !component.IsTimeoutPending) && (!flow.UsesPitchAim || flow.Aim.IsCentralStraight) && (flow.IsReady || flow.IsPitchCommitted || flow.IsPitching))
				{
					if (!flow.IsReady && straightPitchesOnly)
					{
						return flow.PitchCurveDirection == 0;
					}
					return true;
				}
			}
			return false;
		}
	}

	internal Quaternion PreviewRotation(bool open,float dt) =>
        Quaternion.Euler(Mathf.MoveTowards(angle,open ? openingAngle : 0f,400f*dt),0,0);

    public Quaternion NetworkRotation => hinge.rotation;

	public void AllowCapturedBallBelowBoard(Collider ball)
	{
		RestoreBoardCollisions();
		capturedBall = ball;
		Physics.IgnoreCollision(ball, openBoard, ignore: true);
		Physics.IgnoreCollision(ball, closedBoard, ignore: true);
	}

	private void RestoreBoardCollisions()
	{
		if (!(capturedBall == null))
		{
			Physics.IgnoreCollision(capturedBall, openBoard, ignore: false);
			Physics.IgnoreCollision(capturedBall, closedBoard, ignore: false);
			capturedBall = null;
		}
	}

	public void Configure(PlayerController game, Rigidbody pivot, Collider closedFloor, Collider openFloor, Collider walls)
	{
		flow = game;
		hinge = pivot;
		closedBoard = closedFloor;
		openBoard = openFloor;
		apertureWalls = walls;
	}

	private void OnEnable()
	{
		if (flow != null)
		{
			flow.PlayReset += ResetDoor;
			flow.Pitched += OnPitch;
		}
	}

	private void OnDisable()
	{
		RestoreBoardCollisions();
		if (flow != null)
		{
			flow.PlayReset -= ResetDoor;
			flow.Pitched -= OnPitch;
		}
	}

	private void OnPitch(float speed)
	{
		if (straightPitchesOnly && flow.PitchCurveDirection != 0)
		{
			opened = false;
			pending = -1f;
		}
		else if (flow.WasTimeoutPitch)
		{
			LockForMistake();
		}
		else if (!TutorialSession.First && flow.AutomaticPitching && (!straightPitchesOnly || flow.PitchCurveDirection == 0) && Random.value < automaticChance)
		{
			pending = Mathf.Max(0.05f, (flow.PitchOrigin.z - hinge.position.z) / speed * Random.Range(0.3f, 0.6f));
		}
	}

	public void ToggleManual()
	{
		if (!NetworkGameSession.Route(GameNetworkAction.Fork) && CanOperate)
		{
			opened = !opened;
			pending = -1f;
		}
	}

	public void Open()
	{
		if (!NetworkGameSession.IsRemote && CanOperate && flow.IsPitching)
		{
			opened = true;
			pending = -1f;
		}
	}

	public void ApplyNetwork(Quaternion rotation, bool locked = false)
	{
		mistakeLocked = locked;
		hinge.rotation = (locked ? Quaternion.identity : rotation);
		angle = (locked ? 0f : Mathf.DeltaAngle(0f, rotation.eulerAngles.x));
		opened = !locked && angle < -0.1f;
	}

	public void LockForMistake()
	{
		ResetDoor();
		mistakeLocked = true;
	}

	private void Update()
	{
		if (!flow.WasTimeoutPitch)
		{
			GameController component = flow.GetComponent<GameController>();
			if ((object)component == null || !component.IsTimeoutPending)
			{
				goto IL_0038;
			}
		}
		opened = false;
		pending = -1f;
		goto IL_0038;
		IL_0038:
		if (flow.UsesPitchAim && !flow.Aim.IsCentralStraight)
		{
			opened = false;
			pending = -1f;
		}
		if (!flow.IsPitching)
		{
			pending = -1f;
		}
		if (pending >= 0f)
		{
			pending -= Time.deltaTime;
			if (pending <= 0f)
			{
				Open();
			}
		}
		if (flow.HasBatContact)
		{
			opened = false;
		}
	}

	private void FixedUpdate()
	{
		angle = Mathf.MoveTowards(angle, opened ? openingAngle : 0f, 400f * Time.fixedDeltaTime);
		if (panelCollider == null)
		{
			panelCollider = hinge.GetComponent<BoxCollider>();
		}
		bool flag = Mathf.Abs(angle) > 0.1f;
		closedBoard.enabled = !flag;
		openBoard.enabled = flag;
		apertureWalls.enabled = flag;
		panelCollider.enabled = false;
		hinge.MoveRotation(Quaternion.Euler(angle, 0f, 0f));
	}

	private void ResetDoor()
	{
		mistakeLocked = false;
		RestoreBoardCollisions();
		pending = -1f;
		opened = false;
		angle = 0f;
		if (panelCollider != null)
		{
			panelCollider.center = new Vector3(0f, -0.05f, -1f);
		}
		if (panelCollider != null)
		{
			panelCollider.enabled = false;
		}
		if (closedBoard != null)
		{
			closedBoard.enabled = true;
		}
		if (openBoard != null)
		{
			openBoard.enabled = false;
		}
		if (apertureWalls != null)
		{
			apertureWalls.enabled = false;
		}
		hinge.rotation = Quaternion.identity;
	}
}

}
