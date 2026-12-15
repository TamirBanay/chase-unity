namespace Chase
{
    /// <summary>
    /// AdMob ids. These are Google's public TEST ids: they always show test ads and never pay.
    /// Before release, replace them with the ids from your own AdMob account (they are not secrets).
    /// The app ids also go in Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset.
    /// </summary>
    public static class AdConfig
    {
#if UNITY_ANDROID
        public const string AppId = "ca-app-pub-3940256099942544~3347511713";
        public const string Rewarded = "ca-app-pub-3940256099942544/5224354917";
        public const string Interstitial = "ca-app-pub-3940256099942544/1033173712";
#else
        public const string AppId = "ca-app-pub-3940256099942544~1458002511";
        public const string Rewarded = "ca-app-pub-3940256099942544/1712485313";
        public const string Interstitial = "ca-app-pub-3940256099942544/4411468910";
#endif
    }
}
