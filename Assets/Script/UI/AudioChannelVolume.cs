using System;
using UnityEngine;

public enum MenuAudioChannel { BGM, SFX }

[RequireComponent(typeof(AudioSource))]
[DisallowMultipleComponent]
public sealed class AudioChannelVolume : MonoBehaviour
{
    [SerializeField] private MenuAudioChannel channel;
    private AudioSource source;
    private float originalVolume;
    private static event Action<MenuAudioChannel> VolumeChanged;

    public static float GetVolume(MenuAudioChannel channel)
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat("Audio.Volume." + channel, 1f));
    }

    public static void SetVolume(MenuAudioChannel channel, float volume)
    {
        PlayerPrefs.SetFloat("Audio.Volume." + channel, Mathf.Clamp01(volume));
        VolumeChanged?.Invoke(channel);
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
