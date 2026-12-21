using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class MatchResultPanel : MonoBehaviour
{
	[SerializeField]
	private Text outcome;

	[SerializeField]
	private Text homeName;

	[SerializeField]
	private Text awayName;

	[SerializeField]
	private Text homeScore, awayScore, homeRow, awayRow, status, lobbyLabel, pitchingLabel;

    [SerializeField] private RectTransform[] columns;

	[SerializeField]
	private Text[] numericCells;

	[SerializeField]
	private Text[] currentStats;

	[SerializeField]
	private Text[] statChanges;

	[SerializeField]
	private RectTransform fireworks;

	[SerializeField]
	private Button lobby;

    [Header("Match growth")]
    public Button openGrowth, closeGrowth;
    public GameObject growthPanel;
    public Text growthTitle;
    public Button reservePage;
    public Text pageLabel;
    private bool reserves;
    public Text[] growthCells;
    private TeamLineup starters, final;
    private bool sampleData;
    private void ShowGrowth()
    {
        if (starters!=null) RenderGrowth(starters,final,sampleData);
    }

    internal void PreviewGrowth()
    {
        if(!growthPanel || gameObject.scene.name!="TestScene")return;
        var state=new GameState{StartingInning=7,Inning=9,IsTop=false,IsFinished=true,
                HomeScore=3,AwayScore=2,HomeHits=5,HomeRunsOnPlay=1,AwayHits=4,HomeAtBats=12,HomePitchingOuts=9};
        int[] runs={1,0,1,0,1,2};
        for(int i=0;i<6;i++)state.RecordInningRuns(7+i%3,i<3,runs[i]);
        Show(state,null,()=>{});
    }

    private void Sample()
    {
        var before=TeamLineup.Load();
        var rules=GrowthRules.Current;
        // Keep the example independent of the saved roster, even for capped players.
        for(int i=0;i<10;i++)
            before.players[i]=new LineupPlayer{name=before.players[i].name,number=before.players[i].number,
                xp=i==0 || i==9 ? rules.xpPerLevel-1 : 0};
        var after=TeamLineup.FromJson(JsonUtility.ToJson(before));
        var results=new[]{PlayResult.HomeRun,PlayResult.Single,PlayResult.Out,PlayResult.Double,
            PlayResult.Ball,PlayResult.Triple,PlayResult.Strike,PlayResult.Out,PlayResult.Single,PlayResult.Strike};
        for(int i=0;i<results.Length;i++){
            var state=new GameState{IsTop=i==9,HomeCompletedBatters=i,CompletedBatters=i,Strikes=2,Balls=3};
            var next=BaseballRules.Apply(state,results[i],out var resolved);
            after.Record(state,next,resolved,rules);
        }
        starters=before;
        final=after;
    }

    private void RenderGrowth(TeamLineup before,TeamLineup after,bool sample,bool showReserves=false)
    {
        reserves=showReserves;
        bool used=false;
        for(int i=10;i<14;i++)used |= after.players[i].appearances>before.players[i].appearances;
        reservePage.gameObject.SetActive(!sample && used);
        pageLabel.text=reserves?"선발 선수":"교체 선수";
        growthTitle.text=sample?"선수 성장    /    테스트  ·  저장 안 됨":"경기 결과    /    선수 성장";
        var rules=GrowthRules.Current;
        for(int i=0;i<10;i++){
            int at=i*5;
            if(reserves && i>=4){
                for(int k=0;k<5;k++)growthCells[at+k].text="";
                continue;
            }
            int slot=reserves?10+i:i;
            var a=before.players[slot];
            var p=after.players[slot];
            bool max=p.Invested+p.points>=rules.maxPoints;
            bool up=p.level>a.level;
            string role=reserves?(i>=2?"구원":"야수"):i==9?"투수":$"{i+1}번";
            growthCells[at].text=$"{role}   {p.name}";
            growthCells[at+1].text=p.appearances==a.appearances ? "출전 기록 없음" :
                TeamLineup.Pitcher(slot) ? $"{p.outs-a.outs}아웃   {p.strikeouts-a.strikeouts}탈삼진   {p.hits-a.hits}피안타" :
                $"{p.atBats-a.atBats}타수   {p.hits-a.hits}안타   {p.homers-a.homers}홈런   {p.walks-a.walks}볼넷";
            growthCells[at+2].text=$"+{a.ExperienceTo(p,rules)} EXP";
            string progress=max?"MAX":$"{p.xp}/{rules.xpPerLevel}";
            growthCells[at+3].text=up?$"Lv.{a.level} → {p.level}   {progress}":$"Lv.{p.level}   {progress}";
            growthCells[at+4].text=up?$"+{p.points-a.points} P":max?"MAX":"—";
            growthCells[at+3].color=up?new Color32(255,201,75,255):Color.white;
        }
        reservePage.onClick.RemoveListener(ToggleReserves);
        reservePage.onClick.AddListener(ToggleReserves);
        if(reserves)growthTitle.text="경기 결과    /    교체 선수 성장";
        closeGrowth.onClick.RemoveListener(CloseGrowth);
        closeGrowth.onClick.AddListener(CloseGrowth);
        growthPanel.SetActive(true);
        growthPanel.transform.SetAsLastSibling();
    }
    private void ToggleReserves()=>RenderGrowth(starters,final,sampleData,!reserves);
    private void CloseGrowth()=>growthPanel.SetActive(false);

	[Header("Player records")]
    public GameObject recordPanel;
    public Button openRecords, closeRecords, recordToggle;
    public Text recordTitle, recordToggleLabel;
    public Text[] recordCells;
    private bool bench;

    private void Records(bool substitutes)
    {
        if (starters == null || final == null) return;
        bench = substitutes;
        recordTitle.text = bench ? "교체 선수 기록" : "선발 선수 기록";
        recordToggleLabel.text = bench ? "선발 선수" : "교체 선수";
        for(int row=0;row<10;row++)
        {
            int slot = bench ? row+10 : row;
            int at = row*6;
            for(int col=0;col<6;col++)recordCells[at+col].text="";
            if(slot>=14)continue;
            var a=starters.players[slot];
            var b=final.players[slot];
            bool pitcher=TeamLineup.Pitcher(slot);
            string role = bench ? (pitcher?"구원":"후보") : (pitcher?"선발 투수":$"{slot+1}번");
            recordCells[at].text=role+"   "+b.name;
            if(b.appearances==a.appearances){
                recordCells[at+1].text="기록 없음";
                continue;
            }
            int outs=b.outs-a.outs;
            recordCells[at+1].text=pitcher?$"{outs/3}.{outs%3} 이닝":(b.atBats-a.atBats).ToString();
            recordCells[at+2].text=(b.hits-a.hits)+(pitcher?" 피안타":"");
            recordCells[at+3].text=(b.homers-a.homers)+(pitcher?" 피홈런":"");
            recordCells[at+4].text=(b.walks-a.walks).ToString();
            recordCells[at+5].text=(b.strikeouts-a.strikeouts)+(pitcher?" 탈삼진":"");
        }
        recordPanel.SetActive(true);
    }

    private void LayoutInnings(GameState state)
    {
        int first=Mathf.Clamp(state.StartingInning,1,11);
        int last=Mathf.Clamp(state.Inning,first,11);
        int count=last-first+1;
        status.text=state.EndedByMercyRule?"콜드게임":(last>9?"연장 ":"")+last+"회 종료";
        for(int i=1;i<=11;i++)
        {
            var column=columns[i-1];
            bool show=i>=first && i<=last;
            column.gameObject.SetActive(show);
            if(!show)continue;
            float width=637f/count;
            column.anchoredPosition=new Vector2(-311+(i-first+.5f)*width,0);
            column.localScale=new Vector3(Mathf.Min(1,width/108f),Mathf.Min(1,width/75f),1);
        }
    }

    private Action closePreview;

	public bool IsShowing => base.gameObject.activeSelf;

	private void Awake()
	{
		lobby.onClick.AddListener(ReturnToLobby);
        openGrowth.onClick.AddListener(ShowGrowth);
        openRecords.onClick.AddListener(()=>Records(false));
        closeRecords.onClick.AddListener(()=>recordPanel.SetActive(false));
        recordToggle.onClick.AddListener(()=>Records(!bench));
	}

	internal void Show(GameState state, PlayResultPresentation presentation, Action onPreviewClosed = null)
	{
		if (TutorialSession.Active) return;
		if (!IsShowing)
		{
			closePreview = onPreviewClosed;
            var game=FindFirstObjectByType<GameController>();
            sampleData=closePreview!=null && gameObject.scene.name=="TestScene";
            if(sampleData)Sample();
            else{
                starters=game && GameModeSelection.IsSingleMatch && gameObject.scene.name=="GameScene" ? game.GrowthBefore : null;
                final=starters!=null ? game.GrowthAfter : null;
            }
            bool details=starters!=null && final!=null;
            openGrowth.gameObject.SetActive(details);
            openRecords.gameObject.SetActive(details);
            lobby.GetComponent<RectTransform>().anchoredPosition=new Vector2(details?-468:0,-379);
            lobbyLabel.text=closePreview==null?"로비로":"닫기";
            recordPanel.SetActive(false);
            LayoutInnings(state);
			if (closePreview == null)
			{
				Managers.GameState.RevealState();
			}
			bool useMultiplayerEndRules = state.UseMultiplayerEndRules;
			bool flag = closePreview != null || GameModeSelection.IsSingleMatch || (useMultiplayerEndRules && NetworkGameSession.Instance != null && NetworkGameSession.Instance.LocalIsHomeAtMatch);
			string text = ((!useMultiplayerEndRules) ? PlayerProfile.MatchName(home: true) : NetworkGameSession.Instance?.HomePlayerName);
			string text2 = ((!useMultiplayerEndRules) ? PlayerProfile.MatchName(home: false) : NetworkGameSession.Instance?.AwayPlayerName);
			homeName.text = sampleData ? "풀카운트" : (string.IsNullOrEmpty(text) ? "홈팀" : text);
			awayName.text = sampleData ? "레드윙스" : (string.IsNullOrEmpty(text2) ? "원정팀" : text2);
			homeScore.text=state.HomeScore.ToString();
            awayScore.text=state.AwayScore.ToString();
            homeRow.text=homeName.text;
            awayRow.text=awayName.text;
			int num = (flag ? (state.HomeScore - state.AwayScore) : (state.AwayScore - state.HomeScore));
			outcome.text=num>0?"승리!":num<0?"패배":"무승부";
            Color32 gold=new Color32(255,196,66,255);
            Color32 paper=new Color32(255,249,232,255);
            outcome.color=num>0?gold:num<0?new Color32(255,120,110,255):new Color32(85,230,195,255);
            homeScore.color=state.HomeScore>state.AwayScore?gold:paper;
            awayScore.color=state.AwayScore>state.HomeScore?gold:paper;
			WriteRow(0, state, home: true);
			WriteRow(13, state, home: false);
			var savedBefore = closePreview == null && !useMultiplayerEndRules && game
                ? game.ProfileBeforeResult : null;
            var matchProfileStats = savedBefore ?? MatchProfileStats.Load(useMultiplayerEndRules);
			MatchProfileStats matchProfileStats2 = matchProfileStats.WithResult(state, flag, num);
			if (!savedBefore.HasValue && closePreview == null && base.gameObject.scene.name == "GameScene")
			{
				matchProfileStats2.Stage(useMultiplayerEndRules);
				PlayerPrefs.Save();
			}
			WriteMetric(0, matchProfileStats.WinRate, matchProfileStats2.WinRate, "0.#", "%", "%p");
			WriteMetric(1, matchProfileStats.Average, matchProfileStats2.Average, ".000", "", "");
			pitchingLabel.text = useMultiplayerEndRules ? "평균자책점" : "이번 경기 실점";
            if (useMultiplayerEndRules)
                WriteMetric(2, matchProfileStats.Era, matchProfileStats2.Era, "0.00", "", "", lowerIsBetter: true);
            else
            {
                currentStats[2].text=state.AwayScore.ToString();
                statChanges[2].text="";
            }
			base.gameObject.SetActive(value: true);
			if (num > 0)
			{
				presentation?.PlayVictoryFireworks(fireworks);
			}
		}
	}

	private void WriteRow(int start, GameState state, bool home)
	{
		for (int i = 0; i < 11; i++)
		{
			var cell=numericCells[start+i];
            cell.text = state.RunsInInning(i+1,!home)?.ToString() ?? "—";
            cell.color = home && i+1==state.Inning && state.IsWalkOffHit
                ? new Color32(85,230,195,255) : new Color32(255,249,232,255);
		}
		numericCells[start + 11].text = (home ? state.HomeScore : state.AwayScore).ToString();
		numericCells[start + 11 + 1].text = (home ? state.HomeHits : state.AwayHits).ToString();
	}

	private void WriteMetric(int index, double? before, double? after, string format, string valueSuffix, string deltaSuffix, bool lowerIsBetter = false)
	{
		currentStats[index].text = (after.HasValue ? (after.Value.ToString(format, CultureInfo.InvariantCulture) + valueSuffix) : "—");
		Text text = statChanges[index];
		text.text = "—";
        text.color=Color.white;
		if (before.HasValue && after.HasValue)
		{
			double value = after.Value - before.Value;
			value = Math.Round(value, index switch
			{
				1 => 3, 
				0 => 1, 
				_ => 2, 
			});
			text.text = ((value > 0.0) ? "+" : "") + value.ToString(format, CultureInfo.InvariantCulture) + deltaSuffix;
			if (value != 0.0)
			{
				text.color = ((value < 0.0 == lowerIsBetter) ? new Color32(85,230,195,255) : new Color32(255,120,110,255));
			}
		}
	}

	private void ReturnToLobby()
	{
		if (closePreview != null)
		{
			Action action = closePreview;
			closePreview = null;
			base.gameObject.SetActive(value: false);
			action();
			return;
		}
		if (NetworkGameSession.IsActive)
		{
			NetworkGameSession.Instance.LeaveCompletedMatch();
		}
		string scene = (Application.CanStreamedLevelBeLoaded("LobbyScene") ? "LobbyScene" : "TitleScene");
		Managers.Loading.TryLoad(scene);
	}
}

}
