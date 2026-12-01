using System;

namespace LastStand
{
    public enum GameState
    {
        Home,
        Approach,
        Playing,
        Paused,
        Victory,
        Defeat,
        Chapter,
        Escaped
    }

    public enum ZombieKind
    {
        Shambler,
        Runner,
        Brute,
        Female
    }

    [Serializable]
    public struct WaveDefinition
    {
        public string label;
        public int shamblers;
        public int runners;
        public int brutes;
        public int females;
        public float spawnInterval;
        public float speedMultiplier;
        public float healthMultiplier;

        public int TotalCount => shamblers + runners + brutes + females;
    }

    [Serializable]
    public struct RunStats
    {
        public int kills;
        public int wavesCleared;
        public float elapsed;

        public string TimeText
        {
            get
            {
                int minutes = MathfFloor(elapsed / 60f);
                int seconds = MathfFloor(elapsed % 60f);
                return minutes.ToString("00") + ":" + seconds.ToString("00");
            }
        }

        static int MathfFloor(float value)
        {
            return value >= 0f ? (int)value : -((int)(-value) + 1);
        }
    }
}
