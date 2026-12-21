using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed class LineupMenu : MonoBehaviour
    {
        [Serializable] public class Row
        {
            public Button button;
            public Image stripe;
            public Text name, position, level;
        }
        [Serializable] public class Metric
        {
            public Text title, value;
        }
        [Serializable] public class Stat
        {
            public Text title, value, tier;
            public Image bar;
            public Button add, minus;
        }
        [Header("Lobby")]
        public Button open, close, save;
        public GameObject panel;
        public StadiumScoreboard scoreboard;
        [Header("Roster")]
        public Row[] rows;
        public Button up, down, exchange;
        public Text exchangeLabel;
        public Button[] field;
        public Text[] fieldNames;
        public GameObject diamond, details;
        public Toggle lineup, squad;
        public SquadOverview overview;
        public GameObject bench, battingOrder;
        public Image selectedPortrait,detailsPortrait;
        public Text lineupLabel;
        private bool swapping;
        public InputField playerName;
        public Text role, status;
        [Header("Player tabs")]
        public Toggle growth, records;
        public Text growthLabel, recordsLabel;
        public GameObject growthPanel, recordsPanel;
        public Text balance, progress;
        public Image experience;
        public Stat[] stats;
        public Metric[] metrics;
        public GrowthRules rules;
        public Color selected, normal, accent;
        public LobbyMenuController lobby;
        public Button representative;
        public Text representativeLabel;
        private TeamLineup team;
        private int index;
        private readonly int[,] allocated = new int[14,4];
        private LineupPlayer Player => team.players[index];

        private void Awake()
        {
            open.onClick.AddListener(Open);
            if (representative) representative.onClick.AddListener(()=>{
                foreach (var p in team.players) p.representative = p == Player;
                Refresh();
            });
            close.onClick.AddListener(Close);
            save.onClick.AddListener(Save);
            up.onClick.AddListener(()=>Move(-1));
            down.onClick.AddListener(()=>Move(1));
            exchange.onClick.AddListener(()=>{swapping=!swapping;Refresh();});
            overview.Bind(Select,()=>growth.isOn=true);
            squad.onValueChanged.AddListener(_=>Tabs());
            lineup.onValueChanged.AddListener(_=>Tabs());
            playerName.onEndEdit.AddListener(Rename);
            for(int i=0;i<rows.Length;i++){
                int k=i;
                rows[i].button.onClick.AddListener(()=>Pick(k));
            }
            for(int i=0;i<field.Length;i++){
                int k=i;
                field[i].onClick.AddListener(()=>Pick(Slot(k)));
            }
            for(int i=0;i<stats.Length;i++){
                int k=i;
                stats[k].add.onClick.AddListener(()=>Spend(k,1));
                stats[k].minus.onClick.AddListener(()=>Spend(k,-1));
            }
            growth.onValueChanged.AddListener(_=>Tabs());
            records.onValueChanged.AddListener(_=>Tabs());
            panel.SetActive(false);
        }

        private void Open()
        {
            team = TeamLineup.Load();
            Array.Clear(allocated,0,allocated.Length);
            panel.SetActive(true);
            lineup.isOn=true;
            Tabs();
            Select(0);
        }

        private void Close() { panel.SetActive(false); }
        private void Save()
        {
            swapping=false;
            Rename(playerName.text);
            team.Save();
            if (lobby) lobby.RefreshTeam();
            if(scoreboard) scoreboard.ShowLineup(team);
            Array.Clear(allocated,0,allocated.Length);
            Refresh();
            status.text="라인업이 저장됐습니다.";
        }
        private void Rename(string input)
        {
            if(team==null) return;
            var name=PlayerProfile.NormalizeDemoName(input);
            if(name.Length>0) Player.name=name;
            playerName.SetTextWithoutNotify(Player.name);
            Refresh();
            status.text=name.Length==0 ? "이름을 입력해 주세요." : "저장해야 변경 사항이 적용됩니다.";
        }
        private void Tabs()
        {
            swapping=false;
            diamond.SetActive(lineup.isOn);
            bool summary=squad.isOn;
            details.SetActive(growth.isOn || records.isOn);
            bench.SetActive(!summary);
            battingOrder.SetActive(!summary);
            up.gameObject.SetActive(!summary);
            down.gameObject.SetActive(!summary);
            overview.gameObject.SetActive(summary);
            growthPanel.SetActive(growth.isOn);
            recordsPanel.SetActive(records.isOn);
            if(team!=null) Refresh();
        }
        private int Slot(int pos)
        {
            for(int i=0;i<10;i++) if(team.players[i].position==pos) return i;
            throw new InvalidOperationException("Missing position "+pos);
        }
        private void SwapAllocation(int a,int b)
        {
            for(int k=0;k<4;k++)
                (allocated[a,k],allocated[b,k])=(allocated[b,k],allocated[a,k]);
        }
        private void Pick(int i)
        {
            if(swapping && index!=i)
            {
                if(!team.Exchange(index,i)) return;
                if(index>=10 || i>=10)
                {
                    SwapAllocation(index,i);
                    i=Math.Min(index,i);
                }
                else i=index;
            }
            Select(i);
        }
        private void Select(int i)
        {
            index=i;
            swapping=false;
            Refresh();
        }
        private void Move(int delta)
        {
            int to=index+delta;
            if(index==9 || to<0 || to>=9) return;
            var players=team.players;
            (players[index],players[to])=(players[to],players[index]);
            SwapAllocation(index,to);
            Select(to);
        }
        private void Spend(int k,int amount)
        {
            if(amount>0 && (Player.points<=0 || Player.stats[k]>=80)) return;
            if(amount<0 && allocated[index,k]<=0) return;
            Player.stats[k]+=amount;
            Player.points-=amount;
            allocated[index,k]+=amount;
            Refresh();
        }
        private void Tint(Button b,int i)
        {
            bool valid=TeamLineup.CanSwap(index,i);
            b.interactable=!swapping || valid || index==i;
            b.targetGraphic.color=index==i ? selected : swapping && valid ? new Color32(155,236,213,255) : normal;
        }
        private void Refresh()
        {
            if (squad.isOn) overview.Render(team,index,rules);
            if (representativeLabel) representativeLabel.text = Player.representative ? "대표 선수" : "대표로 지정";
            for(int i=0;i<rows.Length;i++){
                var row=rows[i];
                var member=team.players[i];
                row.name.text=member.name;
                row.position.text=i<10 ? TeamLineup.Positions[member.position] : i<12 ? "타자" : "투수";
                row.level.text="Lv. "+member.level;
                Tint(row.button,i);
                row.stripe.color=member.representative ? accent : Color.clear;
            }
            for(int k=0;k<10;k++){
                int slot=Slot(k);
                fieldNames[k].text=team.players[slot].name;
                Tint(field[k],slot);
            }
            bool pitcher=TeamLineup.Pitcher(index);
            var p=Player;
            Portraits.Set(selectedPortrait,pitcher,Portraits.Red);
            Portraits.Set(detailsPortrait,pitcher,Portraits.Red);
            playerName.SetTextWithoutNotify(p.name);
            role.text=index>=10 ? (pitcher ? "후보 투수" : "후보 타자") : pitcher ? "선발 투수" : $"{index+1}번 타자   /   {TeamLineup.Positions[p.position]}";
            up.interactable=!swapping && index>0 && index<9;
            down.interactable=!swapping && index<8;
            exchangeLabel.text=swapping ? "교체 취소" : "선수 교체";
            status.text=squad.isOn ? "항목을 눌러 정렬하세요. 경기 타순은 바뀌지 않습니다." : swapping ? $"{p.name}  /  교체할 {(pitcher ? "투수" : "타자")}를 선택하세요." :
                lineup.isOn ? "이름 변경은 선수 성장에서 선수 이름을 눌러 주세요." : "이름을 눌러 수정한 뒤 저장하세요. (최대 8자)";
            balance.text=$"보유 포인트   {p.points} P";
            bool max=p.points+p.Invested>=rules.maxPoints;
            progress.text=max ? $"Lv. {p.level}    MAX" : $"Lv. {p.level}    EXP   {p.xp} / {rules.xpPerLevel}";
            experience.fillAmount=max ? 1 : (float)p.xp/rules.xpPerLevel;
            for(int i=0;i<4;i++){
                int n=p.stats[i], tier=LineupPlayer.Tier(n);
                var stat=stats[i];
                stat.title.text=(pitcher ? TeamLineup.Pitching : TeamLineup.Hitting)[i];
                stat.value.text=n.ToString();
                stat.bar.fillAmount=n/80f;
                stat.tier.text=tier==0 ? "기본" : "보너스 "+tier;
                stat.add.interactable=p.points>0 && n<80;
                stat.minus.interactable=allocated[index,i]>0;
            }
            string[] titles=pitcher ? new[]{"상대 타자","투구 이닝","탈삼진","피안타","피홈런","볼넷"} :
                new[]{"타석","타수","안타","홈런","볼넷","타율"};
            string[] values=pitcher ? new[]{p.appearances.ToString(),$"{p.outs/3}.{p.outs%3}",p.strikeouts.ToString(),p.hits.ToString(),p.homers.ToString(),p.walks.ToString()} :
                new[]{p.appearances.ToString(),p.atBats.ToString(),p.hits.ToString(),p.homers.ToString(),p.walks.ToString(),p.atBats==0 ? "-" : ((float)p.hits/p.atBats).ToString("0.000")};
            for(int i=0;i<metrics.Length;i++){
                metrics[i].title.text=titles[i];
                metrics[i].value.text=values[i];
            }
        }
    }
}
