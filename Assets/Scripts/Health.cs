using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

// Player HP. Max HP and invincible time come from the Player_Stats asset.
// Current HP lives here, on the player, not in the asset.
public class Health : MonoBehaviour
{
    [Header("Data")]
    public PlayerStats stats;

    [Header("UI and sound")]
    public TMP_Text hpText;
    public AudioClip hurtSound;
    public float blinkInterval = 0.2f; // s: blink speed while invincible (visual only)

    private int hp;
    private bool invincible = false;
    private SpriteRenderer sr;
    private bool revived;              // the +1 life was already used in this try
    private DeathScreen deathScreen;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        hp = stats.maxHp;
    }

    void Start()
    {
        UpdateHPText();
    }

    public void TakeDamage(int damage)
    {
        if (invincible || hp <= 0) return;
        if (LevelLoader.Instance != null && LevelLoader.Instance.IsFinished) return;   // level already won

        hp -= damage;
        UpdateHPText();
        Debug.Log("HP: " + hp);

        if (hurtSound != null)
        {
            AudioManager.Instance.PlaySfx(hurtSound, 0.8f);
        }

        if (hp <= 0)
        {
            AudioManager.Instance.PlayDeath();   // death + lose sound, they survive the reload
            Juice.Instance.PlayerDeath(transform.position);
            StartCoroutine(DieAndRestart());
        }
        else
        {
            Juice.Instance.PlayerHurt();
            StartCoroutine(Invincibility());
        }
    }

    // Hide the player for 0.7 s so the death burst can be seen,
    // then the death screen: "+1 life (ad)" or restart.
    IEnumerator DieAndRestart()
    {
        sr.enabled = false;
        GetComponent<PlayerController>().enabled = false;
        GetComponent<Rigidbody2D>().simulated = false;
        yield return new WaitForSeconds(0.7f);

        // One extra life per try, so the ad cannot make the level endless
        deathScreen = DeathScreen.Show(!revived, WatchAdForLife, RestartScene);
    }

    void WatchAdForLife()
    {
        // Revive is passed as the reward: Ads calls it ONLY after the full ad
        Ads.Instance.ShowRewarded(Revive);
    }

    // The reward: back with 1 HP at the same place, blinking (invincible) for a moment
    void Revive()
    {
        revived = true;
        if (deathScreen != null) deathScreen.Close();

        hp = 1;
        UpdateHPText();
        sr.enabled = true;
        GetComponent<PlayerController>().enabled = true;
        GetComponent<Rigidbody2D>().simulated = true;
        StartCoroutine(Invincibility());
    }

    void RestartScene()
    {
        if (deathScreen != null) deathScreen.Close();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Heal(int amount)
    {
        hp = Mathf.Min(stats.maxHp, hp + amount);
        UpdateHPText();
        Debug.Log("HP after healing: " + hp);
    }

    IEnumerator Invincibility()
    {
        invincible = true;
        float time = 0f;

        while (time < stats.invincibleTime)
        {
            sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(blinkInterval);
            time += blinkInterval;
        }

        sr.enabled = true;
        invincible = false;
    }

    void UpdateHPText()
    {
        if (hpText != null)
        {
            hpText.text = Lang.T("hp", hp, stats.maxHp);
        }
    }
}
