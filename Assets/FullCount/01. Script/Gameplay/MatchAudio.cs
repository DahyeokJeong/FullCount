using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FullCount
{
    internal sealed class MatchAudio : MonoBehaviour
    {
        const string Root = "MatchAudio/";
        static MatchAudio current;
        SfxManager voices;
        AudioSource crowd;
        PlayerController player;
        PinballBall ball;
        AudioClip click, pitch, swing, batHit, rebound, stop, cheer, mitt;
        float nextBounce;
        int clickFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        // Enter Play Mode can retain the open scene without a sceneLoaded notification.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BindInitialScene() => Install(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        static void Install(Scene scene, LoadSceneMode mode)
        {
            if (!scene.isLoaded || (current && current.gameObject.scene == scene)) return;
            if (scene.name != "TitleScene" && scene.name != "LobbyScene" && scene.name != "RoomScene" &&
                scene.name != "GameScene" && scene.name != "TestScene") return;
            var owner = new GameObject("FullCount_Audio");
            SceneManager.MoveGameObjectToScene(owner, scene);
            current = owner.AddComponent<MatchAudio>();
            current.Bind(scene);
        }

        static AudioClip Load(string name) => Resources.Load<AudioClip>(Root + name);

        void Bind(Scene scene)
        {
            voices = gameObject.AddComponent<SfxManager>();
            click = Load("Click");
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var button in root.GetComponentsInChildren<Button>(true))
                {
                    if (button.GetComponent<PitchButtonInput>() || button.GetComponent<PitchAimButton>() ||
                        button.name == "SwingBTN" || button.name == "Fork_BTN") continue;
                    button.onClick.AddListener(Click);
                }
                if (!player) player = root.GetComponentInChildren<PlayerController>(true);
            }
            if (scene.name == "TitleScene" || scene.name == "LobbyScene")
            {
                var menu = FindFirstObjectByType<LobbyMenuController>(FindObjectsInactive.Include);
                if (!menu || !menu.lobbyMusic) GameSettingsPanel.PlayMusic(gameObject, Load("LobbyLoop"));
            }
            if (!player) return;
            pitch = Load("Pitch");
            swing = Load("Swing");
            batHit = Load("BatHit");
            rebound = Load("Rebound");
            stop = Load("SlotStop");
            cheer = Load("Cheer");
            mitt = Load("Catch");
            player.Pitched += Throw;
            player.BatContact += Contact;
            ball = player.TrainingBall.GetComponent<PinballBall>();
            ball.Collided += Bounce;
            crowd = gameObject.AddComponent<AudioSource>();
            crowd.clip = Load("CrowdLoop");
            crowd.loop = true;
            RefreshVolume();
            if (crowd.clip) crowd.Play();
        }

        void OnDestroy()
        {
            if (current == this) current = null;
            if (ball) ball.Collided -= Bounce;
            if (!player) return;
            player.Pitched -= Throw;
            player.BatContact -= Contact;
        }

        internal static void RefreshVolume()
        {
            if (current && current.crowd)
                current.crowd.volume = .21f * GameSettingsPanel.EffectsVolume;
        }

        void Play(AudioClip sound, float gain)
        {
            if (voices && sound && GameSettingsPanel.EffectsVolume > 0)
                voices.TryPlay(sound, Vector3.zero, gain);
        }

        internal static void ForkPress() { if (current) current.Click(); }

        void Click()
        {
            if (clickFrame == Time.frameCount) return;
            clickFrame = Time.frameCount;
            Play(click, .48f);
        }

        void Throw(float speed) => Play(pitch, .62f);
        void Contact(bool perfect) => Play(batHit, perfect ? .82f : .66f);
        void Bounce(Collision hit)
        {
            if (!player.HasBatContact || hit.relativeVelocity.sqrMagnitude < 4f ||
                Time.unscaledTime < nextBounce || !hit.collider.GetComponent<HorizontalReboundSurface>()) return;
            nextBounce = Time.unscaledTime + .11f;
            Play(rebound, .42f);
        }

        internal static void Swing() { if (current) current.Play(current.swing, .46f); }
        internal static void SlotStop() { if (current) current.Play(current.stop, .38f); }
        internal static void Outcome(PlayResult play, bool scored)
        {
            if (!current) return;
            if (play == PlayResult.Strike || play == PlayResult.Ball ||
                play == PlayResult.Strikeout || play == PlayResult.Walk)
                current.Play(current.mitt, .53f);
            if (scored || play == PlayResult.Single || play == PlayResult.Double ||
                play == PlayResult.Triple || play == PlayResult.HomeRun)
                current.Play(current.cheer, scored ? .57f : .34f);
        }
    }
}
