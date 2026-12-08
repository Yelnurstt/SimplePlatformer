using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// The exit portal. Which scene comes next is in the LevelData asset.
//   Locked (not all coins): gray and still. Touching it makes it flash red.
//   Open (all coins):       bright and "breathing", so the player sees it is ready.
//   Enter: the player is pulled into the middle, spins and shrinks to nothing,
//          then the level is complete (win sound, confetti, next level).
public class ExitGate : MonoBehaviour
{
    [SerializeField] private float enterTime = 0.6f;   // s: how long the pull-in takes

    private SpriteRenderer sr;
    private Vector3 baseScale;
    private PlayerController player;
    private bool entering;
    private float lockedFlash;   // s left of the red "locked" flash

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
    }

    void Update()
    {
        if (entering || player == null) return;

        bool open = player.HasAllCoins();
        float wave = (Mathf.Sin(Time.time * 4f) + 1f) * 0.5f;   // 0..1, twice a second

        if (lockedFlash > 0f)
        {
            lockedFlash -= Time.deltaTime;
            sr.color = new Color(1f, 0.45f, 0.45f);
        }
        else if (open)
        {
            sr.color = Color.Lerp(Color.white, new Color(0.65f, 1f, 1f), wave);
        }
        else
        {
            sr.color = new Color(0.55f, 0.55f, 0.65f, 0.85f);
        }

        transform.localScale = open ? baseScale * (1f + wave * 0.06f) : baseScale;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController p = other.GetComponent<PlayerController>();
        if (p == null || entering) return;

        if (!p.HasAllCoins())
        {
            lockedFlash = 0.3f;   // "not yet": collect all coins first
            return;
        }

        StartCoroutine(Enter(p));
    }

    IEnumerator Enter(PlayerController p)
    {
        entering = true;

        // The level is won now (no damage, no time-up); the next scene loads
        // after LevelLoader's 1 s wait, the pull-in fits inside it
        LevelLoader.Instance.CompleteLevel();

        // The player stops being a player: no input, no physics
        p.enabled = false;
        PlayerInput input = p.GetComponent<PlayerInput>();
        if (input != null) input.enabled = false;
        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.linearVelocity = Vector2.zero; rb.simulated = false; }

        Transform t = p.transform;
        Vector3 startPos = t.position;
        Vector3 startScale = t.localScale;
        Vector3 center = transform.position;

        for (float time = 0f; time < enterTime; time += Time.deltaTime)
        {
            float k = time / enterTime;
            float ease = k * k;   // slow at first, then faster: "sucked in"
            t.position = Vector3.Lerp(startPos, center, ease);
            t.localScale = Vector3.Lerp(startScale, Vector3.zero, ease);
            t.rotation = Quaternion.Euler(0f, 0f, -720f * ease);
            transform.localScale = baseScale * (1f + Mathf.Sin(k * Mathf.PI) * 0.25f);   // portal "gulps"
            yield return null;
        }

        t.localScale = Vector3.zero;
        transform.localScale = baseScale;
    }
}
