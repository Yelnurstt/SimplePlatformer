using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Main menu in the same style as the levels.
//
// World (behind the UI): the level ground (grass + dirt), bushes, flowers,
// the player, a slime and the portal, with small idle animations
// (player breathes, coins float, portal pulses like the open ExitGate).
//
// UI: every button, label and slider gets the game colours:
// warm yellow buttons with a dark purple outline (like the store art),
// white titles with a purple outline, cyan slider fill (like the magic).
// Done in code, so buttons made at runtime (languages, privacy) match too.
public class MenuDecor : MonoBehaviour
{
    [Header("Ground")]
    [SerializeField] private Sprite dirt;
    [SerializeField] private Sprite grass;
    [SerializeField] private float groundTop = -4.1f;   // world y; the buttons end above this

    [Header("Scene")]
    [SerializeField] private Sprite player;
    [SerializeField] private Sprite portal;
    [SerializeField] private Sprite slime;
    [SerializeField] private Sprite coin;
    [SerializeField] private Sprite bush;
    [SerializeField] private Sprite flowers;
    [SerializeField] private Sprite rock;

    public static readonly Color Ink = new Color(0.16f, 0.12f, 0.31f);      // dark purple outline
    public static readonly Color Gold = new Color(1f, 0.80f, 0.27f);        // main buttons
    public static readonly Color Cream = new Color(1f, 0.96f, 0.86f);       // small buttons
    public static readonly Color Magic = new Color(0.35f, 0.85f, 1f);       // slider fill, like the cast effect

    private Transform playerT, portalT;
    private readonly List<Transform> coins = new List<Transform>();
    private Vector3 playerScale, portalScale;

    void Awake()
    {
        BuildWorld();
    }

    IEnumerator Start()
    {
        yield return null;   // MainMenuUI.Start has made the language and privacy buttons now
        StyleUI();
    }

    // ---------- world ----------

    void BuildWorld()
    {
        float width = 26f;   // wider than any phone screen at camera size 5

        SpriteRenderer d = Make("MenuDirt", dirt, new Vector2(0f, groundTop - 0.6f), -5);
        d.drawMode = SpriteDrawMode.Tiled;
        d.size = new Vector2(width, 1.6f);

        SpriteRenderer g = Make("MenuGrass", grass, new Vector2(0f, groundTop + 0.08f), -4);
        g.drawMode = SpriteDrawMode.Tiled;
        g.size = new Vector2(width, 0.4f);

        float floor = groundTop + 0.2f;   // where things stand (top of the grass)
        Stand("Bush", bush, -9.3f, floor, 1.0f, -3);
        Stand("Flowers", flowers, -5.6f, floor, 0.8f, -3);
        Stand("Rock", rock, -4.6f, floor, 0.6f, -3);
        Stand("Bush", bush, 9.6f, floor, 0.9f, -3);
        Stand("Flowers", flowers, 5.9f, floor, 0.6f, -3);

        playerT = Stand("MenuPlayer", player, -7.3f, floor, 1.3f, 0).transform;
        Stand("MenuSlime", slime, 4.8f, floor, 0.6f, 0).flipX = true;
        portalT = Stand("MenuPortal", portal, 7.6f, floor, 1.0f, -1).transform;

        playerScale = playerT.localScale;
        portalScale = portalT.localScale;

        float[,] coinPos = { { -6.6f, 2.6f }, { -7.6f, 1.6f }, { 6.6f, 2.6f }, { 7.6f, 1.6f } };
        for (int i = 0; i < coinPos.GetLength(0); i++)
            coins.Add(Make("MenuCoin", coin, new Vector2(coinPos[i, 0], coinPos[i, 1]), 0, 0.45f).transform);
    }

    SpriteRenderer Make(string name, Sprite sprite, Vector2 pos, int order, float scale = 1f)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    // Puts the bottom of the picture on the ground (works for any pivot)
    SpriteRenderer Stand(string name, Sprite sprite, float x, float floor, float scale, int order)
    {
        SpriteRenderer sr = Make(name, sprite, Vector2.zero, order, scale);
        float bottom = sr.bounds.min.y - sr.transform.position.y;
        sr.transform.position = new Vector3(x, floor - bottom, 0f);
        return sr;
    }

    void Update()
    {
        float t = Time.unscaledTime;

        // Player "breathes" (squash like the shoot pose, but slow)
        if (playerT != null)
            playerT.localScale = new Vector3(playerScale.x * (1f + 0.03f * Mathf.Sin(t * 3f)),
                                             playerScale.y * (1f - 0.03f * Mathf.Sin(t * 3f)), 1f);

        // Portal pulses like the open ExitGate
        if (portalT != null)
            portalT.localScale = portalScale * (1f + 0.04f * Mathf.Sin(t * 4f));

        // Coins float up and down
        for (int i = 0; i < coins.Count; i++)
        {
            Vector3 p = coins[i].position;
            p.y += Mathf.Sin(t * 2.5f + i) * 0.004f;
            coins[i].position = p;
        }
    }

    // ---------- UI ----------

    void StyleUI()
    {
        // The menu canvas of THIS scene (the FPS label has its own canvas that lives in every scene)
        Canvas canvas = null;
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.gameObject.scene == gameObject.scene && c.isRootCanvas) canvas = c;
        if (canvas == null) return;

        foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            bool onButton = text.GetComponentInParent<Button>(true) != null;
            if (onButton)
            {
                text.color = Ink;
                text.fontStyle |= FontStyles.Bold;
            }
            else
            {
                // Titles and labels: white with a purple outline, like the store art.
                // The font material itself is dark blue (face colour), so change the
                // face colour on this text's own copy of the material too.
                text.color = Color.white;
                text.fontStyle |= FontStyles.Bold;
                text.fontMaterial.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
                text.outlineColor = Ink;
                text.outlineWidth = 0.25f;
                text.textWrappingMode = TextWrappingModes.NoWrap;   // "Дыбыстар" stays on one line
            }
        }

        foreach (Button b in canvas.GetComponentsInChildren<Button>(true))
        {
            bool big = b.name.StartsWith("Level");
            Image img = b.GetComponent<Image>();
            if (img != null) img.color = Color.white;   // the tint comes from the ColorBlock

            ColorBlock c = b.colors;
            c.normalColor = big ? Gold : Cream;
            c.highlightedColor = Color.Lerp(c.normalColor, Color.white, 0.35f);
            c.selectedColor = c.normalColor;
            c.pressedColor = Color.Lerp(c.normalColor, Ink, 0.25f);
            c.disabledColor = new Color(0.62f, 0.62f, 0.70f, 0.9f);   // locked level
            c.colorMultiplier = 1f;
            b.colors = c;

            Outline line = b.gameObject.AddComponent<Outline>();
            line.effectColor = Ink;
            line.effectDistance = new Vector2(5f, -5f);

            Shadow drop = b.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.45f);
            drop.effectDistance = new Vector2(0f, -10f);

            if (big) b.gameObject.AddComponent<MenuButtonBob>();
        }

        foreach (Slider s in canvas.GetComponentsInChildren<Slider>(true))
        {
            if (s.fillRect != null) s.fillRect.GetComponent<Image>().color = Magic;
            if (s.handleRect != null)
            {
                Image h = s.handleRect.GetComponent<Image>();
                h.color = Gold;
                Outline o = h.gameObject.AddComponent<Outline>();
                o.effectColor = Ink;
                o.effectDistance = new Vector2(3f, -3f);
            }
            Transform bg = s.transform.Find("Background");
            if (bg != null) bg.GetComponent<Image>().color = new Color(Ink.r, Ink.g, Ink.b, 0.75f);
        }

        // "Delete all progress?" panel: dark purple instead of black
        Transform panel = canvas.transform.Find("ConfirmPanel");
        if (panel != null && panel.TryGetComponent(out Image p))
            p.color = new Color(Ink.r, Ink.g, Ink.b, 0.9f);
    }
}
