#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace FullCount
{
    // In-memory matches only. No scene changes, PlayerPrefs writes or network sessions.
    public static class MatchRulesAudit
    {
        static void Require(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException(message);
        }

        static int Mask(GameState s) => (s.FirstBase ? 1 : 0) | (s.SecondBase ? 2 : 0) | (s.ThirdBase ? 4 : 0);
        static int Count(int mask) => (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1);
        static GameState Setup(int mask, int outs, bool top = true) => new GameState
        {
            IsTop = top, Outs = outs, FirstBase = (mask & 1) != 0, SecondBase = (mask & 2) != 0, ThirdBase = (mask & 4) != 0,
            firstSlot = (byte)(mask & 1), secondSlot = (byte)(mask & 2), thirdSlot = (byte)((mask & 4) != 0 ? 3 : 0),
            CompletedBatters = 8, AwayCompletedBatters = 4, HomeCompletedBatters = 4
        };

        [MenuItem("Full Count/Tests/Match rules")]
        public static void Run()
        {
            int cases = 0;
            var results = new[] { PlayResult.Ball, PlayResult.Strike, PlayResult.Foul, PlayResult.Out,
                PlayResult.Single, PlayResult.Double, PlayResult.Triple, PlayResult.HomeRun,
                PlayResult.DoublePlay, PlayResult.RunnerAdvance, PlayResult.SacrificeFly, PlayResult.RunnersHold };
            foreach (bool top in new[] {true,false})
            for (int mask = 0; mask < 8; mask++)
            for (int outs = 0; outs < 3; outs++)
            for (int balls = 0; balls < 4; balls++)
            for (int strikes = 0; strikes < 3; strikes++)
            {
                var s = Setup(mask, outs, top);
                s.Balls = balls;
                s.Strikes = strikes;
                foreach (var f in new[] { FielderPosition.Shortstop, FielderPosition.SecondBase, FielderPosition.ThirdBase, FielderPosition.Outfield })
                {
                    int runner = BaseballRules.DoublePlayRunner(s, f);
                    bool eligible = outs < 2 && (f == FielderPosition.ThirdBase ? s.SecondBase :
                        f != FielderPosition.Outfield && (s.FirstBase || s.SecondBase));
                    Require((runner != 0) == eligible && (runner == 0 || (runner == 1 ? s.FirstBase : s.SecondBase)), "Double play eligibility");
                }
                foreach (var result in results)
                {
                    if (result == PlayResult.DoublePlay || result == PlayResult.RunnerAdvance)
                    {
                        if (outs == 2) continue;
                        for (int runner = 1; runner <= 2; runner++)
                            if ((mask & (1 << (runner - 1))) != 0) { Check(s, result, runner, 0); cases++; }
                        continue;
                    }
                    if ((result == PlayResult.SacrificeFly || result == PlayResult.RunnersHold) && (outs == 2 || mask < 2)) continue;
                    int variants = result == PlayResult.Single ? 8 : result == PlayResult.Double ? 2 : 1;
                    for (int i = 0; i < variants; i++)
                    {
                        Check(s, result, 0, (byte)(variants == 2 ? i * 2 : i));
                        cases++;
                    }
                }
            }
            Debug.Log($"RULE matrix {cases} PASS");
            Endings();
            Substitutions();
            Boundaries();
            Debug.Log("RULE PASS");
        }

        static void Check(GameState s, PlayResult raw, int runner, byte extra)
        {
            int mask = Mask(s);
            var t = BaseballRules.Apply(s, raw, out var actual, runner, extra);
            var expected = raw == PlayResult.Ball && s.Balls == 3 ? PlayResult.Walk :
                raw == PlayResult.Strike && s.Strikes == 2 ? PlayResult.Strikeout : raw;
            bool complete = expected != PlayResult.Ball && expected != PlayResult.Strike && expected != PlayResult.Foul;
            int bases = expected == PlayResult.Single ? 1 : expected == PlayResult.Double ? 2 :
                expected == PlayResult.Triple ? 3 : expected == PlayResult.HomeRun ? 4 : 0;
            int addedOuts = !complete || bases > 0 || expected == PlayResult.Walk ? 0 : expected == PlayResult.DoublePlay ? 2 : 1;
            bool change = s.Outs + addedOuts == 3;
            int[] ids = { 5, s.firstSlot, s.secondSlot, s.thirdSlot };
            int runs = 0;
            if (bases > 0)
            {
                int limit = 5;
                for (int origin = 3; origin >= 0; origin--)
                {
                    if (ids[origin] == 0) continue;
                    int dest = origin + bases + ((extra >> origin) & 1);
                    dest = Math.Min(dest, limit - 1);
                    if (dest >= 4) runs++;
                    else { ids[dest] = ids[origin]; limit = dest; }
                    ids[origin] = 0;
                }
            }
            else if (expected == PlayResult.Walk)
            {
                int forced = 5;
                for (int i = 1; i <= 3 && forced != 0; i++) (ids[i], forced) = (forced, ids[i]);
                runs = forced == 0 ? 0 : 1;
            }
            else if (expected == PlayResult.DoublePlay) ids[runner] = 0;
            else if (expected == PlayResult.RunnerAdvance || expected == PlayResult.SacrificeFly)
            {
                runs = s.ThirdBase ? 1 : 0;
                ids[3] = ids[2]; ids[2] = ids[1]; ids[1] = 0;
            }
            int occupied = (ids[1] > 0 ? 1 : 0) | (ids[2] > 0 ? 2 : 0) | (ids[3] > 0 ? 4 : 0);
            if (change) Array.Clear(ids, 1, 3);
            bool valid = actual == expected && t.LastResult == actual && !t.IsFinished &&
                t.CompletedPlays == 1 && t.CompletedBatters == 8 + (complete ? 1 : 0) &&
                t.HomeCompletedBatters == 4 + (!s.IsTop && complete ? 1 : 0) &&
                t.AwayCompletedBatters == 4 + (s.IsTop && complete ? 1 : 0) &&
                t.Balls == (complete ? 0 : s.Balls + (raw == PlayResult.Ball ? 1 : 0)) &&
                t.Strikes == (complete ? 0 : Math.Min(2, s.Strikes + (raw == PlayResult.Ball ? 0 : 1))) &&
                t.Outs == (s.Outs + addedOuts) % 3 && t.IsTop == (s.IsTop != change) &&
                t.Inning == (change && !s.IsTop ? 2 : 1) && t.HalfInningRunnerBases == (change ? occupied : 0) &&
                t.HomePitchingOuts == (s.IsTop ? addedOuts : 0) && t.AwayPitchingOuts == (s.IsTop ? 0 : addedOuts) &&
                t.HomeScore == (s.IsTop ? 0 : runs) && t.AwayScore == (s.IsTop ? runs : 0) &&
                t.RunsInInning(1,s.IsTop) == runs && t.HomeHits + t.AwayHits == (bases > 0 ? 1 : 0) &&
                Mask(t) == (change ? 0 : occupied) && t.firstSlot == ids[1] && t.secondSlot == ids[2] && t.thirdSlot == ids[3] &&
                Count(mask) + (complete ? 1 : 0) == Count(occupied) + runs + addedOuts && Mask(s) == mask && s.CompletedPlays == 0;
            if (!valid) throw new InvalidOperationException($"{raw} mask={mask} outs={s.Outs} B{s.Balls} S{s.Strikes} runner={runner} extra={extra}");
        }

        static void Endings()
        {
            foreach (bool extras in new[] {false,true})
            {
                var g = new GameStateManager();
                g.NewGame(7,9,extras,extras);
                int events = 0;
                g.MatchCompleted += (_, state) => events++;
                int plays = extras ? 30 : 18;
                for (int i = 0; i < plays; i++)
                {
                    var id = g.BeginPlay();
                    Require(g.TryApplyResult(id, PlayResult.Out, out _) &&
                        !g.TryApplyResult(id, PlayResult.Out, out _), "Duplicate play");
                    Require(g.State.IsFinished == (i == plays - 1), "Premature finish");
                }
                var profile = new MatchProfileStats().WithResult(g.State, true, 0);
                Require(profile.games == 1 && profile.wins == 0 && profile.pitchingOuts == plays / 2 &&
                    profile.Era == 0, "Scoreless game pitching record");
                Require(events == 1 && g.BeginPlay() == Guid.Empty && g.State.Inning == (extras ? 11 : 9), "Draw");
            }
            var s = Setup(7,2);
            s.Inning = 9;
            s.HomeScore = 1;
            Require(BaseballRules.Apply(s,PlayResult.Out,out _).IsFinished, "Skip bottom");
            s.IsTop = false;
            s.HomeScore = 0;
            s.Balls = 3;
            foreach (var r in new[] {PlayResult.Ball, PlayResult.Single, PlayResult.Double, PlayResult.Triple, PlayResult.HomeRun})
            {
                var t = BaseballRules.Apply(s,r,out _);
                int runs = r == PlayResult.HomeRun ? 4 : 1;
                Require(t.IsFinished && t.HomeScore == runs && t.RunsInInning(9,false) == runs, "Walk-off " + r);
            }
            s.Outs = 1;
            Require(BaseballRules.Apply(s, PlayResult.SacrificeFly,out _).IsFinished, "Walk-off fly");
            Require(!BaseballRules.Apply(s, PlayResult.RunnersHold,out _).IsFinished, "Failed fly");
            Debug.Log("RULE endings PASS");
        }

        static void Substitutions()
        {
            var roster = TeamLineup.FromJson("");
            var field = TeamLineup.FromJson("");
            var rules = GrowthRules.Current;
            var before = Setup(0,0,false);
            before.HomeCompletedBatters = 8;
            int position = field.players[8].position;
            Require(field.Exchange(8,10) && field.players[8].position == position &&
                field.players[8].name == roster.players[10].name && !field.Exchange(8,12), "Pinch hitter");
            var after = BaseballRules.Apply(before, PlayResult.Single, out var hit);
            roster.Record(before, after, hit, rules, 10);
            Require(after.firstSlot == 9 && after.HomeCompletedBatters % 9 == 0 && roster.players[10].hits == 1 &&
                roster.players[8].appearances == 0, "Batting order wrap");
            Require(field.Exchange(8,11) && field.players[after.firstSlot-1].name == roster.players[11].name, "Pinch runner");
            Require(field.Exchange(9,12), "Pitching change");
            before = Setup(1,1);
            after = BaseballRules.Apply(before, PlayResult.DoublePlay, out var dp, 1);
            roster.Record(before, after, dp, rules, 12);
            Require(roster.players[12].outs == 2 && roster.players[9].outs == 0 && !after.IsTop, "Relief outs");
            Debug.Log("RULE substitutions PASS");
        }

        static void Boundaries()
        {
            var recovered = BaseballRules.RecoverCompletedHalfInning(Setup(7,3));
            bool clear = Mask(recovered) == 0 && recovered.firstSlot + recovered.secondSlot + recovered.thirdSlot == 0;
            bool rejected = false;
            try { BaseballRules.Apply(Setup(4,2,false), PlayResult.SacrificeFly, out _); }
            catch (ArgumentException) { rejected = true; }
            Require(clear && rejected, $"Recovery cleared={clear}, two-out sacrifice rejected={rejected}");
        }
    }
}
#endif
