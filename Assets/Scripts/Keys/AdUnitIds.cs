namespace Keys
{
    internal static class AdUnitIds
    {
#if UNITY_ANDROID && !UNITY_EDITOR && !DEVELOPMENT_BUILD
        public const bool IsTest = false;
        public const string Interstitial = "ca-app-pub-4708991160900195/1593992855";
        public const string Rewarded = "ca-app-pub-4708991160900195/8130269787";
#else
        public const bool IsTest = true;
#if UNITY_IOS
        public const string Interstitial = "ca-app-pub-3940256099942544/4411468910";
        public const string Rewarded = "ca-app-pub-3940256099942544/1712485313";
#else
        public const string Interstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string Rewarded = "ca-app-pub-3940256099942544/5224354917";
#endif
#endif
    }
}
