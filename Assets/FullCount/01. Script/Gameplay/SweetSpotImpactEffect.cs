using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace FullCount {

[RequireComponent(typeof(PlayerController))]
public sealed class SweetSpotImpactEffect : MonoBehaviour
{
	private enum ImpactGrade
	{
		Normal,
		SweetSpot,
		Strong
	}

	private sealed class ImpactVisual
	{
		public GameObject root;

		public Mesh mesh;

		public Material material;
	}

	[SerializeField]
	private Material effectMaterial;

	[SerializeField]
	private CinemachineImpulseSource impactImpulse;

	[SerializeField, Range(0f, 6f)]
	private float sweetSpotShake = 3.2f;
	private float reboundAt;

	[SerializeField]
	[Range(0.1f, 1f)]
	private float slowScale = 0.2f;

	[SerializeField]
	[Min(0.1f)]
	private float duration = 0.85f;

	[SerializeField]
	[Min(0.1f)]
	private float sweetSpotDuration = 2.5f;

	[SerializeField]
	[Min(0.1f)]
	private float strongHitDuration = 3.5f;

	[SerializeField]
	[Range(0.01f, 1f)]
	private float sweetSpotSlowScale = .25f;

	[SerializeField, Range(0,.12f)] private float hitStopSeconds = .05f;
	[SerializeField] private UnityEngine.UI.Text perfectTitle;
	private bool frozen;
	internal bool TrainingFrozen => frozen;

	[SerializeField]
	[Range(0.01f, 1f)]
	private float strongHitSlowScale = 0.05f;

	private static readonly Color32[] Palette = new Color32[3]
	{
		new Color32(byte.MaxValue, 117, 182, byte.MaxValue),
		new Color32(byte.MaxValue, 212, 74, byte.MaxValue),
		new Color32(byte.MaxValue, 252, 242, byte.MaxValue)
	};

	private static readonly Color32[] NormalPalette = new Color32[3]
	{
		new Color32(114, 220, 242, byte.MaxValue),
		new Color32(63, 169, 200, byte.MaxValue),
		new Color32(205, 246, 250, byte.MaxValue)
	};

	private static readonly Color32[] StrongPalette = new Color32[3]
	{
		new Color32(byte.MaxValue, 228, 74, byte.MaxValue),
		new Color32(byte.MaxValue, 175, 31, byte.MaxValue),
		new Color32(byte.MaxValue, 251, 222, byte.MaxValue)
	};

	private readonly List<Vector3> vertices = new List<Vector3>(216);

	private readonly List<Color32> colors = new List<Color32>(216);

	private readonly List<int> triangles = new List<int>(324);

	private PlayerController flow;

	private FieldCameraDirector director;

	private VfxPool<ImpactVisual> impactPool;

	private ImpactVisual burst;

	private Vector3 center;

	private float elapsed;

	private float activeDuration;

	private float priorScale;

	private float priorFixedStep;

	private float appliedScale;

	private ImpactGrade grade;

	private bool playing;

	private bool ownsTime;

	private bool previewing;

	private void OnEnable()
	{
		flow = GetComponent<PlayerController>();
		flow.BatContact += OnContact;
		flow.PlayReset += Stop;
	}

	private void Start()
	{
		if (!(effectMaterial == null))
		{
			EnsurePool();
			ImpactVisual item = impactPool.Rent();
			impactPool.Return(item);
		}
	}

	private void OnDisable()
	{
		if (flow != null)
		{
			flow.BatContact -= OnContact;
			flow.PlayReset -= Stop;
		}
		Stop();
	}

	private void OnContact(bool sweetSpot)
	{
		if (!playing)
		{
			Begin(flow.StrongBatContact ? ImpactGrade.Strong : (sweetSpot ? ImpactGrade.SweetSpot : ImpactGrade.Normal), flow.BatContactPoint);
		}
	}

	internal bool IsPreviewing => previewing;
	internal void PreviewPerfect() => Preview((int)ImpactGrade.SweetSpot);

	internal void Preview(int value)
	{
		if (value >= 0 && value <= 2)
		{
			Stop();
			Begin((ImpactGrade)value, flow.PreviewBatSwing());
			previewing = playing;
		}
	}

	internal void StopPreview()
	{
		if (previewing)
		{
			Stop();
		}
	}

	private void Begin(ImpactGrade kind, Vector3 point)
	{
		director = UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>();
		if (director == null || director.Output == null)
		{
			return;
		}
		grade = kind;
		if (perfectTitle) perfectTitle.gameObject.SetActive(kind == ImpactGrade.SweetSpot);
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
		if (kind == ImpactGrade.SweetSpot && GameSettingsPanel.VibrationEnabled) Handheld.Vibrate();
#endif
		activeDuration = kind switch
		{
			ImpactGrade.SweetSpot => sweetSpotDuration, 
			ImpactGrade.Strong => strongHitDuration, 
			_ => duration, 
		};
		center = point;
		elapsed = 0f;
		playing = true;
		director.BeginSweetSpotShot();
		reboundAt = kind == ImpactGrade.SweetSpot ? Time.unscaledTime + .085f : 0f;
		if (impactImpulse != null)
		{
			CinemachineImpulseManager.Instance.IgnoreTimeScale = true;
			impactImpulse.GenerateImpulseAtPositionWithVelocity(center, impactImpulse.DefaultVelocity * kind switch
			{
				ImpactGrade.SweetSpot => sweetSpotShake, 
				ImpactGrade.Strong => 1.4f, 
				_ => 0.35f, 
			});
		}
		if (!NetworkGameSession.IsRemote && Time.timeScale > 0f)
		{
			ownsTime = true;
			priorScale = Time.timeScale;
			priorFixedStep = Time.fixedDeltaTime;
			float num = kind switch
			{
				ImpactGrade.SweetSpot => sweetSpotSlowScale, 
				ImpactGrade.Strong => strongHitSlowScale, 
				_ => slowScale, 
			};
			appliedScale = priorScale * num;
			frozen = kind == ImpactGrade.SweetSpot && hitStopSeconds > 0;
			Time.timeScale = frozen ? 0f : appliedScale;
			Time.fixedDeltaTime = priorFixedStep * num;
		}
		if (!(effectMaterial == null))
		{
			EnsurePool();
			burst = impactPool.Rent();
			if (burst != null)
			{
				burst.root.SetActive(value: true);
				Draw(0f);
			}
		}
	}

	private void Update()
	{
		if (PauseMenuUI.IsPaused) return;
		if (playing && reboundAt > 0f && Time.unscaledTime >= reboundAt)
		{
			// Keep the rebound short even during slow motion. Skip it after a pause.
			if (impactImpulse && Time.unscaledTime - reboundAt < .08f)
				impactImpulse.GenerateImpulseAtPositionWithVelocity(center,
					impactImpulse.DefaultVelocity * (-.42f * sweetSpotShake));
			reboundAt = 0f;
		}
		if (playing && frozen)
		{
			elapsed += Time.unscaledDeltaTime;
			if (elapsed < hitStopSeconds) return;
			frozen = false;
			Time.timeScale = appliedScale;
			elapsed = 0f;
			return;
		}
		if (playing && !(Time.timeScale <= 0f))
		{
			elapsed += Time.unscaledDeltaTime;
			if (grade == ImpactGrade.SweetSpot && perfectTitle)
			{
				perfectTitle.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.22f, 1f, elapsed / .22f);
				if (elapsed >= .75f) perfectTitle.gameObject.SetActive(false);
			}
			if (elapsed >= activeDuration)
			{
				Stop();
			}
			else if (burst != null)
			{
				Draw(elapsed / activeDuration);
			}
		}
	}

	private void EnsurePool()
	{
		if (impactPool != null)
		{
			return;
		}
		impactPool = VfxManager.For(base.gameObject).OwnPool(CreateBurst, delegate(ImpactVisual visual)
		{
			if (visual.root != null)
			{
				visual.root.SetActive(value: false);
			}
		}, delegate(ImpactVisual visual)
		{
			if (visual.root != null)
			{
				UnityEngine.Object.Destroy(visual.root);
			}
			if (visual.mesh != null)
			{
				UnityEngine.Object.Destroy(visual.mesh);
			}
			if (visual.material != null)
			{
				UnityEngine.Object.Destroy(visual.material);
			}
		}, 1);
	}

	private ImpactVisual CreateBurst()
	{
		GameObject gameObject = new GameObject("Sweet_Spot_Burst", typeof(MeshFilter), typeof(MeshRenderer));
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		Mesh mesh = new Mesh
		{
			name = "Sweet spot radial burst"
		};
		mesh.MarkDynamic();
		gameObject.GetComponent<MeshFilter>().sharedMesh = mesh;
		Material material = new Material(effectMaterial)
		{
			mainTexture = Texture2D.whiteTexture
		};
		material.SetColor("_Color", Color.white);
		gameObject.GetComponent<MeshRenderer>().sharedMaterial = material;
		return new ImpactVisual
		{
			root = gameObject,
			mesh = mesh,
			material = material
		};
	}

	private void Draw(float t)
	{
		Camera output = director.Output;
		Vector3 normalized = (output.transform.position - center).normalized;
		burst.root.transform.SetPositionAndRotation(center + normalized * 0.3f, Quaternion.LookRotation(-normalized, output.transform.up));
		burst.root.transform.localScale = Vector3.one * ((grade == ImpactGrade.Strong) ? 1.45f : ((grade == ImpactGrade.Normal) ? 0.82f : 1f));
		Color32[] array = ((grade == ImpactGrade.Strong) ? StrongPalette : ((grade == ImpactGrade.Normal) ? NormalPalette : Palette));
		int num = ((grade == ImpactGrade.Strong) ? 30 : ((grade == ImpactGrade.Normal) ? 14 : 22));
		float num2 = 1f - Mathf.Pow(1f - t, 3f);
		float num3 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 1f, t));
		vertices.Clear();
		colors.Clear();
		triangles.Clear();
		for (int i = 0; i < num; i++)
		{
			float f = ((float)i * 360f / (float)num + (float)(i % 3 - 1) * 5f) * (MathF.PI / 180f);
			Vector2 vector = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
			Vector2 vector2 = new Vector2(0f - vector.y, vector.x);
			float num4 = 0.28f + ((i % 4 == 0) ? 0.78f : 1.32f) * num2;
			float num5 = ((i % 4 == 0) ? 0.86f : 0.46f) * Mathf.Lerp(0.7f, 1.15f, num2);
			float num6 = Mathf.Lerp(0.065f, 0.024f, t);
			Color32 color = array[i % array.Length];
			color.a = (byte)(245f * num3);
			AddQuad(vector * num4, vector * (num4 + num5 * 0.27f) + vector2 * num6, vector * (num4 + num5), vector * (num4 + num5 * 0.27f) - vector2 * num6, color);
		}
		for (int j = 0; j < 26; j++)
		{
			if (j % 4 != 0)
			{
				float f2 = (float)j * MathF.PI * 2f / 26f;
				float f3 = (float)(j + 1) * MathF.PI * 2f / 26f;
				Vector2 vector3 = new Vector2(Mathf.Cos(f2), Mathf.Sin(f2));
				Vector2 vector4 = new Vector2(Mathf.Cos(f3), Mathf.Sin(f3));
				float num7 = 0.31f + num2 * 1.19f;
				Color32 color2 = array[j / 4 % array.Length];
				color2.a = (byte)(145f * num3);
				AddQuad(vector3 * num7, vector3 * (num7 + 0.055f), vector4 * (num7 + 0.055f), vector4 * num7, color2);
			}
		}
		Mesh mesh = burst.mesh;
		mesh.Clear();
		mesh.SetVertices(vertices);
		mesh.SetColors(colors);
		mesh.SetTriangles(triangles, 0);
	}

	private void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
	{
		int count = vertices.Count;
		vertices.Add(a);
		vertices.Add(b);
		vertices.Add(c);
		vertices.Add(d);
		for (int i = 0; i < 4; i++)
		{
			colors.Add(color);
		}
		triangles.Add(count);
		triangles.Add(count + 1);
		triangles.Add(count + 2);
		triangles.Add(count);
		triangles.Add(count + 2);
		triangles.Add(count + 3);
	}

	private void Stop()
	{
		if (!playing)
		{
			return;
		}
		if (perfectTitle) perfectTitle.gameObject.SetActive(false);
		if (frozen) { Time.timeScale = appliedScale; frozen = false; }
		playing = false;
		previewing = false;
		if (ownsTime)
		{
			ownsTime = false;
			Time.fixedDeltaTime = priorFixedStep;
			if (Mathf.Approximately(Time.timeScale, appliedScale))
			{
				Time.timeScale = priorScale;
			}
			else if (Time.timeScale == 0f)
			{
				UnityEngine.Object.FindFirstObjectByType<PauseMenuUI>()?.RestoreDeferredTimeScale(appliedScale, priorScale);
			}
		}
		impactPool?.Return(burst);
		burst = null;
		if (director) director.EndSweetSpotShot();
	}
}

}
