using Zuppi.Rules;

namespace Zuppi.Saves
{
    // Option IDs from the picker. No name or other personal detail.
    public struct AvatarChoice
    {
        public string Skin;
        public string Style;
        public string Hair;
        public string Outfit;
    }

    public struct Preferences
    {
        public int TextSize;
        public bool LargeControls;
        public int CameraSpeed;
        public bool ReducedEffects;
        // Each level runs from 0, off, to 10.
        public int MusicVolume;
        public int EffectsVolume;
        public int VoiceVolume;
        // Speak each new line on the board without being asked.
        public bool ReadAloud;
        // Tap a place to walk there. The stick still works.
        public bool TapToWalk;
        // Light up the words on the board while they are spoken, and write any that are only heard.
        public bool Subtitles;
        // Fewer buttons and a still forest.
        public bool SimpleScreen;

        public static Preferences Default => new Preferences
        {
            CameraSpeed = 1, MusicVolume = 6, EffectsVolume = 7, VoiceVolume = 10, ReadAloud = true, Subtitles = true
        };
    }

    // Everything needed to return to the forest. The generation orders the two save slots.
    public struct GameSnapshot
    {
        public long Generation;
        public AvatarChoice? Avatar;
        public Preferences Preferences;
        public string Landmark;
        public BridgeRecord Bridge;
        public TreasureRecord Treasure;

        public static GameSnapshot New => new GameSnapshot
        {
            Preferences = Preferences.Default,
            Bridge = new BridgeSession().Record,
            Treasure = TreasureSession.NewRecord
        };
    }
}
