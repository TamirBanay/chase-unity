using System;
using System.Collections;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// What the game needs from an ad network. Later, write a LevelPlayAds or AdMobAds class
    /// that implements this, and swap it in inside GameManager.Awake. Nothing else changes.
    /// </summary>
    public interface IAdsService
    {
        /// <summary>Show a rewarded ad. Calls done(true) if the player watched it to the end.</summary>
        void ShowRewarded(Action<bool> done);
    }

    /// <summary>Stand-in used during development: shows a 3-second countdown instead of an ad.</summary>
    public class FakeAds : MonoBehaviour, IAdsService
    {
        public UIManager ui;

        public void ShowRewarded(Action<bool> done) => StartCoroutine(Run(done));

        IEnumerator Run(Action<bool> done)
        {
            for (int n = 3; n > 0; n--)
            {
                ui.ShowAd(n);
                yield return new WaitForSecondsRealtime(1f);
            }
            done(true);
        }
    }
}
