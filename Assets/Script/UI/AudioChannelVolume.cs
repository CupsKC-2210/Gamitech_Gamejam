using System;
using System.Collections;
using UnityEngine;

public enum MenuAudioChannel { BGM, SFX }

[RequireComponent(typeof(AudioSource))]
[DisallowMultipleComponent]
public sealed class AudioChannelVolume : MonoBehaviour
{
    private sealed class SfxCoroutineRunner : MonoBehaviour { }

    [SerializeField] private MenuAudioChannel channel;
    private AudioSource source;
    private float originalVolume;
    private static event Action<MenuAudioChannel> VolumeChanged;
    private static SfxCoroutineRunner sfxRunner;

    public static float GetVolume(MenuAudioChannel channel)
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat("Audio.Volume." + channel, 1f));
    }

    public static void SetVolume(MenuAudioChannel channel, float volume)
    {
        PlayerPrefs.SetFloat("Audio.Volume." + channel, Mathf.Clamp01(volume));
        VolumeChanged?.Invoke(channel);
    }

    public static void PlaySfx2D(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;

        float finalVolume = Mathf.Clamp01(volume) * GetVolume(MenuAudioChannel.SFX);
        if (finalVolume <= 0.001f) return;

        if (sfxRunner == null)
        {
            GameObject runnerObj = new GameObject("AudioSfxRunner");
            DontDestroyOnLoad(runnerObj);
            sfxRunner = runnerObj.AddComponent<SfxCoroutineRunner>();
        }

        GameObject go = new GameObject("SFX_" + clip.name);
        go.transform.SetParent(sfxRunner.transform, false);
        AudioSource oneShot = go.AddComponent<AudioSource>();
        oneShot.clip = clip;
        oneShot.spatialBlend = 0f;
        oneShot.volume = finalVolume;
        oneShot.pitch = Mathf.Clamp(pitch, 0.25f, 3f);
        oneShot.Play();

        float duration = clip.length / Mathf.Max(0.25f, Mathf.Abs(oneShot.pitch)) + 0.05f;
        sfxRunner.StartCoroutine(DestroyAfterRealtime(go, duration));
    }

    private static IEnumerator DestroyAfterRealtime(GameObject obj, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (obj != null)
        {
            Destroy(obj);
        }
    }

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        originalVolume = source.volume;
    }

    private void OnEnable()
    {
        VolumeChanged += Apply;
        Apply(channel);
    }

    private void OnDisable()
    {
        VolumeChanged -= Apply;
        source.volume = originalVolume;
    }

    private void Apply(MenuAudioChannel changed)
    {
        if (changed == channel)
            source.volume = originalVolume * GetVolume(channel);
    }
}
