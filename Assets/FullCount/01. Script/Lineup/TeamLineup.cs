using System;
using System.Linq;
using UnityEngine;

namespace FullCount
{
    [Serializable]
    public class LineupPlayer
    {
        public string name;
        public int position, number;
        public bool representative;
        public int[] stats = {40,40,40,40};
        public int xp, points, level = 1;
        public int appearances, atBats, hits, homers, walks, strikeouts, outs;
        public int Invested => stats.Sum(n => n - 40);
        public static int Tier(int value) => value >= 80 ? 3 : value >= 60 ? 2 : value >= 45 ? 1 : 0;

        internal int ExperienceTo(LineupPlayer after,GrowthRules rules) =>
            Math.Max(0,(after.level-level)*rules.xpPerLevel+after.xp-xp);

        public void Award(int amount, GrowthRules rules)
        {
            if (Invested + points >= rules.maxPoints) return;
            xp += amount;
            while (xp >= rules.xpPerLevel && Invested + points < rules.maxPoints)
            {
                xp -= rules.xpPerLevel;
                level++;
                points += Math.Min(rules.pointsPerLevel, rules.maxPoints - Invested - points);
            }
            if (Invested + points >= rules.maxPoints) xp = 0;
        }
    }

    [Serializable]
    public class TeamLineup
    {
        public static readonly string[] Positions = {"포수","1루수","2루수","3루수","유격수","좌익수","중견수","우익수","지명타자","투수"};
        public static readonly string[] Hitting = {"컨택","파워","주루","수비"};
        public static readonly string[] Pitching = {"체력","구속","구위","제구"};
        private const string Key = "FullCount.Lineup.v1";
        public LineupPlayer[] players = new LineupPlayer[14];

        [SerializeField] private bool namesAssigned;
        private static readonly string[] DefaultNames = {
            "한도윤","윤태현","박준서","오재민","서지훈","강민혁","김시우",
            "정하준","이건우","최우진","송현준","유승호","배유찬","문태성"
        };

        public static TeamLineup Load() => FromJson(PlayerPrefs.GetString(Key, ""));

        internal static void EnsureLocalRoster()
        {
            if (!string.IsNullOrEmpty(PlayerPrefs.GetString(Key, ""))) return;
            FromJson("").Save();
        }

        public static TeamLineup FromJson(string json)
        {
            var team = string.IsNullOrEmpty(json) ? new TeamLineup() : JsonUtility.FromJson<TeamLineup>(json);
            Array.Resize(ref team.players, 14);
            for (int i = 0; i < team.players.Length; i++)
            {
                var p = team.players[i] ??= new LineupPlayer { position = Pitcher(i) ? 9 : i >= 10 ? 8 : i };
                if (p.number == 0) p.number = i+1;
                if (string.IsNullOrWhiteSpace(p.name) || (!team.namesAssigned && IsPlaceholder(p.name)))
                {
                    int start = Mathf.Clamp(p.number-1,0,DefaultNames.Length-1);
                    for (int n=0;n<DefaultNames.Length;n++)
                    {
                        string candidate=DefaultNames[(start+n)%DefaultNames.Length];
                        if (team.players.Any(other=>other?.name==candidate)) continue;
                        p.name=candidate;
                        break;
                    }
                }
            }
            team.namesAssigned=true;
            if (!team.players.Any(p=>p.representative)) team.players[0].representative = true;
            return team;
        }

        private static bool IsPlaceholder(string name)
        {
            if (name=="선발투수" || name=="투수 02" || name=="투수 03") return true;
            for(int i=1;i<=12;i++) if(i!=10 && name==$"선수 {i:00}") return true;
            return false;
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static bool Pitcher(int slot) => slot == 9 || slot >= 12;

        public static bool CanSwap(int a, int b) =>
            a >= 0 && b >= 0 && a < 14 && b < 14 && a != b &&
            (a < 10 || b < 10) && Pitcher(a) == Pitcher(b);

        // Field swaps preserve batting order. A reserve inherits the starter's slot.
        public bool Exchange(int a, int b)
        {
            if (!CanSwap(a,b)) return false;
            if (a < 10 && b < 10)
            {
                (players[a].position,players[b].position) = (players[b].position,players[a].position);
                return true;
            }
            int starter = Math.Min(a,b), reserve = Math.Max(a,b);
            players[reserve].position = players[starter].position;
            (players[a],players[b]) = (players[b],players[a]);
            return true;
        }

        public void Record(GameState before, GameState after, PlayResult result, GrowthRules rules, int playerIndex = -1)
        {
            if (after.CompletedBatters == before.CompletedBatters) return;
            var p = players[playerIndex >= 0 ? playerIndex : before.IsTop ? 9 : before.HomeCompletedBatters % 9];
            p.appearances++;
            bool hit = result == PlayResult.Single || result == PlayResult.Double ||
                       result == PlayResult.Triple || result == PlayResult.HomeRun;
            if (hit) p.hits++;
            if (result == PlayResult.HomeRun) p.homers++;
            if (result == PlayResult.Walk) p.walks++;
            if (result == PlayResult.Strikeout) p.strikeouts++;
            int gain;
            if (before.IsTop)
            {
                int outs = after.HomePitchingOuts - before.HomePitchingOuts;
                p.outs += outs;
                gain = outs * rules.pitchingOutXp + (result == PlayResult.Strikeout ? rules.strikeoutXp : 0);
            }
            else
            {
                p.atBats += after.HomeAtBats - before.HomeAtBats;
                gain = rules.appearanceXp + (hit ? rules.hitXp : 0) +
                    (result == PlayResult.HomeRun ? rules.homerXp : 0) +
                    (result == PlayResult.Walk ? rules.walkXp : 0);
            }
            p.Award(gain, rules);
        }
    }
}
