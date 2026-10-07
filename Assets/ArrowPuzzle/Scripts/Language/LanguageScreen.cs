using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using System.Collections.Generic;
using UnityEngine.Localization.Settings;
using ArrowGame;

public class LanguageScreen : MonoBehaviour
{
    private const string SELECTED_LANGUAGE_CODE_KEY = LocalizationControl.SELECTED_LANGUAGE_KEY;

    private readonly List<string> m_languageOrder = new List<string>
    { "en", "es", "pt", "id", "fr", "de", "it", "kk", "ms", "ru", "tr", "vi", "ko"};

    private readonly List<Locale> m_orderedLocales = new List<Locale>();

    [Space]
    [SerializeField] private Image m_fadeIMG;

    [Space]
    [SerializeField] private Button m_closeBTN;

    [Space]
    [SerializeField] private CanvasGroup m_canvasGroup;

    [Header("Scroll")]
    [SerializeField] private ScrollRect m_scrollRect;

    [Header("Language Items")]
    [SerializeField] private List<LanguageItemUI> m_languageItems;

    private int m_currentSelectedIndex = -1;
    private bool m_isChangingLanguage;


    void Start()
    {
        ResetUI();
    }

    public void ShowDirect()
    {
        if (m_canvasGroup != null)
        {
            m_canvasGroup.alpha = 1f;
            m_canvasGroup.blocksRaycasts = false;
        }

        if (m_fadeIMG != null)
        {
            Color color = m_fadeIMG.color;
            color.a = .92f;
            m_fadeIMG.color = color;
        }

        StopScrollMovement();
    }

    public IEnumerator SetupAndScrollCoroutine()
    {
        yield return LocalizationSettings.InitializationOperation;

        SetupLanguageList();

        yield return null;
        yield return null;

        Canvas.ForceUpdateCanvases();

        yield return ScrollToSelectedLanguageCoroutine();

        if (m_canvasGroup != null) m_canvasGroup.blocksRaycasts = true;
    }

    private void SetupLanguageList()
    {
        m_orderedLocales.Clear();

        var availableLocales = LocalizationSettings.AvailableLocales.Locales;
        Locale selectedLocale = LocalizationSettings.SelectedLocale;

        for (int i = 0; i < m_languageOrder.Count; i++)
        {
            Locale locale = GetLocaleByCode(m_languageOrder[i]);

            if (locale != null && !m_orderedLocales.Contains(locale))
            {
                m_orderedLocales.Add(locale);
            }
        }

        for (int i = 0; i < availableLocales.Count; i++)
        {
            Locale locale = availableLocales[i];

            if (locale != null && !m_orderedLocales.Contains(locale))
            {
                m_orderedLocales.Add(locale);
            }
        }

        m_currentSelectedIndex = -1;
        string activeCode = selectedLocale != null ? selectedLocale.Identifier.Code : LocalizationControl.GetSavedLanguageCode();
        if (!string.IsNullOrEmpty(activeCode))
        {
            for (int i = 0; i < m_orderedLocales.Count; i++)
            {
                if (m_orderedLocales[i] != null && string.Equals(m_orderedLocales[i].Identifier.Code, activeCode, System.StringComparison.OrdinalIgnoreCase))
                {
                    m_currentSelectedIndex = i;
                    break;
                }
            }
        }

        for (int i = 0; i < m_languageItems.Count; i++)
        {
            bool hasLocale = i < m_orderedLocales.Count;

            if (m_languageItems[i] == null)
                continue;

            m_languageItems[i].gameObject.SetActive(hasLocale);

            if (!hasLocale)
                continue;

            Locale locale = m_orderedLocales[i];

            string languageName = GetDisplayLanguageName(locale);
            bool isSelected = i == m_currentSelectedIndex;

            m_languageItems[i].Setup(i, languageName, isSelected, OnLanguageItemClick);
        }
    }

    private Locale GetLocaleByCode(string code)
    {
        var availableLocales = LocalizationSettings.AvailableLocales.Locales;

        for (int i = 0; i < availableLocales.Count; i++)
        {
            Locale locale = availableLocales[i];

            if (locale != null && locale.Identifier.Code == code)
            {
                return locale;
            }
        }

        return null;
    }

    private string GetDisplayLanguageName(Locale locale)
    {
        switch (locale.Identifier.Code)
        {
            case "en": return LocalizationControl.GetLocalizationString("English");
            case "fr": return LocalizationControl.GetLocalizationString("French");
            case "de": return LocalizationControl.GetLocalizationString("German");
            case "id": return LocalizationControl.GetLocalizationString("Indonesian");
            case "it": return LocalizationControl.GetLocalizationString("Italian");
            case "ja": return LocalizationControl.GetLocalizationString("Japanese");
            case "kk": return LocalizationControl.GetLocalizationString("Kazakh");
            case "ko": return LocalizationControl.GetLocalizationString("Korean");
            case "ms": return LocalizationControl.GetLocalizationString("Malay");
            case "pt": return LocalizationControl.GetLocalizationString("Portuguese");
            case "ru": return LocalizationControl.GetLocalizationString("Russian");
            case "es": return LocalizationControl.GetLocalizationString("Spanish");
            case "th": return LocalizationControl.GetLocalizationString("Thai");
            case "tr": return LocalizationControl.GetLocalizationString("Turkish");
            case "vi": return LocalizationControl.GetLocalizationString("Vietnamese");
            default: return locale.LocaleName;
        }
    }

    private void OnLanguageItemClick(int index)
    {
        if (m_isChangingLanguage)
            return;

        if (index == m_currentSelectedIndex)
            return;

        StartCoroutine(SetLocaleCoroutine(index));
    }

    private IEnumerator SetLocaleCoroutine(int index)
    {
        if (m_isChangingLanguage)
            yield break;

        m_isChangingLanguage = true;

        if (m_canvasGroup != null) m_canvasGroup.blocksRaycasts = false;

        yield return LocalizationSettings.InitializationOperation;

        if (index < 0 || index >= m_orderedLocales.Count)
        {
            m_isChangingLanguage = false;

            if (m_canvasGroup != null) m_canvasGroup.blocksRaycasts = true;

            yield break;
        }

        Locale selectedLocale = m_orderedLocales[index];

        LocalizationSettings.SelectedLocale = selectedLocale;

        LocalizationControl.SaveSelectedLanguage(selectedLocale.Identifier.Code);

        LocalizationControl.RefreshAllLocalization();

        yield return null;

        SetupLanguageList();

        yield return null;

        Canvas.ForceUpdateCanvases();

        m_isChangingLanguage = false;

        if (m_canvasGroup != null) m_canvasGroup.blocksRaycasts = true;
    }

    private void RefreshLocalizedStringEvents()
    {
        LocalizationControl.RefreshAllLocalization();
    }

    private IEnumerator ScrollToSelectedLanguageCoroutine()
    {
        if (m_scrollRect == null)
            yield break;

        if (m_currentSelectedIndex < 0 || m_currentSelectedIndex >= m_languageItems.Count)
            yield break;

        yield return null;

        Canvas.ForceUpdateCanvases();

        RectTransform content = m_scrollRect.content;
        RectTransform viewport = m_scrollRect.viewport;

        if (content == null || viewport == null)
            yield break;

        LanguageItemUI selectedLanguageItem = m_languageItems[m_currentSelectedIndex];

        if (selectedLanguageItem == null)
            yield break;

        RectTransform selectedItem = selectedLanguageItem.GetComponent<RectTransform>();

        if (selectedItem == null)
            yield break;

        float contentHeight = content.rect.height;
        float viewportHeight = viewport.rect.height;

        if (contentHeight <= viewportHeight)
        {
            m_scrollRect.verticalNormalizedPosition = 1f;
            yield break;
        }

        float itemY = Mathf.Abs(selectedItem.anchoredPosition.y);
        float itemHeight = selectedItem.rect.height;

        float targetY = itemY - ((viewportHeight - itemHeight) * 0.5f);
        float maxScrollY = contentHeight - viewportHeight;

        targetY = Mathf.Clamp(targetY, 0f, maxScrollY);

        float normalizedPosition = 1f - (targetY / maxScrollY);

        StopScrollMovement();

        m_scrollRect.verticalNormalizedPosition = normalizedPosition;

        Canvas.ForceUpdateCanvases();
    }

    private void ResetUI()
    {
        if (m_canvasGroup != null)
        {
            m_canvasGroup.alpha = 1f;
            m_canvasGroup.blocksRaycasts = false;
        }

        if (m_fadeIMG != null)
        {
            Color color = m_fadeIMG.color;
            color.a = 0f;
            m_fadeIMG.color = color;
        }

        StopScrollMovement();
    }

    public void StopScrollMovement()
    {
        if (m_scrollRect != null)
        {
            m_scrollRect.StopMovement();
        }
    }

    public static IEnumerator LoadSavedLanguageCoroutine()
    {
        yield return LocalizationControl.ApplySavedLanguageCoroutine();
    }
}
