using System;
using UnityEngine;

namespace FullCount {

[Serializable]
public sealed class BatTimingAssist
{
	[SerializeField]
	private bool enabled = true;

	[SerializeField]
	[Range(0f, 0.08f)]
	private float earlyGraceSeconds = 0.04f;

	[SerializeField]
	[Range(0f, 0.08f)]
	private float lateGraceSeconds = 0.035f;

	private BatSwing swing;

	private BatImpactProfile profile;

	private Rigidbody ball;

	private float radius;

	private float age;

	private float inputLead;

	private bool armed;

	public bool Enabled
	{
		get
		{
			return enabled;
		}
		set
		{
			enabled = value;
			if (!value)
			{
				Cancel();
			}
		}
	}

	public int AssistedHitCount { get; private set; }

	public void Configure(BatSwing bat, BatImpactProfile impact, Rigidbody marble)
	{
		swing = bat;
		profile = impact;
		ball = marble;
		SphereCollider component = marble.GetComponent<SphereCollider>();
		radius = component.radius * Mathf.Abs(component.transform.lossyScale.y);
	}

	public void BeginSwing()
	{
		age = 0f;
		armed = false;
		if (enabled && !(profile == null) && !(ball.linearVelocity.z >= -0.5f))
		{
			inputLead = (ball.position.z - swing.transform.position.z) / (0f - ball.linearVelocity.z);
			armed = inputLead >= 0f - lateGraceSeconds && inputLead <= swing.Duration + earlyGraceSeconds;
		}
	}

	public void Cancel()
	{
		armed = false;
	}

	public bool TryApply()
	{
		if (!enabled || !armed)
		{
			return false;
		}
		age += Time.fixedDeltaTime;
		if (!swing.IsSwinging || age > swing.Duration + earlyGraceSeconds)
		{
			Cancel();
			return false;
		}
		Vector3 linearVelocity = ball.linearVelocity;
		if (ball.isKinematic || linearVelocity.z >= -0.5f)
		{
			return false;
		}
		Vector3 position = swing.transform.position;
		float num = (ball.position.z - position.z) / (0f - linearVelocity.z);
		if (num < 0f - lateGraceSeconds || num > earlyGraceSeconds)
		{
			return false;
		}
		if (num >= 0f - Time.fixedDeltaTime && swing.IsStriking)
		{
			return false;
		}
		return ApplyContact(ball.position,linearVelocity,inputLead);
    }

    internal bool TryHistorical(Vector3 crossing, Vector3 velocity,float lead)
    {
        if (!enabled || !profile || ball.isKinematic || velocity.z >= -.5f ||
            lead < -lateGraceSeconds || lead > swing.Duration + .1f) return false;
        return ApplyContact(crossing,velocity,Mathf.Min(lead,swing.Duration));
    }

    private bool ApplyContact(Vector3 contact,Vector3 linearVelocity,float lead)
    {
        Vector3 position = swing.transform.position;
        float num2 = profile.Length * Mathf.Abs(swing.transform.lossyScale.x);
		if (contact.x < position.x || contact.x > position.x + num2 + radius * 0.5f)
		{
			return false;
		}
		if (Mathf.Abs(contact.y - position.y) > radius + 0.1f)
		{
			return false;
		}
		ball.position = contact;
        float num3 = Mathf.Clamp((lead - 0.04f) / 0.1f, -1f, 1f);
		Vector3 solved = new Vector3(Mathf.Clamp(linearVelocity.x / Mathf.Abs(linearVelocity.z) * 0.3f + num3 * 0.25f, -0.4f, 0.4f), 0f, 1f).normalized * linearVelocity.magnitude + Vector3.up * Mathf.Max(0f, linearVelocity.y) * 0.25f;
		profile.ApplyAssisted(ball, linearVelocity, solved, radius);
		AssistedHitCount++;
		Cancel();
		return true;
	}
}

}
