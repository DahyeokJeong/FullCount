using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Pool;

namespace FullCount {

[DisallowMultipleComponent]
public sealed class SfxManager : MonoBehaviour
{
	[SerializeField]
	[Min(1f)]
	private int maxVoices = 12;

	[SerializeField]
	private AudioMixerGroup output;

	private readonly List<AudioSource> playing = new List<AudioSource>();

	private ObjectPool<AudioSource> voices;

	public bool TryPlay(AudioClip clip, Vector3 position, float volume = 1f, bool spatial = false)
	{
		if (clip == null || !base.isActiveAndEnabled || playing.Count >= maxVoices)
		{
			return false;
		}
		if (voices == null)
		{
			voices = new ObjectPool<AudioSource>(CreateVoice, null, ReleaseVoice, DestroyVoice, collectionCheck: true, 1, Mathf.Max(1, maxVoices));
		}
		AudioSource audioSource = voices.Get();
		audioSource.transform.position = position;
		audioSource.clip = clip;
		audioSource.volume = Mathf.Clamp01(volume) * GameSettingsPanel.EffectsVolume;
		audioSource.spatialBlend = (spatial ? 1f : 0f);
		audioSource.outputAudioMixerGroup = output;
		audioSource.gameObject.SetActive(value: true);
		audioSource.Play();
		playing.Add(audioSource);
		return true;
	}

	private AudioSource CreateVoice()
	{
		GameObject obj = new GameObject("SFX_Voice");
		obj.SetActive(value: false);
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		AudioSource audioSource = obj.AddComponent<AudioSource>();
		audioSource.playOnAwake = false;
		return audioSource;
	}

	private void Update()
	{
		if (AudioListener.pause)
		{
			return;
		}
		for (int num = playing.Count - 1; num >= 0; num--)
		{
			if (!playing[num].isPlaying)
			{
				voices.Release(playing[num]);
				playing.RemoveAt(num);
			}
		}
	}

	private static void ReleaseVoice(AudioSource voice)
	{
		if (!(voice == null))
		{
			voice.Stop();
			voice.clip = null;
			voice.gameObject.SetActive(value: false);
		}
	}

	private static void DestroyVoice(AudioSource voice)
	{
		if (voice != null)
		{
			Object.Destroy(voice.gameObject);
		}
	}

	private void OnDisable()
	{
		foreach (AudioSource item in playing)
		{
			voices.Release(item);
		}
		playing.Clear();
	}

	private void OnDestroy()
	{
		voices?.Dispose();
	}
}

}
