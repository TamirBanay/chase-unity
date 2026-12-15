#if CHASE_ADMOB
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// Google AdMob rewarded and interstitial ads. Compiled only with the CHASE_ADMOB define and the
    /// Google Mobile Ads plugin installed. First asks Google's consent tool (UMP), which shows a consent
    /// form where the law requires one (EEA, UK, Switzerland); ads load only once consent allows it.
    /// Keeps one ad of each kind loaded, and reloads after each show.
    /// </summary>
    public class AdMobAds : MonoBehaviour, IAdsService
    {
        RewardedAd rewarded;
        InterstitialAd interstitial;
        float retryRewarded, retryInterstitial;
        bool started;

        public bool RewardedReady => rewarded != null && rewarded.CanShowAd();
        public bool InterstitialReady => interstitial != null && interstitial.CanShowAd();

        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        void Start()
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            // ask for consent first (the form only shows where it is required), then start the ads
            ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            {
                if (updateError != null) Debug.LogWarning("Consent update failed: " + updateError.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null) Debug.LogWarning("Consent form failed: " + formError.Message);
                    StartAds();
                });
            });
            StartAds(); // consent from an earlier session may already allow ads
        }

        void StartAds()
        {
            if (started || !ConsentInformation.CanRequestAds()) return;
            started = true;
            MobileAds.Initialize(_ => { LoadRewarded(); LoadInterstitial(); });
        }

        public void ShowPrivacyOptions() =>
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.LogWarning("Privacy options failed: " + error.Message);
                StartAds();
            });

        void Update()
        {
            // a failed load tries again after a short wait
            if (retryRewarded > 0f && (retryRewarded -= Time.unscaledDeltaTime) <= 0f) LoadRewarded();
            if (retryInterstitial > 0f && (retryInterstitial -= Time.unscaledDeltaTime) <= 0f) LoadInterstitial();
        }

        void LoadRewarded()
        {
            rewarded?.Destroy();
            rewarded = null;
            RewardedAd.Load(AdConfig.Rewarded, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null) { retryRewarded = 30f; return; }
                rewarded = ad;
            });
        }

        void LoadInterstitial()
        {
            interstitial?.Destroy();
            interstitial = null;
            InterstitialAd.Load(AdConfig.Interstitial, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null) { retryInterstitial = 30f; return; }
                interstitial = ad;
            });
        }

        public void ShowRewarded(Action<bool> done)
        {
            if (!RewardedReady) { done(false); return; }
            bool earned = false, finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                done(earned);
                LoadRewarded();
            }
            rewarded.OnAdFullScreenContentClosed += Finish;
            rewarded.OnAdFullScreenContentFailed += _ => Finish();
            rewarded.Show(_ => earned = true);
        }

        public void ShowInterstitial(Action done)
        {
            if (!InterstitialReady) { done(); return; }
            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                done();
                LoadInterstitial();
            }
            interstitial.OnAdFullScreenContentClosed += Finish;
            interstitial.OnAdFullScreenContentFailed += _ => Finish();
            interstitial.Show();
        }
    }
}
#endif
