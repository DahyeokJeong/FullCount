using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed class SquadOverview : MonoBehaviour
    {
        [Serializable] public class Entry
        {
            public Button button;
            public Text[] cells;
        }

        [Serializable] public class Table
        {
            public Button[] headers;
            public Entry[] rows;
            private int[] order;
            private int column;
            private bool descending;

            public void Bind(bool pitchers,Action<int> pick,Action refresh)
            {
                order=pitchers ? new[]{9,12,13} : new[]{0,1,2,3,4,5,6,7,8,10,11};
                for(int i=0;i<headers.Length;i++)
                {
                    int key=i;
                    headers[i].onClick.AddListener(()=>{
                        descending=column==key ? !descending : key>=2;
                        column=key;
                        refresh();
                    });
                }
                for(int i=0;i<rows.Length;i++)
                {
                    int row=i;
                    rows[i].button.onClick.AddListener(()=>pick(order[row]));
                }
            }

            int Value(LineupPlayer p) => column==2 ? p.level : column==7 ? p.points : p.stats[column-3];

            public void Draw(LineupPlayer[] players,int active)
            {
                Array.Sort(order,(i,j)=>{
                    var a=players[i]; var b=players[j];
                    int result=column==0 ? i.CompareTo(j) : column==1 ?
                        string.CompareOrdinal(a.name,b.name) : Value(a).CompareTo(Value(b));
                    return result==0 ? i.CompareTo(j) : descending ? -result : result;
                });
                for(int i=0;i<headers.Length;i++)
                {
                    headers[i].targetGraphic.color=i==column ? new Color32(204,75,9,255) : new Color32(37,64,89,255);
                    var label=headers[i].GetComponentInChildren<Text>(true);
                    label.text=label.text.TrimEnd('↑','↓')+(i==column ? descending ? "↓" : "↑" : "");
                }
                for(int i=0;i<rows.Length;i++)
                {
                    var row=rows[i];
                    int slot=order[i];
                    var p=players[slot];
                    row.button.targetGraphic.color=slot==active ? new Color32(255,193,81,255) :
                        slot>=10 ? new Color32(213,230,243,255) : new Color32(255,250,239,255);
                    var cells=row.cells;
                    cells[0].text=slot>=10 ? "후보" : slot==9 ? "선발" : $"{slot+1}번";
                    cells[1].text=p.name;
                    cells[2].text=p.level.ToString();
                    for(int j=0;j<4;j++)
                    {
                        cells[j+3].text=p.stats[j].ToString();
                        cells[j+3].color=TierColors[LineupPlayer.Tier(p.stats[j])];
                    }
                    cells[7].text=p.points.ToString();
                }
            }
        }

        static readonly Color32[] TierColors={
            new Color32(19,42,67,255),new Color32(0,103,86,255),
            new Color32(29,66,179,255),new Color32(174,44,17,255)
        };
        public Table hitters, pitchers;
        public Text playerName, role, points, progress;
        public Text[] attributeNames, amounts;
        public Image[] bars;
        public Button train;
        public Image portrait;
        TeamLineup team;
        int index;
        GrowthRules rules;

        public void Bind(Action<int> pick,Action openGrowth)
        {
            hitters.Bind(false,pick,Refresh);
            pitchers.Bind(true,pick,Refresh);
            train.onClick.AddListener(()=>openGrowth());
        }

        public void Render(TeamLineup roster,int selected,GrowthRules config)
        {
            team=roster;
            index=selected;
            rules=config;
            Refresh();
        }

        void Refresh()
        {
            hitters.Draw(team.players,index);
            pitchers.Draw(team.players,index);
            var p=team.players[index];
            bool pitcher=TeamLineup.Pitcher(index);
            Portraits.Set(portrait,pitcher,Portraits.Red);
            playerName.text=$"#{p.number:00}   {p.name}";
            role.text=index>=10 ? pitcher ? "후보 투수" : "후보 타자" :
                pitcher ? "선발 투수" : $"{index+1}번   /   {TeamLineup.Positions[p.position]}";
            points.text=$"보유 포인트   {p.points} P";
            progress.text=$"Lv. {p.level}     "+(p.points+p.Invested>=rules.maxPoints ? "MAX" : $"EXP   {p.xp} / {rules.xpPerLevel}");
            for(int i=0;i<4;i++)
            {
                attributeNames[i].text=(pitcher ? TeamLineup.Pitching : TeamLineup.Hitting)[i];
                amounts[i].text=p.stats[i].ToString();
                bars[i].fillAmount=p.stats[i]/80f;
            }
        }
    }
}
