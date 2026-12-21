using System;
using UnityEngine;

namespace FullCount {

public sealed class OutfieldResultLayout : MonoBehaviour
{
	[Serializable]
	public sealed class Slot
	{
		public PocketTrigger trigger;

		public TextMesh label;

		public Renderer[] surfaces;
	}

	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private Slot[] slots;

	[SerializeField]
	private PocketKind[] distribution = new PocketKind[7]
	{
		PocketKind.Out,
		PocketKind.Out,
		PocketKind.Single,
		PocketKind.Single,
		PocketKind.Double,
		PocketKind.Triple,
		PocketKind.HomeRun
	};

	private MaterialPropertyBlock properties;
	private int batter = -1;
	private Guid match;
	private float elapsed;
	private const float FirstStop = 0.86f;
	private const float StopInterval = 0.145f;
	internal float ReelTime => elapsed;
	internal static float StopTime(int leftIndex) => FirstStop + leftIndex * StopInterval;
	private bool rolling;
	internal bool PreviewingBonus { get; set; }
	internal BonusDirector Bonus => GetComponent<BonusDirector>();
    internal bool Rolling => rolling || PreviewingBonus || (Bonus && Bonus.Busy);
    // A substitution queues a new roll while the game is paused. More reserves can
    // join before the first frame of that roll, without reopening an active spin.
    private bool rosterRoll;
    internal bool RosterRollPending => rosterRoll && rolling && elapsed == 0f && !PreviewingBonus;
    internal void FinishBonuses(){if(!NetworkGameSession.IsRemote)flow.RefreshPreparation();}
	internal int RollNumber { get; private set; }

	private void Update()
	{
		if (TutorialSession.HoldReels || !rolling || flow.ReturningToPlay || PauseMenuUI.IsPaused ||
			(NetworkGameSession.IsActive && (!NetworkGameSession.Instance.MatchReady || NetworkGameSession.Instance.MatchPaused)))
			return;
		float previous = elapsed;
		elapsed += Time.deltaTime;
		for (int i = 0; i < slots.Length; i++)
		{
			if (previous >= StopTime(i) || elapsed < StopTime(i)) continue;
			MatchAudio.SlotStop();
			break;
		}
		if (elapsed >= StopTime(slots.Length - 1) + 0.2f)
		{
			if (TutorialSession.View && TutorialSession.View.BeforeBonuses()) return;
			rolling = false;
            if(Bonus)Bonus.BeginStages();else FinishBonuses();
		}
	}

	private void BeginRoll(int completed, bool animate)
	{
		rosterRoll = false;
		batter = completed;
		RollNumber++;
		elapsed = animate ? 0f : StopTime(slots.Length - 1) + 1f;
		rolling = animate;
		if (!NetworkGameSession.IsRemote) flow.RefreshPreparation();
	}

	public Slot[] Slots => slots;

	public PocketKind[] Distribution => (PocketKind[])distribution.Clone();

	public void Configure(PlayerController game, Slot[] bindings)
	{
		flow = game;
		slots = bindings;
	}

	public void ConfigureDistribution(PocketKind[] values)
	{
		if (slots == null || values == null || values.Length != slots.Length)
		{
			throw new ArgumentException("Each slot needs one result.");
		}
		distribution = (PocketKind[])values.Clone();
	}

	private void OnEnable()
	{
		if (flow != null)
		{
			flow.PlayReset += Shuffle;
		}
	}

	private void OnDisable()
	{
		if (flow != null)
		{
			flow.PlayReset -= Shuffle;
		}
	}

	private void Start()
	{
		Shuffle();
	}

	public void Shuffle()
	{
		if (NetworkGameSession.IsRemote)
		{
			return;
		}
		if (slots == null || distribution.Length != slots.Length)
		{
			Debug.LogError("Outfield distribution must match slot count.", this);
			return;
		}
		var game = Managers.GameState;
		var state = game.State;
		if (state == null || state.IsFinished)return;
        if(match==game.MatchId && batter==state.CompletedBatters)return;
		match = game.MatchId;
        GetComponent<PitchStamina>()?.PrepareComputerPitcher(state);
		var results = (PocketKind[])distribution.Clone();
		for (int i = results.Length - 1; i > 0; i--)
		{
			int j = UnityEngine.Random.Range(0, i + 1);
			(results[i], results[j]) = (results[j], results[i]);
		}
		if (TutorialSession.First)
		{
			// Keep the first flight on the central wall, without changing any slot totals.
			int centre=0, homer=Array.IndexOf(results,PocketKind.HomeRun);
			for(int i=1;i<slots.Length;i++)
				if(slots[i].trigger.Volume.bounds.center.z>slots[centre].trigger.Volume.bounds.center.z)centre=i;
			if(homer>=0)(results[centre],results[homer])=(results[homer],results[centre]);
		}
		for (int i = 0; i < slots.Length; i++)
			slots[i].trigger.Configure(results[i]);
		Bonus?.ResetPlate(MatchSkills.Plate(state,MatchSkills.Pack(GetComponent<GameController>().FieldTeam),results));
        BeginRoll(state.CompletedBatters, true);
	}

	internal void RefreshRoster(GameState state,TeamLineup team,int slot)
    {
        if(!Bonus || Bonus.Packet==null)return;
        var original=new PocketKind[slots.Length];
        for(int i=0;i<slots.Length;i++)original[i]=(PocketKind)Bonus.Packet[8+i];
        var packet=MatchSkills.Plate(state,MatchSkills.Pack(team),original);
        if(TutorialSession.Active ? (!state.IsTop && slot==9) : state.IsTop ? slot==9 : slot==state.HomeCompletedBatters%9){
            for(int i=0;i<slots.Length;i++)slots[i].trigger.Configure(original[i]);
            Bonus.ResetPlate(packet,announcePitcher:slot==9);
            BeginRoll(state.CompletedBatters,true);
            rosterRoll = true;
        }else{
            Array.Copy(packet,Bonus.Packet,packet.Length);
        }
    }

    internal void Tint(Slot slot, Color color)
	{
		if (properties == null) properties = new MaterialPropertyBlock();
		foreach (Renderer surface in slot.surfaces)
		{
			if (!surface || !surface.enabled) continue;
			surface.GetPropertyBlock(properties);
			properties.SetColor("_BaseColor", color);
			surface.SetPropertyBlock(properties);
		}
	}

	public void ApplyNetwork(byte[] packet,byte[] results, int completed, bool ready)
    {
        if (results == null || results.Length != slots.Length || packet==null || packet.Length!=slots.Length+17) return;
        if (completed!=batter || Bonus.Packet==null)
        {
            if(!ready && batter>=0)return;
            for(int i=0;i<slots.Length;i++)slots[i].trigger.Configure((PocketKind)packet[8+i]);
            Bonus.ResetPlate(packet);
            BeginRoll(completed,true);
        }
        else if (!Rolling) Bonus.SyncPitch(results);
    }

    public static string Label(PocketKind kind)
	{
		return kind switch
		{
			PocketKind.HomeRun => "HR", 
			PocketKind.Triple => "3B", 
			PocketKind.Double => "2B", 
			PocketKind.Single => "1B", 
			_ => "OUT", 
		};
	}

	public static Color ColorFor(PocketKind kind)
	{
		return kind switch
		{
			PocketKind.Triple => new Color(0.65f, 0.25f, 0.92f), 
			PocketKind.Double => new Color(0.08f, 0.7f, 0.75f), 
			PocketKind.Single => new Color(0.08f, 0.4f, 0.95f), 
			PocketKind.Out => new Color(0.92f, 0.16f, 0.16f), 
			_ => new Color(1f, 0.65f, 0.06f), 
		};
	}
}
}
