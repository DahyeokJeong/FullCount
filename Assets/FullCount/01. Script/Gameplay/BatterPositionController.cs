using System;
using UnityEngine;

namespace FullCount {

[DefaultExecutionOrder(-90)]
public sealed class BatterPositionController : MonoBehaviour
{
	[Header("Component")]
	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private Rigidbody bat;

	[SerializeField]
	private Transform[] positions;

	[SerializeField]
	private FieldCameraPoint batterCamera;

	[SerializeField]
	private bool automaticPitchWindow;

	private Vector3 cameraCenter;

	public int SelectedIndex { get; private set; } = 1;

	public int PredictionIndex => SelectedIndex;

	public bool IsPrepared { get; private set; }

	public bool IsPositionRevealed { get; private set; }

	public float PreparedAt { get; private set; }

	public bool RequiresReadyInput => !automaticPitchWindow;

	public bool CanSelect
	{
		get
		{
			if (flow != null && !flow.RollingSlots)
			{
				if (!automaticPitchWindow)
				{
					if (flow.IsReady)
					{
						return !IsPrepared;
					}
					return false;
				}
				if (!flow.IsReady)
				{
					return flow.IsPitchCommitted;
				}
				return true;
			}
			return false;
		}
	}

	public event Action ReadyConfirmed;

	internal void DelayPitchClock(float elapsed)
	{
		if (IsPrepared)
		{
			PreparedAt += Mathf.Max(0f, elapsed);
		}
	}

	public void Configure(PlayerController controller, Rigidbody batBody, Transform[] points, FieldCameraPoint camera)
	{
		flow = controller;
		bat = batBody;
		positions = points;
		batterCamera = camera;
	}

	private void Awake()
	{
		cameraCenter = batterCamera.transform.position;
	}

	private void OnEnable()
	{
		if (flow != null)
		{
			flow.PlayReset += ResetPreparation;
			flow.Pitched += Reveal;
		}
	}

	private void OnDisable()
	{
		if (flow != null)
		{
			flow.PlayReset -= ResetPreparation;
			flow.Pitched -= Reveal;
		}
	}

	public bool Select(int index)
	{
		if (NetworkGameSession.Route(GameNetworkAction.Predict, index))
		{
			return false;
		}
		if (!CanSelect || index < 0 || index > 2)
		{
			return false;
		}
		SelectedIndex = index;
		ApplyPosition();
		return true;
	}

	public void MoveLeft()
	{
		Select(Mathf.Max(0, SelectedIndex - 1));
	}

	public void MoveRight()
	{
		Select(Mathf.Min(2, SelectedIndex + 1));
	}

	public void ConfirmReady()
	{
		if (!NetworkGameSession.Route(GameNetworkAction.Ready) && RequiresReadyInput && CanSelect)
		{
			OpenPitchWindow();
		}
	}

	internal void StartAutomaticPitchWindow()
	{
		if (automaticPitchWindow && flow.IsReady && !IsPrepared)
		{
			OpenPitchWindow();
		}
	}

	private void OpenPitchWindow()
	{
		IsPrepared = true;
		IsPositionRevealed = false;
		PreparedAt = Time.time;
		this.ReadyConfirmed?.Invoke();
		if (GameModeSelection.Current == GameMode.Single)
		{
			DemoAutoPitcher component = flow.GetComponent<DemoAutoPitcher>();
			if (GameModeSelection.ComputerIsBatting)
			{
				component.StopPractice();
                if (SoloOpponent.Active) SelectedIndex = flow.GuessComputerLane();
                else ResetSelection();
			}
			else
			{
				component.StartPractice();
			}
		}
		flow.RefreshPreparation();
	}

	public bool TryGetRevealedPosition(out int index)
	{
		index = (IsPositionRevealed ? SelectedIndex : (-1));
		return IsPositionRevealed;
	}

	private void Reveal(float speed)
	{
		IsPositionRevealed = true;
		ApplyPosition();
	}

	private void ResetPreparation()
	{
		IsPrepared = false;
		IsPositionRevealed = false;
		PreparedAt = 0f;
		ApplyPosition();
	}

	public void ResetSelection()
	{
		SelectedIndex = 1;
		ApplyPosition();
	}

	public void ApplyNetwork(int index, bool prepared, bool revealed)
	{
		if (index >= 0)
		{
			SelectedIndex = index;
		}
		IsPrepared = prepared;
		IsPositionRevealed = revealed;
	}

	internal Vector3 BatPositionFor(int index)
	{
		if (positions == null || positions.Length != 3)
		{
			return bat.position;
		}
		return positions[(index < 0 || index >= 3) ? 1 : index].position;
	}

	private void ApplyPosition()
	{
		if (!NetworkGameSession.IsRemote)
		{
			bool flag = NetworkGameSession.IsActive && !NetworkGameSession.LocalIsBatter && !IsPositionRevealed;
			bat.position = BatPositionFor(flag ? 1 : SelectedIndex);
			batterCamera.transform.position = cameraCenter;
		}
	}
}

}

