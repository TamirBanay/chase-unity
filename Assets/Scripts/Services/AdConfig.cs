namespace Chase
{
    /// <summary>
    /// AdMob ids from the Chase AdMob account (ids are not secrets).
    /// The app ids are always the real ones. The ad unit ids are Google's public TEST units unless the build
    /// defines CHASE_REAL_ADS, which only the store builds do (BuildScripts.AndroidBundle and IOSStore), and only while
    /// BuildScripts.StoreBuildsUseRealAds is true. During the closed test it is false, so testers see test ads too.
    /// Test builds therefore never show real ads: clicking your own real ads can get the AdMob account banned.
    /// The app ids must match AdMobSetup (which writes them into the Google Mobile Ads settings).
    /// </summary>
    public static class AdConfig
    {
#if UNITY_ANDROID
        public const string AppId = "ca-app-pub-8519040473391587~3994129324";
#if CHASE_REAL_ADS
        public const string Rewarded = "ca-app-pub-8519040473391587/7685962328";
        public const string Interstitial = "ca-app-pub-8519040473391587/5573795146";
#else
        public const string Rewarded = "ca-app-pub-3940256099942544/5224354917";      // Google test unit
        public const string Interstitial = "ca-app-pub-3940256099942544/1033173712";  // Google test unit
#endif
#else
        public const string AppId = "ca-app-pub-8519040473391587~1898128222";
#if CHASE_REAL_ADS
        public const string Rewarded = "ca-app-pub-8519040473391587/9393474860";
        public const string Interstitial = "ca-app-pub-8519040473391587/9793250918";
#else
        public const string Rewarded = "ca-app-pub-3940256099942544/1712485313";      // Google test unit
        public const string Interstitial = "ca-app-pub-3940256099942544/4411468910";  // Google test unit
#endif
#endif
    }
}
