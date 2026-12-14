using System.Collections.Generic;
using Enums;
using Localization;
using Signals;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace Controllers.UI
{
    public class LanguagePickerController : MonoBehaviour
    {
        private readonly struct OptionRow
        {
            public readonly string LocaleCode;
            public readonly Locale Locale;
            public readonly Button Button;
            public readonly Image Background;
            public readonly TextMeshProUGUI Label;

            public OptionRow(string localeCode, Locale locale, Button button, Image background, TextMeshProUGUI label)
            {
                LocaleCode = localeCode;
                Locale = locale;
                Button = button;
                Background = background;
                Label = label;
            }
        }

        #region Self Variables

        #region Serialized Variables
        [SerializeField] private GameObject popupRoot;
        [SerializeField] private RectTransform listContainer;
        [SerializeField] private GameObject optionButtonTemplate;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button backdropButton;
        [SerializeField] private Sprite selectedRibbonSprite;
        [SerializeField] private Sprite unselectedRibbonSprite;
        #endregion

        #region Private Variables
        private readonly List<OptionRow> _rows = new List<OptionRow>();
        private LocalizationSignals _localizationSignals;
        #endregion

        #endregion

        private void Awake()
        {
            _localizationSignals = LocalizationSignals.Instance;
            optionButtonTemplate.SetActive(false);
            popupRoot.SetActive(false);
            SubscribeEvents();
        }

        #region Event Subscription
        private void SubscribeEvents()
        {
            closeButton.onClick.AddListener(OnCloseClicked);
            backdropButton.onClick.AddListener(OnCloseClicked);
            _localizationSignals.onLocaleChanged += OnLocaleChanged;
        }

        private void UnsubscribeEvents()
        {
            closeButton.onClick.RemoveListener(OnCloseClicked);
            backdropButton.onClick.RemoveListener(OnCloseClicked);
            _localizationSignals.onLocaleChanged -= OnLocaleChanged;
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].Button.onClick.RemoveAllListeners();
            }
        }
        #endregion

        public void Open()
        {
            BuildRowsIfNeeded();
            RefreshRowFonts();
            RefreshSelectionHighlight(_localizationSignals.onGetCurrentLocale().Identifier.Code);
            popupRoot.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(listContainer);
        }

        public void Close()
        {
            popupRoot.SetActive(false);
        }

        private void BuildRowsIfNeeded()
        {
            if (_rows.Count > 0)
            {
                return;
            }

            IReadOnlyList<Locale> locales = _localizationSignals.onGetAvailableLocales();
            for (int i = 0; i < locales.Count; i++)
            {
                Locale locale = locales[i];
                string localeCode = locale.Identifier.Code;

                GameObject rowObj = Instantiate(optionButtonTemplate, listContainer);
                rowObj.name = $"LanguageOption_{localeCode}";
                rowObj.SetActive(true);

                Button button = rowObj.GetComponent<Button>();
                Image background = rowObj.GetComponentInChildren<Image>();
                TextMeshProUGUI label = rowObj.GetComponentInChildren<TextMeshProUGUI>();
                label.font = L10n.GetFontForLocale(locale);
                L10n.ApplyTextDirection(label, locale);
                label.text = L10n.GetLocaleNativeName(locale);

                ButtonClickHaptics.Bind(button);
                button.onClick.AddListener(() => OnLanguageOptionClicked(localeCode));

                _rows.Add(new OptionRow(localeCode, locale, button, background, label));
            }
        }

        private void RefreshRowFonts()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].Label.font = L10n.GetFontForLocale(_rows[i].Locale);
                L10n.ApplyTextDirection(_rows[i].Label, _rows[i].Locale);
            }
        }

        private void OnLanguageOptionClicked(string localeCode)
        {
            AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);
            _localizationSignals.onSelectLocale(localeCode);
            Close();
        }

        private void OnLocaleChanged(Locale locale)
        {
            if (_rows.Count > 0)
            {
                RefreshSelectionHighlight(locale.Identifier.Code);
            }
        }

        private void RefreshSelectionHighlight(string activeCode)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                bool isSelected = _rows[i].LocaleCode == activeCode;
                _rows[i].Background.sprite = isSelected ? selectedRibbonSprite : unselectedRibbonSprite;
            }
        }

        private void OnCloseClicked()
        {
            AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);
            Close();
        }
    }
}
