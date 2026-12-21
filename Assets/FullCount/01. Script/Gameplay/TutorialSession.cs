using UnityEngine;
using UnityEngine.SceneManagement;

namespace FullCount
{
    public static class TutorialSession
    {
        const string Key = "FullCount.Tutorial.v1";
        internal static GameStateManager Match { get; private set; }
        internal static TutorialView View;
        internal static bool Active => Match != null;
        internal static bool Replaced;
        internal static bool MayReplace => !Active || (View && View.Step == Lesson.Replace);
        internal static bool TeachingSlider => View && View.Step == Lesson.Slider;
        internal static bool First => Active && Match.FirstLessonBatter;
        internal static bool HoldReels => Active && (!View || View.Step <= Lesson.Power);
        internal static bool Miss => View && View.Miss;
        internal static bool AllowSwing() => !View || View.AllowSwing();
        public static bool Seen => PlayerPrefs.GetInt(Key) != 0;

        // Call once from the future new-team confirmation, never from profile edits.
        public static void TeamCreated() { if (!Seen) Begin(); }
        static GameMode previous;
        static float fixedStep;

        public static void Begin()
        {
            if (Active || NetworkGameSession.IsActive || Managers.Loading.IsLoading) return;
            previous = GameModeSelection.Current;
            fixedStep = Time.fixedDeltaTime;
            GameModeSelection.Current = GameMode.Single;
            GameModeSelection.DebugPitcher = null;
            Match = new GameStateManager();
            Match.NewGame(9,9,false,false,true);
            Replaced = false;
            SceneManager.sceneUnloaded += Unload;
            if (!Managers.Loading.TryLoad("GameScene")) Reset();
        }

        internal static TeamLineup Roster()
        {
            var team = TeamLineup.FromJson("");
            team.players[3].stats[1] = 60;
            team.players[13].stats[2] = 60;
            return team;
        }

        internal static void Save(bool skipped)
        {
            PlayerPrefs.SetInt(Key, skipped ? 2 : 1);
            PlayerPrefs.Save();
        }

        static void Unload(Scene scene)
        {
            if (scene.name == "GameScene") Reset();
        }

        static void Reset()
        {
            SceneManager.sceneUnloaded -= Unload;
            View = null;
            Match?.Clear();
            Match = null;
            Replaced = false;
            GameModeSelection.Current = previous;
            Time.timeScale = 1;
            Time.fixedDeltaTime = fixedStep;
        }
    }

    internal enum Lesson
    {
        Welcome=1, Power, Predict, Swing, Perfect, Bat, Gauge, Aim, Fastball, Fork, Slider,
        Replace, Defend, Finish, Skip, Flight, Contact, Homer, FinishBatter, Relief, FreePitch, Intro
    }
}
