using System;
using System.Collections;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// What the game needs from an ad network. AdMobAds is the real one (needs CHASE_ADMOB);
    /// FakeAds stands in everywhere else, so the game plays the same in the editor.
    /// </summary>
    public interface IAdsService
    {
        /// <summary>A rewarded ad is loaded and can show right now.</summary>
        bool RewardedReady { get; }

        /// <summary>An interstitial ad is loaded and can show right now.</summary>
        bool InterstitialReady { get; }

        /// <summary>Show a rewarded ad. Calls done(true) only if the player watched it to the end.</summary>
        void ShowRewarded(Action<bool> done);

        /// <summary>Show an interstitial ad. Calls done() when it closes or fails, so the game always carries on.</summary>
        void ShowInterstitial(Action done);

        /// <summary>The law where the player lives requires a way to change their ad consent (shows a Privacy button).</summary>
        bool PrivacyOptionsRequired { get; }

        /// <summary>Open the ad network's consent form so the player can change their choice.</summary>
        void ShowPrivacyOptions();
    }

    /// <summary>Stand-in used during development: shows a 3-second countdown instead of an ad.</summary>
    public class FakeAds : MonoBehaviour, IAdsService
    {
        public UIManager ui;

        public bool RewardedReady => true;
        public bool InterstitialReady => true;
        public bool PrivacyOptionsRequired => false;
        public void ShowPrivacyOptions() { }

        public void ShowRewarded(Action<bool> done) => StartCoroutine(Run(true, () => done(true)));
        public void ShowInterstitial(Action done) => StartCoroutine(Run(false, done));

        IEnumerator Run(bool rewarded, Action done)
        {
            for (int n = 3; n > 0; n--)
            {
                ui.ShowAd(n, rewarded);
                yield return new WaitForSecondsRealtime(1f);
            }
            done();
        }
    }
}
