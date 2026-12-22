using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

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
        public Button[] field;
        public Text[] fieldNames;
        public GameObject diamond, details;
        public Toggle lineup, squad;
        public SquadOverview overview;
        public GameObject bench, battingOrder;
        public Text lineupLabel;
        private bool swapping, fieldSwap;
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
        private Button resetStats;
        private string saved;
        private GameObject dialog;
        private int statusVersion;

        private RectTransform Box(string title, Transform parent, Vector2 size, Vector2 offset, Color color)
        {
            var rect = (RectTransform)new GameObject(title,typeof(RectTransform),typeof(Image)).transform;
            rect.SetParent(parent,false);
            rect.sizeDelta=size;
            rect.anchoredPosition=offset;
            rect.GetComponent<Image>().color=color;
            return rect;
        }

        private void Caption(RectTransform parent,string value,Vector2 offset,Vector2 size,Color color,bool button=false)
        {
            var label=Instantiate(balance,parent,false);
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=label.rectTransform.pivot=new Vector2(.5f,.5f);
            label.alignment=TextAnchor.MiddleCenter;
            label.rectTransform.anchoredPosition=offset;
            label.rectTransform.sizeDelta=size;
            label.text=value;
            label.color=color;
            label.fontSize=26;
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=16;
            label.resizeTextMaxSize=26;
            if(button) StyleButtonLabel(label);
            label.raycastTarget=false;
        }

        private void StyleButtonLabel(Text label)
        {
            if (representativeLabel) label.font=representativeLabel.font;
            label.fontStyle=FontStyle.Normal;
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=17;
            label.fontSize=label.resizeTextMaxSize=36;
        }

        private void Prompt(string question, params (string title,Action action)[] choices)
            => ShowDialog(question,null,choices);

        private void ShowDialog(string question, Action<RectTransform> compare, params (string title,Action action)[] choices)
        {
            if(dialog) return;
            var shade=Box("LineupDialog",panel.transform,Vector2.zero,Vector2.zero,new Color(0,0,0,0f));
            dialog=shade.gameObject;
            shade.anchorMin=Vector2.zero;
            shade.anchorMax=Vector2.one;
            var navy=new Color32(12,28,51,255);
            var card=Box("Card",shade,compare == null ? new Vector2(680,260) : new Vector2(800,584),Vector2.zero,navy);
            if(compare != null)
            {
                card.gameObject.AddComponent<LineupFit>();
                compare(card);
            }
            Caption(card,question,new Vector2(0,compare == null ? 49 : 242),compare == null ? new Vector2(640,116) : new Vector2(740,64),Color.white);
            for(int i=0;i<choices.Length;i++)
            {
                var choice=choices[i];
                var rect=Box(choice.title,card,new Vector2(186,72),
                    new Vector2((i-(choices.Length-1)*.5f)*206,compare == null ? -61 : -225),
                    i==0 ? new Color32(255,199,60,255) : new Color32(47,75,111,255));
                Caption(rect,choice.title,Vector2.zero,rect.sizeDelta,i==0 ? (Color)navy : Color.white,button:true);
                var button=rect.gameObject.AddComponent<Button>();
                button.targetGraphic=rect.GetComponent<Image>();
                button.onClick.AddListener(()=>{
                    dialog.SetActive(false);
                    if(Application.isPlaying) Destroy(dialog);
                    else DestroyImmediate(dialog);
                    dialog=null;
                    choice.action?.Invoke();
                });
            }
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        private void BindStep(Button button,int k,int amount)
        {
            button.onClick.AddListener(()=>Spend(k,amount));
            var trigger=button.gameObject.AddComponent<EventTrigger>();
            var down=new EventTrigger.Entry { eventID=EventTriggerType.PointerDown };
            down.callback.AddListener(data=>{
                if(data is PointerEventData p && p.button==PointerEventData.InputButton.Left && button.IsInteractable())
                    StartCoroutine(Repeat(button,p,k,amount));
            });
            trigger.triggers.Add(down);
        }

        private System.Collections.IEnumerator Repeat(Button button,PointerEventData pointer,int k,int amount)
        {
            var target=Player;
            yield return new WaitForSecondsRealtime(.4f);
            while(!dialog && target==Player && button.isActiveAndEnabled && button.IsInteractable()
                && pointer.pointerPress==button.gameObject && pointer.hovered.Contains(button.gameObject))
            {
                pointer.eligibleForClick=false;
                Spend(k,amount);
                yield return new WaitForSecondsRealtime(.09f);
            }
        }

        private void BindReset()
        {
            var area = balance.rectTransform;
            var button = new GameObject("ResetStats",typeof(RectTransform),typeof(Image),typeof(Button));
            var rect = (RectTransform)button.transform;
            rect.SetParent(area.parent,false);
            rect.anchorMin = area.anchorMin;
            rect.anchorMax = area.anchorMax;
            rect.anchoredPosition = area.anchoredPosition + new Vector2(107,0);
            rect.sizeDelta = new Vector2(128,56);
            resetStats = button.GetComponent<Button>();
            resetStats.targetGraphic = button.GetComponent<Image>();
            resetStats.targetGraphic.color = new Color32(50,83,128,255);
            var label = Instantiate(balance,rect,false);
            label.rectTransform.anchoredPosition = Vector2.zero;
            label.rectTransform.sizeDelta = rect.sizeDelta;
            label.text = "초기화";
            label.color = Color.white;
            StyleButtonLabel(label);
            label.raycastTarget = false;
            area.anchoredPosition -= new Vector2(70,0);
            area.sizeDelta = new Vector2(200,65);
            balance.fontSize = 24;
            resetStats.onClick.AddListener(() => Prompt(
                $"{Player.name} 선수의 능력치를 초기화할까요?\n{Player.Invested}P가 반환됩니다. 레벨과 기록은 유지됩니다.",
                ("YES", Refund), ("NO", null)));
        }

        private void Refund()
        {
            Player.RefundStats();
            for(int k=0;k<4;k++) allocated[index,k]=0;
            Refresh();
            status.text="포인트를 다시 배분하세요. 저장하지 않고 닫으면 취소됩니다.";
        }

        private void Awake()
        {
            BindReset();
            open.onClick.AddListener(Open);
            if (representative) representative.onClick.AddListener(()=>{
                foreach (var p in team.players) p.representative = p == Player;
                Refresh();
            });
            close.onClick.AddListener(Close);
            save.onClick.AddListener(Save);
            overview.Bind(Select,()=>growth.isOn=true);
            squad.onValueChanged.AddListener(_=>Tabs());
            lineup.onValueChanged.AddListener(_=>Tabs());
            playerName.characterLimit=PlayerProfile.PlayerNameLimit;
            playerName.onEndEdit.AddListener(Rename);
            for(int i=0;i<rows.Length;i++){
                int k=i;
                rows[i].button.onClick.AddListener(()=>Pick(k));
            }
            for(int i=0;i<field.Length;i++){
                int k=i;
                field[i].onClick.AddListener(()=>Pick(Slot(k),true));
            }
            for(int i=0;i<stats.Length;i++){
                int k=i;
                BindStep(stats[k].add,k,1);
                BindStep(stats[k].minus,k,-1);
            }
            growth.onValueChanged.AddListener(_=>Tabs());
            records.onValueChanged.AddListener(_=>Tabs());
            SetPanelVisible(false);
        }

        private void SetPanelVisible(bool visible)
        {
            panel.SetActive(visible);
            if(lobby && lobby.hero) lobby.hero.forceRenderingOff=visible;
        }

        private void Open()
        {
            team = TeamLineup.Load();
            saved=JsonUtility.ToJson(team);
            Array.Clear(allocated,0,allocated.Length);
            SetPanelVisible(true);
            lineup.isOn=true;
            Tabs();
            Select(0);
        }

        private void Close()
        {
            if (saved==JsonUtility.ToJson(team)) { SetPanelVisible(false); return; }
            Prompt("변경한 라인업을 저장할까요?",
                ("저장",()=>{Save(); SetPanelVisible(false);}),
                ("저장 안 함",()=>panel.SetActive(false)), ("취소",null));
        }
        private async void Save()
        {
            swapping=false;
            if(playerName.text!=displayedInput && !TryRename(playerName.text)) return;
            team.Save();
            saved=JsonUtility.ToJson(team);
            if (lobby) lobby.RefreshTeam();
            if(scoreboard) scoreboard.ShowLineup(team);
            Array.Clear(allocated,0,allocated.Length);
            Refresh();
            status.text="이 기기에 저장했습니다.";
            if(!AccountSave.Pending) return;
            int version=statusVersion;
            status.text="기기 저장 완료 · 서버에 저장 중…";
            bool uploaded=await AccountSave.Flush();
            if(!this || version!=statusVersion || !panel.activeInHierarchy) return;
            status.text=uploaded && !AccountSave.Pending ? "서버에 저장했습니다." :
                "기기에만 저장됐습니다. 연결 후 다시 저장하세요.";
        }
        private string displayedInput;
        private void Rename(string input) => TryRename(input);
        private bool TryRename(string input)
        {
            if(team==null) return false;
            if(input==displayedInput) return true;
            var name=PlayerProfile.PlayerName(input);
            if(name.Length>0) Player.name=name;
            Refresh();
            status.text=name.Length==0 ? "사용할 수 없는 이름입니다. 다른 이름을 입력하세요." :
                "저장해야 변경 사항이 적용됩니다.";
            return name.Length>0;
        }
        private void Tabs()
        {
            swapping=false;
            diamond.SetActive(lineup.isOn);
            bool summary=squad.isOn;
            details.SetActive(growth.isOn || records.isOn);
            bench.SetActive(!summary);
            battingOrder.SetActive(!summary);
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
        private void Pick(int i, bool fromField=false)
        {
            if(dialog) return;
            if(!lineup.isOn || (swapping && index==i)) { Select(i); return; }
            if(!swapping)
            {
                index=i;
                fieldSwap=fromField;
                swapping=true;
                Refresh();
                return;
            }
            int first=index;
            if(!TeamLineup.CanSwap(first,i)) return;
            bool reserve=first>=10 || i>=10;
            bool order=!reserve && !fieldSwap;
            string kind=reserve ? "선수" : order ? "타순" : "수비 위치";
            ShowDialog(order ? "타순을 교체하시겠습니까?" : $"{kind}를 교체하시겠습니까?",
                card=>Compare(card,first,i),
                ("교체",()=>{
                    if(order)
                        (team.players[first],team.players[i])=(team.players[i],team.players[first]);
                    else if(!team.Exchange(first,i)) return;
                    if(order || reserve) SwapAllocation(first,i);
                    Select(reserve ? Math.Min(first,i) : order ? i : first);
                    status.text=$"{kind} 교체 완료 · 저장하면 적용됩니다.";
                }), ("취소",()=>Select(first)));
        }

        private void Compare(RectTransform card,int first,int second)
        {
            var left=team.players[first];
            var right=team.players[second];
            var titles=TeamLineup.Pitcher(first) ? TeamLineup.Pitching : TeamLineup.Hitting;
            Color gold=new Color32(255,199,60,255);
            Color muted=new Color32(185,205,229,255);
            void Cell(string text,float x,float y,Color color,float width=230)
                => Caption(card,text,new Vector2(x,y),new Vector2(width,46),color);
            void Header(int slot,float x)
            {
                var member=team.players[slot];
                string label=slot>=10 ? (TeamLineup.Pitcher(slot) ? "후보 투수" : "후보 타자") :
                    slot==9 ? "선발 투수" : $"{slot+1}번 · {TeamLineup.Positions[member.position]}";
                Cell(member.name,x,175,Color.white,280);
                Cell($"{label}   Lv.{member.level}",x,130,muted,280);
            }
            Header(first,-226);
            Header(second,226);
            Cell("VS",0,155,gold);
            for(int k=0;k<4;k++)
            {
                float y=68-k*60;
                Box("StatRow",card,new Vector2(744,54),new Vector2(0,y),new Color32(25,48,79,255));
                int a=left.stats[k], b=right.stats[k];
                Cell(a.ToString(),-226,y,a>b ? gold : Color.white);
                Cell(titles[k],0,y,muted);
                Cell(b.ToString(),226,y,b>a ? gold : Color.white);
            }
        }

        private void Select(int i)
        {
            index=i;
            swapping=false;
            Refresh();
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
            b.targetGraphic.color=index==i && (swapping || !lineup.isOn) ? selected : swapping && valid ? new Color32(155,236,213,255) : normal;
        }
        private void Refresh()
        {
            statusVersion++;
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
            playerName.SetTextWithoutNotify(p.name);
            // Unity can truncate the field for legacy names. Never save that preview as an edit.
            displayedInput=playerName.text;
            role.text=index>=10 ? (pitcher ? "후보 투수" : "후보 타자") : pitcher ? "선발 투수" : $"{index+1}번 타자   /   {TeamLineup.Positions[p.position]}";
            status.text=squad.isOn ? "항목을 눌러 정렬하세요. 경기 타순은 바뀌지 않습니다." :
                swapping ? $"{p.name}  /  교체할 {(pitcher ? "투수" : "타자")}를 선택하세요. 다시 누르면 취소됩니다." :
                lineup.isOn ? "타순표에서 타순을, 수비 배치도에서 수비 위치를 바꿀 두 선수를 선택하세요." :
                "선수 이름은 글자, 숫자, 공백 포함 최대 4자입니다.";
            balance.text=$"보유 {p.points} P";
            resetStats.interactable=p.Invested>0;
            bool max=p.AtGrowthCap(rules);
            progress.text=max ? $"Lv. {p.level}    MAX" : $"Lv. {p.level}    EXP   {p.xp} / {rules.xpPerLevel}";
            float fraction=max ? 1f : Mathf.Clamp01((float)p.xp/rules.xpPerLevel);
            experience.rectTransform.anchorMax=new Vector2(fraction,1f);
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
