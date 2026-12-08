using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shown when the player loses all HP (built in code, no prefab needed):
//   YOU DIED
//   [ +1 LIFE (AD) ]   only when a rewarded ad is loaded and this try has no revive yet
//   [ RESTART ]
// The game is frozen (timeScale 0) while it is open.
public class DeathScreen : MonoBehaviour
{
    private Button lifeButton;
    private bool canRevive;

    public static DeathScreen Show(bool canRevive, Action onExtraLife, Action onRestart)
    {
        GameObject root = new GameObject("DeathScreen");
        DeathScreen screen = root.AddComponent<DeathScreen>();
        screen.canRevive = canRevive;
        screen.Build(onExtraLife, onRestart);
        Time.timeScale = 0f;
        return screen;
    }

    public void Close()
    {
        Time.timeScale = 1f;
        Destroy(gameObject);
    }

    // The ad may finish loading while the screen is open, or be used up:
    // the button is there only when the ad can really be shown
    void Update()
    {
        bool ready = canRevive && Ads.Instance != null && Ads.Instance.RewardReady;
        if (lifeButton.gameObject.activeSelf != ready) lifeButton.gameObject.SetActive(ready);
    }

    void Build(Action onExtraLife, Action onRestart)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;   // above the HUD and the pause button
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        gameObject.AddComponent<GraphicRaycaster>();

        // Background over the whole screen: also blocks clicks on the level
        Image dim = NewChild("Dim", transform).AddComponent<Image>();
        dim.color = new Color(1f, 1f, 1f, 0.75f);   // light, like the pause menu: the game's blue text stays readable
        Stretch(dim.rectTransform);

        TMP_Text title = NewText("Title", transform, Lang.T("you_died"), 90);
        title.rectTransform.anchoredPosition = new Vector2(0f, 220f);
        title.rectTransform.sizeDelta = new Vector2(1600f, 140f);

        lifeButton = NewButton("ExtraLife", Lang.T("extra_life"), new Vector2(0f, 40f), new Color(1f, 0.6f, 0.1f));
        lifeButton.onClick.AddListener(() => onExtraLife());

        Button restart = NewButton("Restart", Lang.T("restart"), new Vector2(0f, -120f), new Color(0.25f, 0.25f, 0.3f));
        restart.onClick.AddListener(() => onRestart());
    }

    Button NewButton(string name, string label, Vector2 pos, Color color)
    {
        GameObject go = NewChild(name, transform);
        Image img = go.AddComponent<Image>();
        img.color = color;
        Button b = go.AddComponent<Button>();
        b.targetGraphic = img;
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = new Vector2(760f, 120f);

        TMP_Text t = NewText("Label", go.transform, label, 52);
        Stretch(t.rectTransform);
        return b;
    }

    static TMP_Text NewText(string name, Transform parent, string text, float size)
    {
        TextMeshProUGUI t = NewChild(name, parent).AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    static GameObject NewChild(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
