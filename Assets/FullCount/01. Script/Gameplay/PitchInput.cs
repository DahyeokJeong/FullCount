using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FullCount {

public sealed class PitchInput : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler
{
	[SerializeField]
	[Min(0.1f)]
	private float chargeSeconds = 1.5f;

	private const float ReleaseGraceSeconds = 0.045f;

	private int pointerId;

	private double chargeStartedAt;

	public bool Available { get; set; }

	public bool IsCharging { get; private set; }

	internal float PreviewCharge(float elapsed) => Mathf.Clamp01(elapsed / chargeSeconds);

    public float Charge { get; private set; }

	private float RawCharge => Mathf.Max(0f, (float)((Time.timeAsDouble - chargeStartedAt) / (double)chargeSeconds));

	internal float ReleaseGraceCharge => 0.045f / chargeSeconds;

	public event Action<float> Released;

	private void Update()
	{
		if (IsCharging)
		{
			Charge = Mathf.Clamp01(RawCharge);
		}
	}

	public void OnPointerDown(PointerEventData data)
	{
		if (data.button == PointerEventData.InputButton.Left)
		{
			BeginCharge(data.pointerId);
		}
	}

	public void BeginCharge(int sourceId)
	{
		if (!PauseMenuUI.IsPaused && (!TutorialSession.View || TutorialSession.View.CanCharge) && !NetworkGameSession.Route(GameNetworkAction.ChargeBegin) && Available && !IsCharging)
		{
			pointerId = sourceId;
			chargeStartedAt = Time.timeAsDouble;
			Charge = 0f;
			IsCharging = true;
		}
	}

	public void OnPointerUp(PointerEventData data)
	{
		EndCharge(data.pointerId);
	}

	public void EndCharge(int sourceId)
	{
		if (!NetworkGameSession.Route(GameNetworkAction.ChargeEnd) && IsCharging && pointerId == sourceId)
		{
			IsCharging = false;
			if (Available)
			{
				float rawCharge = RawCharge;
				Charge = Mathf.Clamp01(rawCharge);
				this.Released?.Invoke(rawCharge);
			}
		}
	}

	public void Cancel()
	{
		IsCharging = false;
		Charge = 0f;
	}

	public void CancelCharge()
	{
		if (!NetworkGameSession.Route(GameNetworkAction.ChargeCancel))
		{
			Cancel();
		}
	}

	public void ApplyNetwork(bool charging, float charge)
	{
		IsCharging = charging;
		Charge = charge;
		if (charging)
		{
			chargeStartedAt = Time.timeAsDouble - (double)(charge * chargeSeconds);
		}
	}

	private void OnDisable()
	{
		Cancel();
	}

	private void OnApplicationFocus(bool focused)
	{
		if (!focused)
		{
			Cancel();
		}
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused)
		{
			Cancel();
		}
	}
}

}
