using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MenuAudioSettings : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button settings;
    [SerializeField] private Button back;
    [SerializeField] private Slider bgm;
    [SerializeField] private Slider sfx;

    private void Awake()
    {
        panel.SetActive(false);
        settings.onClick.AddListener(Open);
        back.onClick.AddListener(Close);
        BindVolume(bgm, MenuAudioChannel.BGM);
        BindVolume(sfx, MenuAudioChannel.SFX);
    }

    private static void BindVolume(Slider slider, MenuAudioChannel channel)
    {
        slider.SetValueWithoutNotify(AudioChannelVolume.GetVolume(channel));
        slider.onValueChanged.AddListener(value => AudioChannelVolume.SetVolume(channel, value));
    }

    private void Open()
    {
        panel.SetActive(true);
        gameObject.SetActive(false);
        EventSystem.current.SetSelectedGameObject(bgm.gameObject);
    }

    private void Close()
    {
        PlayerPrefs.Save();
        gameObject.SetActive(true);
        panel.SetActive(false);
        EventSystem.current.SetSelectedGameObject(settings.gameObject);
    }
}
