using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Game feel in one place: particles, screen shake, hit stop, post-processing
// switch and the FPS counter. Lives in Assets/Resources/Juice.prefab, created
// automatically before the first scene and kept between scenes (like AudioManager).
//
// Gameplay scripts only call: Juice.Instance.EnemyHit(pos), EnemyDeath(pos), ...
// Big events get big effects, small events small ones (a coin never shakes the screen).
public class Juice : MonoBehaviour
{
    public static Juice Instance { get; private set; }

    // OFF half of the before/after video: every effect checks this
    public static bool On = true;

    [Header("Particle prefabs (Looping off, Stop Action Destroy)")]
    [SerializeField] private ParticleSystem hitFx;          // sparks at an enemy / boss hit
    [SerializeField] private ParticleSystem enemyDeathFx;   // bigger burst
    [SerializeField] private ParticleSystem playerDeathFx;
    [SerializeField] private ParticleSystem coinFx;         // small gold sparkle
    [SerializeField] private ParticleSystem heartFx;        // small red sparkle
    [SerializeField] private ParticleSystem landDustFx;     // dust under the feet
    [SerializeField] private ParticleSystem winFx;          // confetti
    [SerializeField] private ParticleSystem castFx;         // magic flash at the hand when shooting

    [Header("Shake (camera offset, decays to 0)")]
    [SerializeField] private float hitShakeTime = 0.15f;
    [SerializeField] private float hitShakeStrength = 0.08f;   // m: a few pixels
    [SerializeField] private float bigShakeTime = 0.25f;
    [SerializeField] private float bigShakeStrength = 0.18f;

    [Header("Hit stop (whole game freezes)")]
    [SerializeField] private float hitStopTime = 0.05f;        // s, real time

    private bool frozen;
    private TMP_Text fpsLabel;
    private float fpsTimer;
    private int fpsFrames;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateOnStart()
    {
        Juice prefab = Resources.Load<Juice>("Juice");
        if (prefab == null)
        {
            Debug.LogError("Assets/Resources/Juice.prefab is missing");
            return;
        }
        Instantiate(prefab);
    }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        Application.targetFrameRate = 60;   // phones run at 30 FPS by default
        CreateFpsCounter();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // A hit stop never survives a scene change
        if (frozen) { frozen = false; StopAllCoroutines(); }

        // Shake works on the scene camera
        Camera cam = Camera.main;
        if (cam != null && cam.GetComponent<CameraShake>() == null)
            cam.gameObject.AddComponent<CameraShake>();

        ApplyVolume();
    }

    // ---------- game events ----------

    public void EnemyHit(Vector3 pos)
    {
        if (!On) return;
        Spawn(hitFx, pos);
        Shake(hitShakeTime, hitShakeStrength);
        HitStop(hitStopTime);
    }

    public void EnemyDeath(Vector3 pos)
    {
        if (!On) return;
        Spawn(enemyDeathFx, pos);
        Shake(bigShakeTime, bigShakeStrength);
        HitStop(hitStopTime * 1.5f);
    }

    public void PlayerHurt()
    {
        if (!On) return;
        Shake(hitShakeTime, hitShakeStrength);
    }

    public void PlayerDeath(Vector3 pos)
    {
        if (!On) return;
        Spawn(playerDeathFx, pos);
        Shake(bigShakeTime, bigShakeStrength);
    }

    public void Coin(Vector3 pos) { if (On) Spawn(coinFx, pos); }
    public void Heart(Vector3 pos) { if (On) Spawn(heartFx, pos); }
    public void Land(Vector3 feet) { if (On) Spawn(landDustFx, feet); }
    public void Win(Vector3 pos) { if (On) Spawn(winFx, pos); }
    public void Cast(Vector3 pos) { if (On) Spawn(castFx, pos); }

    // ---------- tools ----------

    void Spawn(ParticleSystem prefab, Vector3 pos)
    {
        if (prefab == null) return;
        pos.z = 0f;
        // From the pool: Play On Awake starts the burst again every time
        // it is switched on; PooledFx gives it back when the burst ends
        GameObject fx = Pool.Get(prefab.gameObject, pos, Quaternion.identity);
        if (!fx.TryGetComponent(out PooledFx _))
            fx.AddComponent<PooledFx>();
    }

    void Shake(float time, float strength)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        CameraShake shake = cam.GetComponent<CameraShake>();
        if (shake != null) shake.Shake(time, strength);
    }

    void HitStop(float seconds)
    {
        // Already frozen, or the pause menu is open: do nothing
        if (frozen || PauseMenu.IsPaused || Time.timeScale == 0f) return;
        StartCoroutine(HitStopRoutine(seconds));
    }

    IEnumerator HitStopRoutine(float seconds)
    {
        frozen = true;
        Time.timeScale = 0f;
        // Real time: WaitForSeconds would wait forever with timeScale 0
        yield return new WaitForSecondsRealtime(seconds);
        frozen = false;
        // Pause pressed during the freeze? Then the pause menu owns the time.
        if (!PauseMenu.IsPaused)
            Time.timeScale = 1f;
    }

    // ---------- before / after switch ----------

    public void Toggle()
    {
        On = !On;
        ApplyVolume();
    }

    void ApplyVolume()
    {
        // Post-processing is the Global Volume in each level
        Volume volume = FindAnyObjectByType<Volume>();
        if (volume != null) volume.enabled = On;
        if (fpsLabel != null) fpsLabel.color = On ? Color.white : new Color(1f, 0.6f, 0.6f);
    }

    // ---------- FPS counter (tap it = effects ON / OFF) ----------

    void Update()
    {
        if (fpsLabel == null) return;
        fpsFrames++;
        fpsTimer += Time.unscaledDeltaTime;   // real time: correct during hit stop
        if (fpsTimer < 0.5f) return;          // new text twice a second
        // Pool numbers: "new" grows only at the start, then "reused" grows with every shot
        fpsLabel.text = Mathf.RoundToInt(fpsFrames / fpsTimer) + " FPS · FX " + (On ? "ON" : "OFF")
            + "\n<size=60%>pool: new " + Pool.Created + " · reused " + Pool.Reused + "</size>";
        fpsFrames = 0;
        fpsTimer = 0f;
    }

    void CreateFpsCounter()
    {
        // Small overlay at the top center: never over the joystick or the buttons
        GameObject canvasGo = new GameObject("FpsCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;
        canvasGo.AddComponent<GraphicRaycaster>();

        GameObject buttonGo = new GameObject("FpsButton");
        buttonGo.transform.SetParent(canvasGo.transform, false);
        RectTransform rt = buttonGo.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -12f);
        rt.sizeDelta = new Vector2(360f, 80f);
        Image bg = buttonGo.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.45f);
        Button button = buttonGo.AddComponent<Button>();
        button.onClick.AddListener(Toggle);

        GameObject textGo = new GameObject("Text");
        textGo.transform.SetParent(buttonGo.transform, false);
        RectTransform trt = textGo.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;
        fpsLabel = textGo.AddComponent<TextMeshProUGUI>();
        fpsLabel.fontSize = 32;
        fpsLabel.alignment = TextAlignmentOptions.Center;
        fpsLabel.raycastTarget = false;
        fpsLabel.text = "FPS";
    }
}
