using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Main menu: level select (locked / unlocked from save.json),
// Music and SFX volume sliders and "Reset progress" with a confirm panel.
public class MainMenuUI : MonoBehaviour
{
    [Header("Level select")]
    [SerializeField] private LevelData[] levels;        // Level_01, Level_02, Level_03
    [SerializeField] private Button[] levelButtons;     // one button for each level

    [Header("Volume (sliders: Min 0.0001, Max 1)")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private AudioClip sfxPreview;   // plays when the SFX slider moves

    [Header("Reset progress")]
    [SerializeField] private Button resetButton;
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    void Start()
    {
        confirmPanel.SetActive(false);

        for (int i = 0; i < levelButtons.Length; i++)
        {
            LevelData level = levels[i];   // local copy for the click below
            levelButtons[i].onClick.AddListener(() => SceneManager.LoadScene(level.sceneName));
        }

        // Put the saved values on the sliders first, THEN listen for changes
        SaveData data = SaveManager.Instance.Data;
        musicSlider.SetValueWithoutNotify(data.musicVolume);
        sfxSlider.SetValueWithoutNotify(data.sfxVolume);
        musicSlider.onValueChanged.AddListener(SaveManager.Instance.SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(OnSfxChanged);

        resetButton.onClick.AddListener(() => confirmPanel.SetActive(true));
        noButton.onClick.AddListener(() => confirmPanel.SetActive(false));
        yesButton.onClick.AddListener(ResetProgress);

        MakeLanguageButtons();
        MakePrivacyButtons();
        Lang.Changed += RefreshLevels;   // level buttons are built in code
        RefreshLevels();
    }

    void OnDestroy()
    {
        Lang.Changed -= RefreshLevels;
        Lang.Changed -= MarkLanguage;
    }

    // Three small buttons in the top-right corner: ҚАЗ · РУС · ENG.
    // They are copies of the Reset button, so they look like the rest of the menu.
    void MakeLanguageButtons()
    {
        string[] codes = { "kk", "ru", "en" };
        string[] names = { "ҚАЗ", "РУС", "ENG" };

        for (int i = 0; i < codes.Length; i++)
        {
            Button b = Instantiate(resetButton, resetButton.transform.parent);
            b.name = "Lang_" + codes[i];
            b.onClick.RemoveAllListeners();
            LocalizedText copied = b.GetComponentInChildren<LocalizedText>();
            if (copied != null) Destroy(copied);

            RectTransform rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(130f, 70f);
            rt.anchoredPosition = new Vector2(-30f - (codes.Length - 1 - i) * 145f, -30f);

            string code = codes[i];
            TMP_Text label = b.GetComponentInChildren<TMP_Text>();
            label.text = names[i];
            b.onClick.AddListener(() => Lang.Set(code));
            languageLabels.Add(code, label);
        }

        Lang.Changed += MarkLanguage;
        MarkLanguage();
    }

    private readonly System.Collections.Generic.Dictionary<string, TMP_Text> languageLabels =
        new System.Collections.Generic.Dictionary<string, TMP_Text>();

    // Public page on GitHub Pages (docs/privacy.html in this repository)
    public const string PrivacyUrl = "https://yelnurstt.github.io/SimplePlatformer/privacy.html";

    // Top-left corner: "Privacy policy" always,
    // "Privacy options" only where the consent law needs it (EEA, UK, Switzerland)
    void MakePrivacyButtons()
    {
        Button policy = CopyButton("Privacy", "privacy", new Vector2(30f, -30f));
        policy.onClick.AddListener(() => Application.OpenURL(PrivacyUrl));

        if (Ads.Instance != null && Ads.Instance.PrivacyOptionsRequired)
        {
            Button options = CopyButton("PrivacyOptions", "privacy_options", new Vector2(30f, -115f));
            options.onClick.AddListener(() => Ads.Instance.ShowPrivacyOptions());
        }
    }

    // A copy of the Reset button with another text (LocalizedText key)
    Button CopyButton(string name, string key, Vector2 topLeft)
    {
        Button b = Instantiate(resetButton, resetButton.transform.parent);
        b.name = name;
        b.onClick.RemoveAllListeners();

        RectTransform rt = (RectTransform)b.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(520f, 70f);
        rt.anchoredPosition = topLeft;

        TMP_Text label = b.GetComponentInChildren<TMP_Text>();
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f;
        LocalizedText loc = label.GetComponent<LocalizedText>();
        if (loc != null) loc.SetKey(key);
        else label.text = Lang.T(key);
        return b;
    }

    // The chosen language is underlined
    void MarkLanguage()
    {
        foreach (var pair in languageLabels)
            if (pair.Value != null)
                pair.Value.fontStyle = pair.Key == Lang.Current ? FontStyles.Underline | FontStyles.Bold : FontStyles.Normal;
    }

    // Read the save and show each level as open or locked
    void RefreshLevels()
    {
        SaveManager save = SaveManager.Instance;

        for (int i = 0; i < levelButtons.Length; i++)
        {
            LevelData level = levels[i];
            bool unlocked = save.IsUnlocked(level.levelNumber);

            levelButtons[i].interactable = unlocked;

            string text = Lang.T("level_" + level.levelNumber);
            if (!unlocked)
            {
                text += "\n<size=28>" + Lang.T("locked") + "</size>";
            }
            else
            {
                float best = save.GetBestTime(level.levelNumber);
                if (best > 0f)
                    text += "\n<size=28>" + Lang.T("best", Mathf.CeilToInt(best)) + "</size>";
            }

            levelButtons[i].GetComponentInChildren<TMP_Text>().text = text;
        }
    }

    void OnSfxChanged(float value)
    {
        SaveManager.Instance.SetSfxVolume(value);   // mixer + save.json

        // Short sound so the player hears the new SFX level (not on every tiny move)
        if (Time.unscaledTime - lastPreviewTime > 0.25f)
        {
            AudioManager.Instance.PlaySfx(sfxPreview);
            lastPreviewTime = Time.unscaledTime;
        }
    }

    private float lastPreviewTime;

    void ResetProgress()
    {
        SaveManager.Instance.ResetProgress();
        confirmPanel.SetActive(false);
        RefreshLevels();
    }
}
