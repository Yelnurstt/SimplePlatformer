using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// The SAME script is in Level1, Level2 and BossLevel.
// Only the LevelData asset is different: it says which enemies to create,
// how many coins open the exit, the time limit and the next scene.
public class LevelLoader : MonoBehaviour
{
    // Other scripts (player, exit, boss) ask the current level through this
    public static LevelLoader Instance { get; private set; }

    [SerializeField] private LevelData level;      // Level_01, Level_02 or Level_03
    [SerializeField] private TMP_Text timerText;   // "Time: 87"

    public LevelData Level => level;
    public bool IsFinished => finished;   // won or time up: no more damage

    private float timeLeft;
    private int shownSeconds = -1;   // last second written to timerText
    private bool finished;
    private string bestText = "";

    void Awake()
    {
        Instance = this;

        // Build the level from data: create every enemy at its position
        foreach (EnemySpawn spawn in level.enemies)
        {
            if (spawn.prefab != null)
                Instantiate(spawn.prefab, spawn.position, Quaternion.identity);
        }

        timeLeft = level.timeLimit;

        // Best time from save.json, e.g. "  Best: 34s"
        float best = SaveManager.Instance.GetBestTime(level.levelNumber);
        if (best > 0f)
            bestText = "  " + Lang.T("best", Mathf.CeilToInt(best));
    }

    void Update()
    {
        if (finished) return;

        timeLeft -= Time.deltaTime;

        // New text only when the shown second changes: building a string
        // every frame made garbage 60 times a second (GC, see pooling week)
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
        if (timerText != null && seconds != shownSeconds)
        {
            shownSeconds = seconds;
            timerText.text = Lang.T("time", seconds) + bestText;
        }

        if (timeLeft <= 0f)
        {
            finished = true;
            Debug.Log("Time is up!");
            AudioManager.Instance.PlayLose();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    // Called by the ExitGate (coins + exit) or by the boss (boss defeated)
    public void CompleteLevel()
    {
        if (finished) return;
        finished = true;

        Debug.Log(level.levelName + " complete!");
        AudioManager.Instance.PlayWin();

        // Save right after the level: opens the next level, keeps best time
        float timeUsed = level.timeLimit - timeLeft;
        SaveManager.Instance.LevelCompleted(level.levelNumber, timeUsed);

        StartCoroutine(WinAndLoadNext());
    }

    // Confetti on the player, 1 s to enjoy it, then the next scene
    IEnumerator WinAndLoadNext()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
            Juice.Instance.Win(player.transform.position + Vector3.up);

        yield return new WaitForSecondsRealtime(1f);

        // A natural break: the interstitial may show here (max once per 3 min),
        // then the next scene loads. Never during a level.
        if (Ads.Instance != null)
            Ads.Instance.ShowInterstitialThen(() => SceneManager.LoadScene(level.nextScene));
        else
            SceneManager.LoadScene(level.nextScene);
    }
}
