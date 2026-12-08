using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

// All ads in one place (AdMob, Google Mobile Ads plugin).
//
// Our rules (Assignment 14-15, part A):
//   Banner        only in the main menu and on the win screen, never in a level
//   Interstitial  only between levels (after the win), at most once per 3 minutes
//   Rewarded      the player CHOOSES it on the death screen: "+1 life (ad)".
//                 The life is given ONLY in the reward callback = the ad was
//                 watched to the end. Closing the ad early gives nothing.
//
// Order at launch: consent (UMP) first, then MobileAds.Initialize, then loads.
// Only Google's TEST ad units are used (they start with ca-app-pub-3940256099942544).
public class Ads : MonoBehaviour
{
    public static Ads Instance { get; private set; }

#if UNITY_ANDROID
    const string BannerId   = "ca-app-pub-3940256099942544/6300978111";
    const string InterId    = "ca-app-pub-3940256099942544/1033173712";
    const string RewardedId = "ca-app-pub-3940256099942544/5224354917";
#else   // iOS and the Editor
    const string BannerId   = "ca-app-pub-3940256099942544/2934735716";
    const string InterId    = "ca-app-pub-3940256099942544/4411468910";
    const string RewardedId = "ca-app-pub-3940256099942544/1712485313";
#endif

    const float FullScreenGap = 180f;   // s: at least 3 minutes between full-screen ads

    private bool started;                // MobileAds is initialized
    private volatile bool consentDone;   // set by the UMP callback (may come on another thread)
    private bool consentChecked;         // TryStartAds already ran once
    private BannerView banner;
    private InterstitialAd inter;
    private RewardedAd rewarded;
    private float lastFullScreenAd;      // realtime of the last full-screen ad (0 = launch)
    private Action afterInterstitial;    // what to do when the interstitial closes

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateOnStart()
    {
        GameObject go = new GameObject("Ads");
        DontDestroyOnLoad(go);
        go.AddComponent<Ads>();
    }

    void Awake()
    {
        Instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // ---------- consent, then start ----------

    void Start()
    {
        // Every launch, before any ad request. In the EEA, UK and Switzerland
        // this shows Google's consent form; elsewhere nothing is shown.
        Debug.Log("Ads: checking consent");
        ConsentInformation.Update(new ConsentRequestParameters(), (FormError updateError) =>
        {
            if (updateError != null)
            {
                Debug.LogWarning("Consent update failed: " + updateError.Message);
                consentDone = true;
                return;
            }
            ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
            {
                if (formError != null) Debug.LogWarning("Consent form: " + formError.Message);
                consentDone = true;
            });
        });
    }

    // MobileAdsEventExecutor only runs after MobileAds.Initialize, so it cannot
    // carry the consent callback (on iPhone it never fired). We poll a flag here
    // instead. If the callback never comes, we stop waiting after 8 s.
    void Update()
    {
        if (consentChecked) return;
#if UNITY_EDITOR
        if (Time.realtimeSinceStartup > 3f) consentDone = true;   // no real form in the Editor
#endif
        if (consentDone || Time.realtimeSinceStartup > 8f) TryStartAds();
    }

    void TryStartAds()
    {
        if (consentChecked) return;
        consentChecked = true;
        bool allowed = ConsentInformation.CanRequestAds();
#if UNITY_EDITOR
        allowed = true;   // the Editor shows placeholder ads only, no real data
#endif
        Debug.Log("Ads: consent done, can request ads = " + allowed);
        if (!allowed || started) return;
        started = true;

        MobileAds.Initialize((InitializationStatus status) =>
        {
            // Callbacks can come on another thread: touch Unity objects in Update only
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.Log("Ads: MobileAds initialized");
                LoadInterstitial();
                LoadRewarded();
                UpdateBanner(SceneManager.GetActiveScene().name);
            });
        });
    }

    // Settings -> "Privacy options": only needed where the law requires it (EEA)
    public bool PrivacyOptionsRequired =>
        ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

    public void ShowPrivacyOptions()
    {
        ConsentForm.ShowPrivacyOptionsForm((FormError error) =>
        {
            if (error != null) Debug.LogWarning("Privacy options: " + error.Message);
        });
    }

    // ---------- banner: menus only ----------

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateBanner(scene.name);
    }

    void UpdateBanner(string sceneName)
    {
        bool menu = sceneName == "MainMenu" || sceneName == "WinScreen";

        if (!menu || !started)
        {
            if (banner != null) { banner.Destroy(); banner = null; }   // never over the joystick or HUD
            return;
        }
        if (banner != null) return;

        banner = new BannerView(BannerId, AdSize.Banner, AdPosition.Bottom);
        banner.LoadAd(new AdRequest());
    }

    // ---------- interstitial: between levels, 3 min apart ----------

    void LoadInterstitial()
    {
        if (inter != null) { inter.Destroy(); inter = null; }

        InterstitialAd.Load(InterId, new AdRequest(), (InterstitialAd ad, LoadAdError error) =>
        {
            if (error != null) { Debug.LogWarning("Interstitial not loaded: " + error); return; }
            inter = ad;
            Debug.Log("Ads: interstitial loaded");
            inter.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(InterstitialDone);
            inter.OnAdFullScreenContentFailed += (AdError e) => MobileAdsEventExecutor.ExecuteInUpdate(InterstitialDone);
        });
    }

    // Called by LevelLoader after a win, instead of loading the next scene directly.
    // If no ad is shown, the next scene loads at once.
    public void ShowInterstitialThen(Action next)
    {
        bool cooledDown = Time.realtimeSinceStartup - lastFullScreenAd >= FullScreenGap;

        if (started && cooledDown && inter != null && inter.CanShowAd())
        {
            lastFullScreenAd = Time.realtimeSinceStartup;
            afterInterstitial = next;
            inter.Show();
        }
        else
        {
            next();
        }
    }

    void InterstitialDone()
    {
        Action next = afterInterstitial;
        afterInterstitial = null;
        LoadInterstitial();   // get the next one ready
        next?.Invoke();
    }

    // ---------- rewarded: +1 life on the death screen ----------

    void LoadRewarded()
    {
        if (rewarded != null) { rewarded.Destroy(); rewarded = null; }

        RewardedAd.Load(RewardedId, new AdRequest(), (RewardedAd ad, LoadAdError error) =>
        {
            if (error != null) { Debug.LogWarning("Rewarded not loaded: " + error); return; }
            rewarded = ad;
            Debug.Log("Ads: rewarded loaded");
            rewarded.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(LoadRewarded);
            rewarded.OnAdFullScreenContentFailed += (AdError e) => MobileAdsEventExecutor.ExecuteInUpdate(LoadRewarded);
        });
    }

    // The "+1 life" button is visible only when this is true
    public bool RewardReady => rewarded != null && rewarded.CanShowAd();

    public void ShowRewarded(Action giveReward)
    {
        if (!RewardReady) return;
        lastFullScreenAd = Time.realtimeSinceStartup;

        rewarded.Show((Reward reward) =>
        {
            // The ONLY place where the reward is given: the ad was watched to the end
            MobileAdsEventExecutor.ExecuteInUpdate(giveReward);
        });
    }
}
