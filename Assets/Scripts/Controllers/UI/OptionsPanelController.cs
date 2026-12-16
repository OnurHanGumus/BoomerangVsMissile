using Controllers.UI;
using Enums;
using Localization;
using Signals;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

public class OptionsPanelController : MonoBehaviour
{
    #region Self Variables
    #region Public Variables
    #endregion
    #region SerializeField Variables
    [SerializeField] private Toggle pitchToggle;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private float maxMusicVolume = 0.2f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private Button languageButton;
    [SerializeField] private TextMeshProUGUI languageButtonText;
    [SerializeField] private LanguagePickerController languagePicker;
    [SerializeField] private Button privacyPolicyButton;
    [SerializeField] private string privacyPolicyUrl = "https://sites.google.com/view/missilevsboomerang/ana-sayfa";
    [SerializeField] private Button privacyOptionsButton;
    #endregion
    #region Private Variables
    private bool _pitchActiveness;
    private float _musicVolume;
    private LocalizationSignals _localizationSignals;
    private AdSignals _adSignals;
    #endregion
    #endregion

    private void Start()
    {
        musicVolumeSlider.minValue = 0f;
        musicVolumeSlider.maxValue = maxMusicVolume;
        _musicVolume = Mathf.Clamp(
            SaveSignals.Instance.onGetMusicVolume(SaveLoadStates.MusicVolume, SaveFiles.GameOptions),
            0f,
            maxMusicVolume);
        musicVolumeSlider.SetValueWithoutNotify(_musicVolume);
        musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);

        if (pitchToggle != null)
        {
            _pitchActiveness = SaveSignals.Instance.onGetPitchState(SaveLoadStates.PitchState, SaveFiles.GameOptions) == 1;
            pitchToggle.isOn = _pitchActiveness;
            pitchToggle.onValueChanged.AddListener(OnPitchToggleValueChanged);
        }

        _localizationSignals = LocalizationSignals.Instance;
        _localizationSignals.onLocaleChanged += OnLocaleChanged;
        languageButton.onClick.AddListener(OpenLanguagePicker);
        RefreshLanguageButtonLabel(_localizationSignals.onGetCurrentLocale());

        _adSignals = AdSignals.Instance;
        _adSignals.onPrivacyOptionsAvailabilityChanged += OnPrivacyOptionsAvailabilityChanged;
        privacyPolicyButton.onClick.AddListener(OpenPrivacyPolicy);
        privacyOptionsButton.onClick.AddListener(OpenPrivacyOptions);
        OnPrivacyOptionsAvailabilityChanged(_adSignals.onIsPrivacyOptionsRequired());
    }

    private void OnDestroy()
    {
        musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
        languageButton.onClick.RemoveListener(OpenLanguagePicker);
        _localizationSignals.onLocaleChanged -= OnLocaleChanged;
        privacyPolicyButton.onClick.RemoveListener(OpenPrivacyPolicy);
        privacyOptionsButton.onClick.RemoveListener(OpenPrivacyOptions);
        _adSignals.onPrivacyOptionsAvailabilityChanged -= OnPrivacyOptionsAvailabilityChanged;
    }

    private void OnMusicVolumeChanged(float value)
    {
        _musicVolume = Mathf.Clamp(value, 0f, maxMusicVolume);
        AudioSignals.Instance.onChangeMusicVolume(_musicVolume);
        SaveSignals.Instance.onChangeMusicVolume(_musicVolume, SaveLoadStates.MusicVolume, SaveFiles.GameOptions);
    }

    public void OnPitchValueChanged()
    {
        if (pitchToggle != null)
        {
            _pitchActiveness = pitchToggle.isOn;
            SaveSignals.Instance.onChangePitchState?.Invoke(_pitchActiveness ? 1 : 0, SaveLoadStates.PitchState, SaveFiles.GameOptions);
        }
    }

    private void OnPitchToggleValueChanged(bool isOn)
    {
        OnPitchValueChanged();
    }
    public void OpenLanguagePicker()
    {
        AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);
        languagePicker.Open();
    }

    private void OnLocaleChanged(Locale locale)
    {
        RefreshLanguageButtonLabel(locale);
    }

    private void RefreshLanguageButtonLabel(Locale locale)
    {
        languageButtonText.text = L10n.GetLocaleNativeName(locale);
    }

    public void OpenSourcesPanel()
    {
        AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);
        UISignals.Instance.onOpenPanel?.Invoke(UIPanels.SourcesPanel);
    }

    public void OpenPrivacyPolicy()
    {
        AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);
        Application.OpenURL(privacyPolicyUrl);
    }

    public void OpenPrivacyOptions()
    {
        AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);
        privacyOptionsButton.interactable = false;
        _adSignals.onShowPrivacyOptionsForm(OnPrivacyOptionsClosed);
    }

    private void OnPrivacyOptionsClosed()
    {
        privacyOptionsButton.interactable = true;
    }

    private void OnPrivacyOptionsAvailabilityChanged(bool isRequired)
    {
        privacyOptionsButton.gameObject.SetActive(isRequired);
    }

    public void CloseOptionsPanel()
    {
        languagePicker.Close();
        UISignals.Instance.onClosePanel?.Invoke(UIPanels.OptionsPanel);
        UISignals.Instance.onOpenPanel?.Invoke(UIPanels.StartPanel);

    }


}
