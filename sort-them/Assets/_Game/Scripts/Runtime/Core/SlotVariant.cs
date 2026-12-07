namespace SortThem
{
    public static class SlotVariant
    {
#if UNITY_EDITOR
        public const string EditorKey = "SortThem.SlotReels";
#if UNITY_PS4 || UNITY_PS5
        const bool PlatformDefault = true;
#else
        const bool PlatformDefault = false;
#endif
        public static bool Reels => UnityEditor.EditorPrefs.GetBool(EditorKey, PlatformDefault);
#elif UNITY_PS4 || UNITY_PS5
        public static bool Reels => true;
#else
        public static bool Reels => false;
#endif
    }
}
