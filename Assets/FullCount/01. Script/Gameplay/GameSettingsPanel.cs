using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed class GameSettingsPanel : MonoBehaviour
    {
        const string MusicKey = "FullCount.Music";
        const string EffectsKey = "FullCount.Effects";
        const string VibrationKey = "FullCount.Vibration";
        static AudioSource musicSource;

        public Slider music, effects;
        public Text musicValue, effectsValue, vibrationLabel;
        public Button vibration, close;
        bool dirty;
        TapGuard vibrationGuard;

        static int ReadVolume(string key) => Mathf.Clamp(PlayerPrefs.GetInt(key,
            PlayerPrefs.GetInt("FullCount.Muted") == 1 ? 0 : 100), 0, 100);
        public static float EffectsVolume => ReadVolume(EffectsKey) / 100f;
        public static bool VibrationEnabled => PlayerPrefs.GetInt(VibrationKey, 1) != 0;

        public static void PlayMusic(GameObject owner, AudioClip clip)
        {
            if (!clip) return;
            musicSource = owner.AddComponent<AudioSource>();
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.volume = ReadVolume(MusicKey) / 100f;
            musicSource.Play();
        }

        void OnEnable()
        {
            music.SetValueWithoutNotify(ReadVolume(MusicKey));
            effects.SetValueWithoutNotify(ReadVolume(EffectsKey));
            Refresh();
            music.onValueChanged.AddListener(SetMusic);
            effects.onValueChanged.AddListener(SetEffects);
            vibration.onClick.AddListener(ToggleVibration);
            close.onClick.AddListener(Close);
        }

        void OnDisable()
        {
            music.onValueChanged.RemoveListener(SetMusic);
            effects.onValueChanged.RemoveListener(SetEffects);
            vibration.onClick.RemoveListener(ToggleVibration);
            close.onClick.RemoveListener(Close);
            Save();
        }

        void Refresh()
        {
            musicValue.text = music.value + "%";
            effectsValue.text = effects.value + "%";
            vibrationLabel.text = VibrationEnabled ? "ON" : "OFF";
            vibration.targetGraphic.color = VibrationEnabled
                ? new Color32(75, 227, 192, 255) : new Color32(173, 185, 198, 255);
        }

        void Change(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            dirty = true;
            Refresh();
        }

        void SetMusic(float value)
        {
            Change(MusicKey, (int)value);
            if (musicSource) musicSource.volume = value / 100f;
        }

        void SetEffects(float value)
        {
            Change(EffectsKey, (int)value);
            MatchAudio.RefreshVolume();
        }
        void ToggleVibration()
        {
            if (vibrationGuard.Accept()) Change(VibrationKey, VibrationEnabled ? 0 : 1);
        }
        // Both scenes host this card inside a full-screen input blocker.
        void Close() => transform.parent.gameObject.SetActive(false);
        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void Save()
        {
            if (!dirty) return;
            PlayerPrefs.Save();
            dirty = false;
        }
    }
}
