using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.Localization.Settings;
using TMPro;
using UnityEngine.UI;

public class LocalizationControl : MonoBehaviour
{
    public const string SELECTED_LANGUAGE_KEY = "SelectedLanguageCode";
    public const string UNITY_LOCALE_KEY = "selected-locale";
    public const string DEFAULT_LANGUAGE_CODE = "en";

    private const string TABLE_NAME = "ArrowlanguageTable";

    public static event Action OnLanguageChanged;

    [SerializeField] private string localizationKey;
    [SerializeField] private long localizationKeyId = -1;
    [SerializeField] private bool useOriginalTextAsKey = true;

    private TMP_Text m_tmpText;
    private Text m_uiText;
    private string m_originalText;

    private static readonly Dictionary<string, string> KeyAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "Start", "Play" },
        { "Play", "Play" },
        { "Hammer", "Eraser" },
        { "Tap any arrow on the field to remove it", "Tap an arrow to erase it." },
        { "Tap any arrow on the\nfield to remove it", "Tap an arrow to erase it." },
        { "Tap any arrow on the\n\n field to remove it", "Tap an arrow to erase it." },
        { "+1 Life Added!", "1 Life Added!" },
        { "No Internet Connection!", "Check Network Connection!" },
        { "No Internet", "Check Network Connection!" },
        { "Rate Us", "Rate us" },
        { "Reward :", "Reward" },
        { "Reward:", "Reward" },
        { "Next life in", "Next life in " },
        { "Feedback", "Feedback " },
        { "Language", "Language " },
        { "Unlock", "Unlock at level" },
        { "Shape Level", "Level" },
        { "Level 00", "Level" },
        { "Level 0", "Level" }
    };

    private void Awake()
    {
        CacheTextComponent();
    }

    private void CacheTextComponent()
    {
        if (m_tmpText == null && m_uiText == null)
        {
            m_tmpText = GetComponent<TMP_Text>();
            m_uiText = GetComponent<Text>();

            if (m_tmpText != null && string.IsNullOrEmpty(m_originalText))
            {
                m_originalText = m_tmpText.text;
            }
            else if (m_uiText != null && string.IsNullOrEmpty(m_originalText))
            {
                m_originalText = m_uiText.text;
            }
        }
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        RefreshText();
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
    }

    private void OnSelectedLocaleChanged(Locale locale)
    {
        RefreshText();
    }

    public void SetKey(string newKey)
    {
        localizationKey = newKey;
        RefreshText();
    }

    public void SetKeyId(long id)
    {
        localizationKeyId = id;
        RefreshText();
    }

    public void RefreshText()
    {
        CacheTextComponent();

        string targetKey = localizationKey;
        if (string.IsNullOrEmpty(targetKey) && localizationKeyId <= 0 && useOriginalTextAsKey)
        {
            targetKey = m_originalText;
        }

        string result = null;
        if (localizationKeyId > 0)
        {
            result = GetLocalizationString(localizationKeyId);
        }
        else if (!string.IsNullOrEmpty(targetKey))
        {
            result = GetLocalizationString(targetKey);
        }

        if (!string.IsNullOrEmpty(result))
        {
            if (m_tmpText != null) m_tmpText.text = result;
            else if (m_uiText != null) m_uiText.text = result;
        }
    }

    private static bool s_isGlobalListenerRegistered = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void OnBeforeSceneLoad()
    {
        try
        {
            var selectors = LocalizationSettings.StartupLocaleSelectors;
            if (selectors != null)
            {
                bool hasPrefSelector = false;
                for (int i = 0; i < selectors.Count; i++)
                {
                    if (selectors[i] is PlayerPrefLocaleSelector)
                    {
                        hasPrefSelector = true;
                        break;
                    }
                }
                if (!hasPrefSelector)
                {
                    selectors.Insert(0, new PlayerPrefLocaleSelector { PlayerPreferenceKey = SELECTED_LANGUAGE_KEY });
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Localization startup selector check: {ex.Message}");
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnAfterSceneLoad()
    {
        var initOp = LocalizationSettings.InitializationOperation;
        if (initOp.IsDone)
        {
            ApplySavedLanguage();
        }
        else
        {
            initOp.Completed += _ => ApplySavedLanguage();
        }

        if (!s_isGlobalListenerRegistered)
        {
            LocalizationSettings.SelectedLocaleChanged += OnGlobalSelectedLocaleChanged;
            s_isGlobalListenerRegistered = true;
        }
    }

    private static void OnGlobalSelectedLocaleChanged(Locale locale)
    {
        if (locale == null) return;
        SaveSelectedLanguage(locale.Identifier.Code);
        RefreshAllLocalization();
    }

    public static string GetSavedLanguageCode()
    {
        if (PlayerPrefs.HasKey(SELECTED_LANGUAGE_KEY))
        {
            string code = PlayerPrefs.GetString(SELECTED_LANGUAGE_KEY, string.Empty);
            if (!string.IsNullOrEmpty(code)) return code;
        }
        if (PlayerPrefs.HasKey(UNITY_LOCALE_KEY))
        {
            string code = PlayerPrefs.GetString(UNITY_LOCALE_KEY, string.Empty);
            if (!string.IsNullOrEmpty(code)) return code;
        }
        return string.Empty;
    }

    public static bool HasSavedLanguage()
    {
        return !string.IsNullOrEmpty(GetSavedLanguageCode());
    }

    public static void SaveSelectedLanguage(string code)
    {
        if (string.IsNullOrEmpty(code)) return;
        PlayerPrefs.SetString(SELECTED_LANGUAGE_KEY, code);
        PlayerPrefs.SetString(UNITY_LOCALE_KEY, code);
        PlayerPrefs.Save();
    }

    public static Locale GetLocaleByCode(string code)
    {
        if (string.IsNullOrEmpty(code)) return null;

        try
        {
            var availableLocales = LocalizationSettings.AvailableLocales;
            if (availableLocales != null && availableLocales.Locales != null)
            {
                var locales = availableLocales.Locales;
                for (int i = 0; i < locales.Count; i++)
                {
                    var loc = locales[i];
                    if (loc != null && string.Equals(loc.Identifier.Code, code, StringComparison.OrdinalIgnoreCase))
                    {
                        return loc;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"GetLocaleByCode error for '{code}': {ex.Message}");
        }

        return null;
    }

    public static Locale GetDefaultLocale()
    {
        Locale defaultLocale = null;
        try
        {
            defaultLocale = LocalizationSettings.ProjectLocale;
        }
        catch { }

        if (defaultLocale == null)
        {
            defaultLocale = GetLocaleByCode(DEFAULT_LANGUAGE_CODE);
        }

        return defaultLocale;
    }

    public static void ApplySavedLanguage()
    {
        string savedCode = GetSavedLanguageCode();
        Locale targetLocale = null;
        if (!string.IsNullOrEmpty(savedCode))
        {
            targetLocale = GetLocaleByCode(savedCode);
        }

        if (targetLocale == null)
        {
            targetLocale = GetDefaultLocale();
        }

        if (targetLocale != null && LocalizationSettings.SelectedLocale != targetLocale)
        {
            LocalizationSettings.SelectedLocale = targetLocale;
        }

        RefreshAllLocalization();
    }

    public static IEnumerator ApplySavedLanguageCoroutine()
    {
        if (!LocalizationSettings.InitializationOperation.IsDone)
        {
            yield return LocalizationSettings.InitializationOperation;
        }

        ApplySavedLanguage();
    }

    public static void RefreshAllLocalization()
    {
        var localizedStringEvents = UnityEngine.Object.FindObjectsByType<LocalizeStringEvent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < localizedStringEvents.Length; i++)
        {
            if (localizedStringEvents[i] != null)
            {
                localizedStringEvents[i].RefreshString();
            }
        }

        var controls = UnityEngine.Object.FindObjectsByType<LocalizationControl>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < controls.Length; i++)
        {
            if (controls[i] != null)
            {
                controls[i].RefreshText();
            }
        }

        OnLanguageChanged?.Invoke();
    }

    public static void RefreshAll()
    {
        RefreshAllLocalization();
    }

    private static StringTable GetStringTable(string tableName)
    {
        StringTable table = null;
        try
        {
            table = LocalizationSettings.StringDatabase.GetTable(tableName);
        }
        catch { }

        if (table == null)
        {
            try
            {
                var handle = LocalizationSettings.StringDatabase.GetTableAsync(tableName);
                if (handle.IsValid())
                {
                    table = handle.WaitForCompletion();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Localization table load exception: {ex.Message}");
            }
        }

        return table;
    }

    public static string GetLocalizationString(long keyId)
    {
        StringTable table = GetStringTable(TABLE_NAME);
        if (table == null)
        {
            return keyId.ToString();
        }

        StringTableEntry entry = table.GetEntry(keyId);
        if (entry != null)
        {
            string value = entry.GetLocalizedString();
            if (!string.IsNullOrEmpty(value) && !value.StartsWith("No translation found"))
            {
                return value;
            }
        }

        return keyId.ToString();
    }

    public static string GetLocalizationString(string txt)
    {
        if (string.IsNullOrEmpty(txt)) return txt;

        StringTable table = GetStringTable(TABLE_NAME);
        if (table == null)
        {
            Debug.Log($"Localization table not found: {TABLE_NAME}");
            return txt;
        }

        string lookupKey = txt.Trim();
        if (KeyAliases.TryGetValue(lookupKey, out string aliasKey))
        {
            lookupKey = aliasKey;
        }

        // Try direct case-insensitive match
        foreach (StringTableEntry entry in table.Values)
        {
            if (entry.Key.Equals(lookupKey, StringComparison.OrdinalIgnoreCase))
            {
                string val = entry.GetLocalizedString();
                if (!string.IsNullOrEmpty(val) && !val.StartsWith("No translation found"))
                    return val;
            }
        }

        // Try normalized (whitespace / newline normalized) match
        string normalizedKey = Normalize(lookupKey);
        foreach (StringTableEntry entry in table.Values)
        {
            if (Normalize(entry.Key).Equals(normalizedKey, StringComparison.OrdinalIgnoreCase))
            {
                string val = entry.GetLocalizedString();
                if (!string.IsNullOrEmpty(val) && !val.StartsWith("No translation found"))
                    return val;
            }
        }

        // Try exact untrimmed match if different
        if (lookupKey != txt)
        {
            foreach (StringTableEntry entry in table.Values)
            {
                if (entry.Key.Equals(txt, StringComparison.OrdinalIgnoreCase))
                {
                    string val = entry.GetLocalizedString();
                    if (!string.IsNullOrEmpty(val) && !val.StartsWith("No translation found"))
                        return val;
                }
            }
        }

        if (lookupKey.Equals("Get", StringComparison.OrdinalIgnoreCase))
        {
            string code = LocalizationSettings.SelectedLocale != null ? LocalizationSettings.SelectedLocale.Identifier.Code : "en";
            switch (code)
            {
                case "fr": return "Obtenir";
                case "de": return "Holen";
                case "id": return "Dapatkan";
                case "it": return "Ottieni";
                case "ja": return "獲得";
                case "kk": return "Алу";
                case "ko": return "받기";
                case "ms": return "Dapatkan";
                case "pt": return "Ganhar";
                case "ru": return "Получить";
                case "es": return "Obtener";
                case "th": return "รับ";
                case "tr": return "Al";
                case "vi": return "Nhận";
                default: return "Get";
            }
        }

        Debug.Log($"No localization key found: {txt} in table: {TABLE_NAME}");
        return txt;
    }

    public static string GetLocalizationString(string txt, params object[] args)
    {
        string localized = GetLocalizationString(txt);
        if (args == null || args.Length == 0) return localized;

        if (localized.Contains("{0}"))
        {
            try
            {
                return string.Format(localized, args);
            }
            catch { }
        }

        if (localized.Contains("#"))
        {
            return localized.Replace("#", args[0]?.ToString());
        }

        if (localized.Contains(" 0 "))
        {
            return localized.Replace(" 0 ", $" {args[0]} ");
        }

        if (localized.Contains("（0枚）"))
        {
            return localized.Replace("（0枚）", $"（{args[0]}枚）");
        }

        if (localized.Contains("0 pièces"))
        {
            return localized.Replace("0 pièces", $"{args[0]} pièces");
        }

        if (localized.Contains("0 monete"))
        {
            return localized.Replace("0 monete", $"{args[0]} monete");
        }

        if (localized.Contains("0 moedas"))
        {
            return localized.Replace("0 moedas", $"{args[0]} moedas");
        }

        if (localized.Contains("0 xu"))
        {
            return localized.Replace("0 xu", $"{args[0]} xu");
        }

        return localized;
    }

    private static string Normalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s.Trim().Replace("\r\n", "\n").Replace("\r", "\n");
    }
}
