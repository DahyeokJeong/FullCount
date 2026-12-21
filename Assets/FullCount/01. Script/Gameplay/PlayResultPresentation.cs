using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

internal sealed class PlayResultPresentation
{
	private sealed class FireworkBurst
	{
		public RectTransform origin;

		public Image[] sparks;

		public Vector2[] vectors;

		public Color32[] colors;

		public Image center;

		public ParticleSystem system;

		public ParticleSystem.Particle[] particles;
	}

	private sealed class ScoreVisual
	{
		public GameObject root;

		public (Text current, Text next) away;

		public (Text current, Text next) home;
	}

	private sealed class RunnerVisual
	{
		public GameObject root;
	}

	private const float ResultPlaybackSpeed = 0.5f;

	private const float LegSeconds = 0.85f;

	private const float HomeStretchSeconds = 1.65f;

	private const float ThirdBaseAt = 2.5500002f;

	private const float HomeInAt = 4.2000003f;

	private const float HomeRunSeconds = 5.75f;

	private const float StrikeoutOutDelay = 0.42f;

	private readonly Text caption;

	private readonly Dictionary<PlayResult, Sprite> artwork = new Dictionary<PlayResult, Sprite>();

	private readonly List<Image> activeStamps = new List<Image>(2);

	private readonly List<FireworkBurst> activeFireworks = new List<FireworkBurst>(11);

	private readonly VfxPool<Image> stampPool;

	private readonly VfxPool<FireworkBurst> fireworkPool;

	private readonly VfxPool<ScoreVisual> scorePool;

	private readonly VfxPool<RunnerVisual> runnerPool;

	private readonly GameObject runnerModel;

	private readonly Transform pitcherModel;

	private readonly OccupiedBaseModels occupiedBases;

	private readonly TeamUniforms uniforms;

	private readonly Image wordmark;

	private readonly Vector3 wordmarkScale;

	private readonly Vector2 wordmarkPosition;

	private readonly Vector2 wordmarkSize;

	private readonly Sprite strikeoutStrike;

	private readonly Sprite strikeoutOut;

	private Sequence sequence;

	private Tween pulse;

	private RunnerVisual runner;

	private readonly List<RunnerVisual> advancingRunners = new List<RunnerVisual>(3);

	private readonly Dictionary<Transform,Transform> incoming=new Dictionary<Transform,Transform>();
	private readonly Dictionary<Transform,Transform> outgoing=new Dictionary<Transform,Transform>();
	private readonly List<MeshRenderer> hiddenFielders=new List<MeshRenderer>();

	private readonly Sprite halfInningArtwork;

	private bool advanceOverview;

	private ScoreVisual score;

	private FieldCameraDirector fieldCamera;

	private bool homeRun;

	private bool scoringCloseUp;

	public float MinimumDuration { get; private set; }

	public bool IsShowingScore
	{
		get
		{
			if (score != null)
			{
				return score.root.activeSelf;
			}
			return false;
		}
	}

	public PlayResultPresentation(Text label, VfxManager manager, GameObject runnerModel, Transform pitcherModel, OccupiedBaseModels occupiedBases, TeamUniforms uniforms)
	{
		this.runnerModel = runnerModel;
		this.pitcherModel = pitcherModel;
		this.occupiedBases = occupiedBases;
		this.uniforms = uniforms;
		caption = label;
		wordmark = label.transform.Find("Result_Wordmark")?.GetComponent<Image>();
		if (wordmark == null)
		{
			wordmark = CreateImage(label.transform, "Result_Wordmark");
			wordmark.rectTransform.sizeDelta = new Vector2(500f, 200f);
			wordmark.rectTransform.localScale = Vector3.one * 2f;
		}
		wordmarkScale = wordmark.rectTransform.localScale;
		wordmarkPosition = wordmark.rectTransform.anchoredPosition;
		wordmarkSize = wordmark.rectTransform.sizeDelta;
		stampPool = manager.OwnPool(() => CreateImage(wordmark.transform, "Result_Stamp"), delegate(Image image)
		{
			Hide(image);
		}, delegate(Image image)
		{
			DestroyRoot(image);
		}, 2);
		fireworkPool = manager.OwnPool(CreateFirework, delegate(FireworkBurst burst)
		{
			Hide(burst.origin);
		}, delegate(FireworkBurst burst)
		{
			DestroyRoot(burst.origin);
		}, 11);
		scorePool = manager.OwnPool(CreateScoreVisual, delegate(ScoreVisual visual)
		{
			if (visual.root != null)
			{
				visual.root.SetActive(value: false);
			}
		}, delegate(ScoreVisual visual)
		{
			if (visual.root != null)
			{
				UnityEngine.Object.Destroy(visual.root);
			}
		}, 1);
		runnerPool = manager.OwnPool(CreateRunner, delegate(RunnerVisual visual)
		{
			if (visual.root != null)
			{
				visual.root.SetActive(value: false);
			}
		}, delegate(RunnerVisual visual)
		{
			if (visual.root != null)
			{
				UnityEngine.Object.Destroy(visual.root);
			}
		}, 3);
		wordmark.preserveAspect = true;
		wordmark.raycastTarget = false;
		wordmark.enabled = false;
		PlayResult[] array = new PlayResult[13]
		{
			PlayResult.Single,
			PlayResult.Double,
			PlayResult.Triple,
			PlayResult.Out,
			PlayResult.DoublePlay,
			PlayResult.HomeRun,
			PlayResult.Foul,
			PlayResult.Strike,
			PlayResult.Ball,
			PlayResult.Walk,
			PlayResult.RunnerAdvance,
			PlayResult.SacrificeFly,
			PlayResult.RunnersHold
		};
		for (int num = 0; num < array.Length; num++)
		{
			PlayResult playResult = array[num];
			Sprite sprite = LoadArtwork("Ko_" + playResult) ?? LoadArtwork(playResult.ToString(), (playResult == PlayResult.DoublePlay) ? 0.175f : 0f);
			if (sprite != null)
			{
				artwork[playResult] = sprite;
			}
		}
		strikeoutStrike = LoadArtwork("Ko_StrikeoutStrike");
		artwork.TryGetValue(PlayResult.Out, out strikeoutOut);
		halfInningArtwork = LoadArtwork("HalfInningChange");
	}

	private static Sprite LoadArtwork(string name, float cropBottom = 0f)
	{
		Texture2D texture2D = Resources.Load<Texture2D>("FullCount/PlayResults/" + name);
		if (texture2D == null)
		{
			return null;
		}
		float num = Mathf.Round((float)texture2D.height * cropBottom);
		return Sprite.Create(texture2D, new Rect(0f, num, texture2D.width, (float)texture2D.height - num), new Vector2(0.5f, 0.5f));
	}

	public void Show(PlayResult? result, bool preview = false)
	{
		Clear();
		if (!result.HasValue)
		{
			return;
		}
		GameState state = Managers.GameState.State;
		int num = ((!preview) ? ((int)state.AwayRunsOnPlay) : ((result == PlayResult.HomeRun) ? 1 : 0));
		int num2 = ((!preview) ? state.HomeRunsOnPlay : 0);
		bool flag = num + num2 > 0;
		if (!preview) MatchAudio.Outcome(result.Value, flag);
		ShowOutcome(result.Value, preview, flag);
		if (!preview && state.ExtraBases != 0 && !state.IsWalkOffHit)
			ScheduleWalkOffHit(state, false, true);
		if (flag)
		{
			if (!preview && state.IsWalkOffHit && result != PlayResult.HomeRun)
			{
				ScheduleWalkOffHit(state, preview: false);
				return;
			}
			float start = (homeRun ? 2.5500002f : Mathf.Max(sequence?.Duration() ?? 0f, MinimumDuration * 0.5f));
			ScheduleScoring(start, (!preview) ? (state.AwayScore - num) : 0, (!preview) ? (state.HomeScore - num2) : 0, num, num2, preview);
		}
	}

	internal void ShowWalkOffPreview(GameState state)
	{
		Clear();
		ShowOutcome(PlayResult.Single, preview: true, scored: true);
		ScheduleWalkOffHit(state, preview: true);
	}

	private void ScheduleWalkOffHit(GameState state, bool preview, bool advanceOnly = false)
	{
		if (sequence == null)
		{
			sequence = DOTween.Sequence();
		}
		sequence.timeScale = advanceOnly ? 1f : 0.5f;
		float num = sequence.Duration();
		float num2 = num + 1.445f;
		fieldCamera = UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>();
		sequence.InsertCallback(num, delegate
		{
			occupiedBases?.SetPresentationActive(active: true);
			caption.enabled = false;
			wordmark.enabled = false;
			fieldCamera?.BeginHomeRunOverview();
			advanceOverview = true;
		});
		string[] array = new string[5] { "HomeAnchor", "FirstBaseAnchor", "SecondBaseAnchor", "ThirdBaseAnchor", "HomeAnchor" };
		Transform[] points = new Transform[array.Length];
		for (int num3 = 0; num3 < array.Length; num3++)
		{
			points[num3] = GameObject.Find(array[num3])?.transform;
		}
		int num4 = ((state.LastResult == PlayResult.Triple) ? 3 : ((state.LastResult != PlayResult.Double) ? 1 : 2));
		int num5 = 3;
		while (num5 > 0 && (state.AdvancedRunnerBases & (1 << num5 - 1)) == 0)
		{
			num5--;
		}
		for (int num6 = 0; num6 <= 3; num6++)
		{
			if (num6 > 0 && (state.AdvancedRunnerBases & (1 << num6 - 1)) == 0)
			{
				continue;
			}
			int num7 = Mathf.Min(4, num6 + num4 + ((state.ExtraBases >> num6) & 1));
			if (points[num6] == null || points[num7] == null)
			{
				continue;
			}
			int first = num6;
			bool flag = !advanceOnly && first == num5 && num7 == 4;
			RunnerVisual visual = RentRunner(true);
			if (visual == null)
			{
				continue;
			}
			advancingRunners.Add(visual);
			float legs = (float)(num7 - first) - (flag ? 0.68f : 0f);
			sequence.InsertCallback(num, delegate
			{
				visual.root.transform.position = points[first].position + Vector3.up * 0.04f;
				visual.root.SetActive(value: true);
			});
			sequence.Insert(num, DOTween.To(delegate(float progress)
			{
				float num10 = progress * legs;
				int num11 = Mathf.Min(3, first + Mathf.FloorToInt(num10));
				if (!(points[num11] == null) && !(points[num11 + 1] == null))
				{
					Vector3 position = points[num11].position;
					Vector3 position2 = points[num11 + 1].position;
					float t = (float)first + num10 - (float)num11;
					visual.root.transform.SetPositionAndRotation(Vector3.Lerp(position, position2, t) + Vector3.up * (0.04f + 0.12f * Mathf.Abs(Mathf.Sin(progress * 22f))), Quaternion.LookRotation(position2 - position));
				}
			}, 0f, 1f, num2 - num).SetEase(Ease.Linear));
			if (flag)
			{
				sequence.InsertCallback(num2, delegate
				{
					visual.root.SetActive(value: false);
				});
			}
		}
		if (state.ExtraBases != 0)
		{
			sequence.InsertCallback(num, () => UnityEngine.Object.FindFirstObjectByType<BonusDirector>()?.Play(2));
			sequence.InsertCallback(num2, () => { caption.text = "SAFE!"; caption.enabled = true; });
			sequence.InsertCallback(num2 + .55f, () => caption.enabled = false);
		}
		if (advanceOnly) return;
		ScheduleScoring(num2, state.AwayScore, state.HomeScore - state.HomeRunsOnPlay, 0, state.HomeRunsOnPlay, preview, 0.32f, true);
		float num8 = sequence.Duration();
		for (int num9 = 0; num + (float)num9 * 0.32f + 0.62f < num8 + 0.34f; num9++)
		{
			AddFirework(num9, Mathf.Min(num + (float)num9 * 0.32f, num8 - 0.62f), num9 % 3 == 0);
		}
	}

	internal void ShowHalfInningChange(bool homeDefending, byte bases)
	{
		Clear();
		occupiedBases?.SetPresentationActive(active: true);
		caption.text = "공수교대";
		if (halfInningArtwork != null)
		{
			caption.enabled = false;
			wordmark.sprite = halfInningArtwork;
			wordmark.color = Color.white;
			wordmark.enabled = true;
		}
		fieldCamera = UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>();
		if (fieldCamera != null)
		{
			fieldCamera.BeginChangeShot();
			advanceOverview = true;
		}
		GameObject gameObject = GameObject.Find("HomeAnchor");
		GameObject gameObject2 = GameObject.Find("FirstBaseAnchor");
		GameObject gameObject3 = GameObject.Find("SecondBaseAnchor");
		GameObject gameObject4 = GameObject.Find("ThirdBaseAnchor");
		if (gameObject == null || gameObject2 == null || gameObject3 == null || gameObject4 == null)
		{
			return;
		}
		Vector3 vector = DugoutExit("Home_Dugout_Exit", gameObject.transform.position, gameObject2.transform.position, gameObject4.transform.position);
		Vector3 vector2 = DugoutExit("Away_Dugout_Exit", gameObject.transform.position, gameObject4.transform.position, gameObject2.transform.position);
		Vector3 exit = (homeDefending ? vector : vector2);
		Vector3 exit2 = (homeDefending ? vector2 : vector);
		sequence = DOTween.Sequence();
		if (halfInningArtwork != null)
		{
			sequence.Insert(0f, wordmark.rectTransform.DOScale(wordmarkScale, 0.24f).From(wordmarkScale * 0.82f).SetEase(Ease.OutBack));
			sequence.Insert(1.15f, wordmark.DOFade(0f, 0.35f));
		}
		GameObject gameObject5 = GameObject.Find("Fielders");
		if (gameObject5 != null)
		{
			int num = 0;
			foreach (Transform item in gameObject5.transform)
			{
				if (item.gameObject.activeSelf)
				{
					ChangeFielder(item,exit,exit2,homeDefending,false,num++);
				}
			}
		}
		if (pitcherModel != null && pitcherModel.gameObject.activeSelf)
		{
			ChangeFielder(pitcherModel,exit,exit2,homeDefending,true,7);
		}
		Vector3[] array = new Vector3[3]
		{
			gameObject2.transform.position,
			gameObject3.transform.position,
			gameObject4.transform.position
		};
		for (int i = 0; i < array.Length; i++)
		{
			if ((bases & (1 << i)) != 0)
			{
				AddDugoutStandIn(array[i], exit2, 0.5f + (float)i * 0.15f);
			}
		}
		MinimumDuration = Mathf.Max(4f,sequence.Duration()+.1f);
	}

	// Copy only the visible meshes. The live fielders and their colliders stay at their positions.
	private Transform Visual(Dictionary<Transform,Transform> pool,Transform model,bool pitcher,bool home)
	{
		if(!pool.TryGetValue(model,out var root) || !root){
			root=new GameObject("Change_"+model.name).transform;
			root.gameObject.SetActive(false);
			pool[model]=root;
			foreach(var source in model.GetComponentsInChildren<MeshRenderer>()){
				var filter=source.GetComponent<MeshFilter>();
				if(!filter || !filter.sharedMesh || !source.enabled)continue;
				var mesh=new GameObject(source.name);
				mesh.layer=source.gameObject.layer;
				mesh.transform.SetParent(root,false);
				mesh.transform.localPosition=Quaternion.Inverse(model.rotation)*(source.transform.position-model.position);
				mesh.transform.localRotation=Quaternion.Inverse(model.rotation)*source.transform.rotation;
				mesh.transform.localScale=source.transform.lossyScale;
				mesh.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
				mesh.AddComponent<MeshRenderer>().sharedMaterials=source.sharedMaterials;
			}
		}
		uniforms?.DressDefense(root.GetComponentsInChildren<Renderer>(true),pitcher,home);
		return root;
	}

	private void ChangeFielder(Transform model,Vector3 exit,Vector3 entry,bool home,bool pitcher,int index)
	{
		var leaving=Visual(outgoing,model,pitcher,home);
		var entering=Visual(incoming,model,pitcher,!home);
		if(leaving.childCount==0)return;
		foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>()){
			if(renderer.forceRenderingOff)continue;
			hiddenFielders.Add(renderer);
			renderer.forceRenderingOff=true;
		}
		var target=model.position;
		var rotation=model.rotation;
		leaving.SetPositionAndRotation(target,rotation);
		leaving.gameObject.SetActive(true);
		ScheduleDugoutExit(leaving,exit,.15f+index*.08f);
		var forward=Vector3.ProjectOnPlane(target-entry,Vector3.up);
		var facing=forward.sqrMagnitude>.001f?Quaternion.LookRotation(forward):rotation;
		float delay=.52f+index*.12f;
		float duration=Mathf.Clamp(forward.magnitude/11f,1.4f,2.4f);
		sequence.InsertCallback(delay,()=>entering.gameObject.SetActive(true));
		sequence.Insert(delay,DOTween.To(t=>{
			float bob=Mathf.Abs(Mathf.Sin(t*Mathf.PI*11f))*.085f;
			entering.SetPositionAndRotation(Vector3.Lerp(entry,target,t)+Vector3.up*bob,
				Quaternion.Slerp(facing,rotation,Mathf.InverseLerp(.86f,1,t)));
		},0f,1f,duration).SetEase(Ease.OutQuad));
	}

	private static Vector3 DugoutExit(string anchorName, Vector3 home, Vector3 nearBase, Vector3 farBase)
	{
		GameObject gameObject = GameObject.Find(anchorName);
		if (gameObject != null)
		{
			return gameObject.transform.position;
		}
		Vector3 normalized = Vector3.ProjectOnPlane(nearBase - farBase, Vector3.up).normalized;
		return Vector3.Lerp(home, nearBase, 0.72f) + normalized * 4f;
	}

	private void AddDugoutStandIn(Vector3 start, Vector3 exit, float delay)
	{
		RunnerVisual runnerVisual = RentRunner();
		if (runnerVisual != null)
		{
			advancingRunners.Add(runnerVisual);
			runnerVisual.root.transform.position = start;
			runnerVisual.root.SetActive(value: true);
			ScheduleDugoutExit(runnerVisual.root.transform, exit, delay);
		}
	}

	private void ScheduleDugoutExit(Transform model, Vector3 exit, float delay)
	{
		Vector3 start = model.position;
		Vector3 forward = Vector3.ProjectOnPlane(exit - start, Vector3.up);
		if (!(forward.sqrMagnitude < 0.001f))
		{
			float num = Mathf.Clamp(forward.magnitude / 10f, 1.15f, 2.85f);
			Quaternion facing = Quaternion.LookRotation(forward);
			sequence.Insert(delay, DOTween.To(delegate(float progress)
			{
				float num2 = Mathf.Abs(Mathf.Sin(progress * MathF.PI * 9f)) * 0.085f;
				model.SetPositionAndRotation(Vector3.Lerp(start, exit, progress) + Vector3.up * num2, facing);
			}, 0f, 1f, num).SetEase(Ease.InQuad));
			sequence.InsertCallback(delay + num, delegate
			{
				model.gameObject.SetActive(value: false);
			});
		}
	}

	internal void ShowScorePreview()
	{
		Clear();
		caption.enabled = false;
		ScheduleScoring(0f, 0, 0, 3, 0, preview: true);
	}

	private void ShowOutcome(PlayResult result, bool preview, bool scored)
	{
		if (result == PlayResult.Strikeout)
		{
			if (!(strikeoutStrike == null) && !(strikeoutOut == null))
			{
				caption.enabled = false;
				sequence = DOTween.Sequence();
				sequence.timeScale = 0.5f;
				AddStrikeoutLine("스트라이크", strikeoutStrike, 43f, 0f);
				AddStrikeoutLine("아웃", strikeoutOut, -43f, 0.42f);
			}
		}
		else
		{
			if (!artwork.TryGetValue(result, out var value))
			{
				return;
			}
			wordmark.enabled = true;
			wordmark.sprite = value;
			caption.enabled = false;
			wordmark.color = Color.white;
			sequence = DOTween.Sequence();
			sequence.timeScale = 0.5f;
			int num;
			switch (result)
			{
			case PlayResult.HomeRun:
				StartHomeRun();
				return;
			case PlayResult.RunnerAdvance:
			case PlayResult.SacrificeFly:
			case PlayResult.RunnersHold:
			{
				byte b = (byte)(preview ? 7 : Managers.GameState.State.AdvancedRunnerBases);
				if (scored)
				{
					b &= 3;
				}
				StartRunnerAdvance(b, result == PlayResult.RunnersHold);
				return;
			}
			default:
				num = ((result == PlayResult.DoublePlay) ? 1 : 0);
				break;
			case PlayResult.Out:
				num = 1;
				break;
			}
			bool flag = (byte)num != 0;
			RectTransform rect = wordmark.rectTransform;
			if (result == PlayResult.Foul || result == PlayResult.Strike || result == PlayResult.Ball || result == PlayResult.Walk)
			{
				rect.sizeDelta = new Vector2(wordmarkSize.x * ((result == PlayResult.Walk) ? 0.9f : 0.72f), wordmarkSize.y * 0.52f);
			}
			Vector2 restingPosition = rect.anchoredPosition;
			float num2 = result switch
			{
				PlayResult.Double => 1.07f, 
				PlayResult.Triple => 1.14f, 
				_ => 1f, 
			};
			rect.anchoredPosition = restingPosition + Vector2.up * (flag ? 18 : (-24));
			rect.localScale = wordmarkScale * (flag ? 1.28f : 0.94f);
			sequence.Append(DOTween.To(() => rect.anchoredPosition, delegate(Vector2 anchoredPosition)
			{
				rect.anchoredPosition = anchoredPosition;
			}, restingPosition, flag ? 0.12f : 0.24f).SetEase(Ease.OutCubic));
			sequence.Join(rect.DOScale(wordmarkScale * num2, flag ? 0.12f : 0.24f).SetEase(Ease.OutCubic));
			if (num2 > 1f)
			{
				sequence.Append(rect.DOScale(wordmarkScale, 0.16f).SetEase(Ease.OutSine));
			}
			if (result == PlayResult.DoublePlay)
			{
				AddStamp(-25f, 0.15f);
				AddStamp(25f, 0.29f);
			}
			sequence.AppendInterval((result == PlayResult.Triple) ? 1f : 0.78f);
			sequence.Append(DOTween.ToAlpha(() => wordmark.color, delegate(Color color)
			{
				wordmark.color = color;
			}, 0f, 0.22f));
			sequence.OnKill(delegate
			{
				if (rect) rect.anchoredPosition = restingPosition;
			});
		}
	}

	private void AddStrikeoutLine(string text, Sprite sprite, float y, float at)
	{
		Image line = RentStamp(text);
		line.sprite = sprite;
		line.preserveAspect = true;
		RectTransform rectTransform = line.rectTransform;
		rectTransform.sizeDelta = new Vector2(420f, 82f);
		rectTransform.anchoredPosition = Vector2.up * y;
		rectTransform.localScale = Vector3.one * 0.72f;
		line.gameObject.SetActive(value: false);
		sequence.InsertCallback(at, delegate
		{
			line.gameObject.SetActive(value: true);
		});
		sequence.Insert(at, rectTransform.DOScale(1.25f, 0.07f).SetEase(Ease.OutQuad));
		sequence.Insert(at + 0.07f, rectTransform.DOScale(1f, 0.12f).SetEase(Ease.OutCubic));
		sequence.Insert(1.2f, DOTween.ToAlpha(() => line.color, delegate(Color value)
		{
			line.color = value;
		}, 0f, 0.22f));
	}

	private void AddStamp(float x, float at)
	{
		Image mark = RentStamp("Double_Play_Stamp");
		mark.rectTransform.anchoredPosition = new Vector2(x, -94f);
		mark.rectTransform.sizeDelta = new Vector2(39f, 10f);
		mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f);
		mark.color = new Color32(169, 55, 55, byte.MaxValue);
		mark.gameObject.SetActive(value: false);
		sequence.InsertCallback(at, delegate
		{
			mark.gameObject.SetActive(value: true);
		});
		sequence.Insert(at, mark.rectTransform.DOScale(1f, 0.11f).From(1.6f).SetEase(Ease.OutCubic));
		sequence.Insert(1.16f, DOTween.ToAlpha(() => mark.color, delegate(Color value)
		{
			mark.color = value;
		}, 0f, 0.22f));
	}

	private Image RentStamp(string name)
	{
		Image image = stampPool.Rent();
		activeStamps.Add(image);
		image.name = name;
		image.sprite = null;
		image.preserveAspect = false;
		image.color = Color.white;
		image.rectTransform.localRotation = Quaternion.identity;
		image.rectTransform.localScale = Vector3.one;
		image.gameObject.SetActive(value: false);
		return image;
	}

	private void StartRunnerAdvance(byte bases, bool returnToBase)
	{
		occupiedBases?.SetPresentationActive(active: true);
		sequence.Append(wordmark.rectTransform.DOScale(wordmarkScale, 0.15f).From(wordmarkScale * 0.82f).SetEase(Ease.OutBack));
		sequence.AppendInterval(0.63f);
		sequence.Append(wordmark.DOFade(0f, 0.12f));
		GameObject gameObject = GameObject.Find("FirstBaseAnchor");
		GameObject gameObject2 = GameObject.Find("SecondBaseAnchor");
		GameObject gameObject3 = GameObject.Find("ThirdBaseAnchor");
		GameObject gameObject4 = GameObject.Find("HomeAnchor");
		if (gameObject == null || gameObject2 == null || gameObject3 == null || gameObject4 == null)
		{
			return;
		}
		Vector3[] array = new Vector3[4]
		{
			gameObject.transform.position,
			gameObject2.transform.position,
			gameObject3.transform.position,
			gameObject4.transform.position
		};
		fieldCamera = UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>();
		sequence.InsertCallback(0.9f, delegate
		{
			wordmark.enabled = false;
			if (advancingRunners.Count != 0 && !(fieldCamera == null))
			{
				fieldCamera.BeginHomeRunOverview();
				advanceOverview = true;
			}
		});
		for (int num = 0; num < 3; num++)
		{
			if ((bases & (1 << num)) == 0)
			{
				continue;
			}
			RunnerVisual visual = RentRunner();
			if (visual != null)
			{
				advancingRunners.Add(visual);
				Vector3 start = array[num];
				Vector3 end = array[num + 1];
				Quaternion facing = Quaternion.LookRotation(end - start);
				Quaternion back = Quaternion.LookRotation(start - end);
				visual.root.transform.SetPositionAndRotation(start + Vector3.up * 0.04f, facing);
				sequence.InsertCallback(0.9f, delegate
				{
					visual.root.SetActive(value: true);
				});
				sequence.Insert(0.9f, DOTween.To(delegate(float progress)
				{
					float num2 = Mathf.Abs(Mathf.Sin(progress * MathF.PI * 7f));
					float t = (returnToBase ? (0.25f * (1f - Mathf.Abs(2f * progress - 1f))) : progress);
					visual.root.transform.SetPositionAndRotation(Vector3.Lerp(start, end, t) + Vector3.up * (0.04f + 0.12f * num2), (returnToBase && progress > 0.5f) ? back : facing);
				}, 0f, 1f, 0.85f).SetEase(Ease.Linear));
			}
		}
		MinimumDuration = 4f;
	}

	private void StartHomeRun()
	{
		occupiedBases?.SetPresentationActive(active: true);
		homeRun = true;
		MinimumDuration = 11.5f;
		fieldCamera = UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>();
		fieldCamera?.BeginHomeRunOverview();
		RectTransform rectTransform = wordmark.rectTransform;
		RectTransform rectTransform2 = caption.rectTransform.parent as RectTransform;
		rectTransform.anchoredPosition = wordmarkPosition + Vector2.up * ((rectTransform2 != null) ? (rectTransform2.rect.height * 0.265f) : 265f);
		pulse = rectTransform.DOScale(wordmarkScale * 1.08f, 0.42f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
		Vector3[] array = new Vector3[4];
		string[] array2 = new string[4] { "HomeAnchor", "FirstBaseAnchor", "SecondBaseAnchor", "ThirdBaseAnchor" };
		for (int i = 0; i < array2.Length; i++)
		{
			GameObject gameObject = GameObject.Find(array2[i]);
			if (gameObject == null)
			{
				break;
			}
			array[i] = gameObject.transform.position;
			if (i == 3)
			{
				runner = RentRunner();
			}
		}
		if (runner != null)
		{
			runner.root.transform.position = array[0];
			runner.root.SetActive(value: true);
			for (int j = 0; j < 3; j++)
			{
				Vector3 start = array[j];
				Vector3 end = array[j + 1];
				Vector3 direction = end - start;
				sequence.Insert((float)j * 0.85f, DOTween.To(delegate(float progress)
				{
					float num2 = Mathf.Abs(Mathf.Sin(progress * MathF.PI * 7f));
					Vector3 position = Vector3.Lerp(start, end, progress) + Vector3.up * (0.04f + 0.12f * num2);
					runner.root.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction.normalized));
				}, 0f, 1f, 0.85f).SetEase(Ease.Linear));
			}
		}
		sequence.InsertCallback(2.5500002f, delegate
		{
			pulse?.Kill();
			wordmark.enabled = false;
		});
		AddFirework(0, 0.03f, accent: true);
		AddFirework(1, 0.2f, accent: true);
		for (int num = 0; num < 7; num++)
		{
			AddFirework(num + 2, 0.6f + (float)num * 0.46f, accent: false);
		}
		AddFirework(9, 4.2000003f, accent: true);
		AddFirework(10, 4.34f, accent: true);
	}

	private void ScheduleScoring(float start, int awayBefore, int homeBefore, int awayRuns, int homeRuns, bool preview, float homeApproach = 0f, bool? runnerHome = null)
	{
		if (sequence == null)
		{
			sequence = DOTween.Sequence();
		}
		sequence.timeScale = 0.5f;
		if ((object)fieldCamera == null)
		{
			fieldCamera = UnityEngine.Object.FindFirstObjectByType<FieldCameraDirector>();
		}
		GameObject gameObject = GameObject.Find("ThirdBaseAnchor");
		GameObject gameObject2 = GameObject.Find("HomeAnchor");
		if (gameObject != null && gameObject2 != null)
		{
			if (runner == null)
			{
				runner = RentRunner(runnerHome);
			}
			if (runner != null)
			{
				Vector3 to = gameObject2.transform.position;
				Vector3 from = Vector3.Lerp(gameObject.transform.position, to, homeApproach);
				Quaternion facing = Quaternion.LookRotation(to - from);
				sequence.InsertCallback(start, delegate
				{
					runner.root.transform.SetPositionAndRotation(from, facing);
					runner.root.SetActive(value: true);
					fieldCamera?.SetHomeRunCloseUp(from, to);
					scoringCloseUp = true;
				});
				sequence.Insert(start, DOTween.To(delegate(float progress)
				{
					float num3 = Mathf.Abs(Mathf.Sin(progress * MathF.PI * 7f));
					runner.root.transform.position = Vector3.Lerp(from, to, progress) + Vector3.up * (0.04f + 0.12f * num3);
				}, 0f, 1f, 1.65f).SetEase(Ease.Linear));
			}
		}
		float num = start + 1.65f;
		float num2 = num + 1.55f;
		score = scorePool.Rent();
		AddRollingScore(score.away, awayBefore, awayBefore + awayRuns, start, num);
		AddRollingScore(score.home, homeBefore, homeBefore + homeRuns, start, num);
		sequence.InsertCallback(start, delegate
		{
			caption.enabled = false;
			score.root.SetActive(value: true);
		});
		sequence.InsertCallback(num2 - 0.12f, delegate
		{
			score.root.SetActive(value: false);
			if (runner != null)
			{
				runner.root.SetActive(value: false);
			}
			if (scoringCloseUp)
			{
				fieldCamera?.EndHomeRunCloseUp();
			}
			scoringCloseUp = false;
			caption.enabled = !preview && Managers.GameState.State.IsFinished;
		});
		MinimumDuration = Mathf.Max(MinimumDuration, num2 / 0.5f);
	}

	private ScoreVisual CreateScoreVisual()
	{
		GameObject gameObject = new GameObject("Scoring_Play_Score", typeof(RectTransform));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(caption.transform, worldPositionStays: false);
		rectTransform.sizeDelta = new Vector2(414f, 140f);
		rectTransform.localScale = wordmarkScale;
		gameObject.SetActive(value: false);
		ScoreGlyph(rectTransform, "Separator", ":", 0f);
		return new ScoreVisual
		{
			root = gameObject,
			away = CreateScoreDrum(rectTransform, "Away", -128f),
			home = CreateScoreDrum(rectTransform, "Home", 128f)
		};
	}

	private (Text current, Text next) CreateScoreDrum(RectTransform parent, string name, float x)
	{
		RectTransform rectTransform = (RectTransform)new GameObject(name + "_Score_Mask", typeof(RectTransform), typeof(RectMask2D)).transform;
		rectTransform.SetParent(parent, worldPositionStays: false);
		rectTransform.anchoredPosition = Vector2.right * x;
		rectTransform.sizeDelta = new Vector2(230f, 132f);
		return (current: ScoreGlyph(rectTransform, "Current", "", 0f), next: ScoreGlyph(rectTransform, "Next", "", 0f));
	}

	private void AddRollingScore((Text current, Text next) drum, int before, int after, float start, float homeIn)
	{
		var (current, next) = drum;
		current.text = before.ToString();
		current.rectTransform.anchoredPosition = Vector2.zero;
		next.enabled = before < after;
		if (before < after)
		{
			next.text = after.ToString();
			next.rectTransform.anchoredPosition = Vector2.up * 132f;
			sequence.Insert(start + 0.18f, DOTween.To(SetDrumOffset, 0f, -30.36f, 1.0699999f).SetEase(Ease.OutSine));
			sequence.Insert(homeIn - 0.4f, DOTween.To(SetDrumOffset, -30.36f, -24.36f, 0.1f).SetEase(Ease.OutQuad));
			sequence.Insert(homeIn - 0.3f, DOTween.To(SetDrumOffset, -24.36f, -30.36f, 0.12f).SetEase(Ease.OutQuad));
			sequence.Insert(homeIn, DOTween.To(SetDrumOffset, -30.36f, -137f, 0.13f).SetEase(Ease.InQuad));
			sequence.Insert(homeIn + 0.13f, DOTween.To(SetDrumOffset, -137f, -132f, 0.07f).SetEase(Ease.OutQuad));
		}
		void SetDrumOffset(float y)
		{
			current.rectTransform.anchoredPosition = Vector2.up * y;
			next.rectTransform.anchoredPosition = Vector2.up * (132f + y);
		}
	}

	private Text ScoreGlyph(RectTransform parent, string name, string value, float x)
	{
		Text component = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
		component.transform.SetParent(parent, worldPositionStays: false);
		component.rectTransform.anchoredPosition = Vector2.right * x;
		component.rectTransform.sizeDelta = new Vector2(224f, 132f);
		component.font = caption.font;
		component.fontStyle = FontStyle.Italic;
		component.fontSize = 96;
		component.alignment = TextAnchor.MiddleCenter;
		component.horizontalOverflow = HorizontalWrapMode.Overflow;
		component.verticalOverflow = VerticalWrapMode.Overflow;
		component.color = new Color32(byte.MaxValue, 236, 193, byte.MaxValue);
		component.raycastTarget = false;
		component.text = value;
		Outline component2 = component.GetComponent<Outline>();
		component2.effectColor = new Color32(16, 38, 64, byte.MaxValue);
		component2.effectDistance = new Vector2(4f, -5f);
		return component;
	}

	private RunnerVisual RentRunner(bool? home = null)
	{
		RunnerVisual runnerVisual = runnerPool.Rent();
		if (runnerVisual != null)
		{
			uniforms?.ApplyRunner(runnerVisual.root, home);
		}
		return runnerVisual;
	}

	private RunnerVisual CreateRunner()
	{
		GameObject gameObject = ((runnerModel != null) ? UnityEngine.Object.Instantiate(runnerModel) : new GameObject("Runner"));
		gameObject.name = "Runner_Presentation";
		gameObject.SetActive(value: false);
		return new RunnerVisual
		{
			root = gameObject
		};
	}

	public void PlayVictoryFireworks(RectTransform anchor)
	{
		sequence = DOTween.Sequence().SetUpdate(isIndependentUpdate: true);
		AddFirework(0, 0.03f, accent: true, anchor);
		AddFirework(1, 0.2f, accent: true, anchor);
		AddFirework(2, 0.54f, accent: true, anchor);
		AddFirework(3, 0.69f, accent: true, anchor);
	}

	private void AddFirework(int burst, float start, bool accent, RectTransform anchor = null)
	{
		FireworkBurst reused = fireworkPool.Rent();
		activeFireworks.Add(reused);
		RectTransform origin = reused.origin;
		Image[] sparks = reused.sparks;
		Vector2[] vectors = reused.vectors;
		Color32[] colors = reused.colors;
		Image center = reused.center;
		origin.SetParent((anchor != null) ? anchor : caption.rectTransform, worldPositionStays: false);
		origin.SetAsFirstSibling();
		RectTransform rectTransform = origin;
		Vector2 anchorMin = (origin.anchorMax = new Vector2((burst % 2 == 0) ? 0.14f : 0.86f, (!(anchor != null)) ? ((burst % 3 == 0) ? 1.18f : 0.55f) : ((burst < 2) ? 0.89f : 0.78f)));
		rectTransform.anchorMin = anchorMin;
		origin.anchoredPosition = Vector2.zero;
		int count = (accent ? 16 : 12);
		bool flag = burst % 2 != 0;
		for (int i = 0; i < sparks.Length; i++)
		{
			sparks[i].gameObject.SetActive(i < count);
			if (i < count)
			{
				float z = (float)i * 360f / (float)count + (float)burst * 17f;
				Quaternion quaternion = Quaternion.Euler(0f, 0f, z);
				sparks[i].rectTransform.localRotation = quaternion;
				vectors[i] = quaternion * Vector3.up * ((accent ? 143 : 105) + i % 3 * 19);
				colors[i] = ((i % 4 == 0) ? new Color32(byte.MaxValue, 241, 192, byte.MaxValue) : (flag ? new Color32(byte.MaxValue, 139, 182, byte.MaxValue) : new Color32(byte.MaxValue, 196, 62, byte.MaxValue)));
			}
		}
		sequence.InsertCallback(start, delegate
		{
			origin.gameObject.SetActive(value: true);
			reused.system.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			DrawFirework(0f);
		});
		sequence.Insert(start, DOTween.To(DrawFirework, 0f, 1f, 0.62f).SetEase(Ease.Linear));
		sequence.InsertCallback(start + 0.62f, delegate
		{
			activeFireworks.Remove(reused);
			fireworkPool.Return(reused);
		});
		void DrawFirework(float progress)
		{
			float num = 1f - Mathf.Pow(1f - progress, 3f);
			float a = 1f - Mathf.InverseLerp(0.26f, 1f, progress);
			for (int j = 0; j < count; j++)
			{
				Color color = colors[j];
				color.a = a;
				reused.particles[j] = new ParticleSystem.Particle
				{
					position = vectors[j] * num + Vector2.down * (25f * progress * progress),
					startColor = color,
					startSize = Mathf.Lerp(accent ? 32f : 25f, 8f, progress),
					startLifetime = 0.62f,
					remainingLifetime = Mathf.Max(0.001f, 0.62f * (1f - progress))
				};
			}
			reused.system.SetParticles(reused.particles, count);
			int particles = reused.system.GetParticles(reused.particles);
			for (int k = 0; k < particles; k++)
			{
				ParticleSystem.Particle particle = reused.particles[k];
				sparks[k].rectTransform.anchoredPosition = particle.position;
				sparks[k].rectTransform.sizeDelta = new Vector2((k % 3 == 0) ? 9f : 6f, particle.startSize);
				sparks[k].color = particle.startColor;
			}
			float a2 = 1f - Mathf.Clamp01(progress * 3.2f);
			center.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(accent ? 35f : 25f, 8f, progress);
			center.color = new Color(1f, 0.93f, 0.69f, a2);
		}
	}

	private FireworkBurst CreateFirework()
	{
		RectTransform component = new GameObject("Home_Run_Firework", typeof(RectTransform)).GetComponent<RectTransform>();
		component.SetParent(caption.transform, worldPositionStays: false);
		component.SetAsFirstSibling();
		component.sizeDelta = Vector2.zero;
		component.gameObject.SetActive(value: false);
		Image[] array = new Image[16];
		Vector2[] vectors = new Vector2[16];
		Color32[] colors = new Color32[16];
		for (int i = 0; i < 16; i++)
		{
			array[i] = CreateImage(component, "Spark");
		}
		Image image = CreateImage(component, "Burst_Center");
		image.color = new Color32(byte.MaxValue, 236, 174, byte.MaxValue);
		image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
		ParticleSystem particleSystem = component.gameObject.AddComponent<ParticleSystem>();
		ParticleSystem.MainModule main = particleSystem.main;
		main.playOnAwake = false;
		main.loop = false;
		main.maxParticles = 16;
		particleSystem.GetComponent<ParticleSystemRenderer>().enabled = false;
		return new FireworkBurst
		{
			origin = component,
			sparks = array,
			vectors = vectors,
			colors = colors,
			center = image,
			system = particleSystem,
			particles = new ParticleSystem.Particle[16]
		};
	}

	private static Image CreateImage(Transform parent, string name)
	{
		Image component = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
		component.transform.SetParent(parent, worldPositionStays: false);
		component.raycastTarget = false;
		return component;
	}

	private static void Hide(Component item)
	{
		if (item != null)
		{
			item.gameObject.SetActive(value: false);
		}
	}

	private static void DestroyRoot(Component item)
	{
		if (item != null)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
	}

	public void Clear()
	{
		sequence?.Kill();
		sequence = null;
		pulse?.Kill();
		pulse = null;
		if (fieldCamera && (homeRun || advanceOverview || scoringCloseUp))
		{
			fieldCamera?.EndHomeRunCloseUp();
		}
		homeRun = false;
		scoringCloseUp = false;
		advanceOverview = false;
		foreach(var renderer in hiddenFielders)if(renderer)renderer.forceRenderingOff=false;
		hiddenFielders.Clear();
		foreach(var model in incoming.Values)if(model)model.gameObject.SetActive(false);
		foreach(var model in outgoing.Values)if(model)model.gameObject.SetActive(false);
		foreach (RunnerVisual advancingRunner in advancingRunners)
		{
			runnerPool.Return(advancingRunner);
		}
		advancingRunners.Clear();
		if(occupiedBases)occupiedBases.SetPresentationActive(active: false);
		MinimumDuration = 0f;
		foreach (Image activeStamp in activeStamps)
		{
			stampPool.Return(activeStamp);
		}
		activeStamps.Clear();
		foreach (FireworkBurst activeFirework in activeFireworks)
		{
			fireworkPool.Return(activeFirework);
		}
		activeFireworks.Clear();
		runnerPool.Return(runner);
		runner = null;
		scorePool.Return(score);
		score = null;
		if (wordmark != null)
		{
			wordmark.enabled = false;
			wordmark.rectTransform.localScale = wordmarkScale;
			wordmark.rectTransform.anchoredPosition = wordmarkPosition;
			wordmark.rectTransform.sizeDelta = wordmarkSize;
		}
		if (caption != null)
		{
			caption.enabled = true;
		}
	}

	public void Dispose()
	{
		Clear();
		foreach(var model in incoming.Values)if(model)UnityEngine.Object.Destroy(model.gameObject);
		foreach(var model in outgoing.Values)if(model)UnityEngine.Object.Destroy(model.gameObject);
		foreach (Sprite value in artwork.Values)
		{
			UnityEngine.Object.Destroy(value);
		}
		if (strikeoutStrike != null)
		{
			UnityEngine.Object.Destroy(strikeoutStrike);
		}
		if (halfInningArtwork != null)
		{
			UnityEngine.Object.Destroy(halfInningArtwork);
		}
	}
}

}


