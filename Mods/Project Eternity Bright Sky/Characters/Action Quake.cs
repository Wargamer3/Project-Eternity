namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The dungeon's camera quake (DNG_BATTLE_AREA's quake_power, quake_step and quake_count), one for the floor: the player's and the monsters'
    /// _CAMERA_QUAKE start it at a power that falls to nothing over its ticks, and the camera's follow point goes up and down by that power on
    /// alternate ticks while it runs (ApplyQuake). It counts down at the start of each tick, before the scripts run.
    /// </summary>
    public class ActionQuake
    {
        public float Power;
        public float PowerStep;
        public int Count;

        public ActionQuake()
        {
            Clear();
        }

        public void Clear()
        {
            Power = 0f;
            PowerStep = 0f;
            Count = 0;
        }

        /// <summary>
        /// _CAMERA_QUAKE(power, ticks).
        /// </summary>
        public void Start(float StartPower, int Ticks)
        {
            Power = StartPower;
            PowerStep = Power / Ticks;
            Count = Ticks;
        }

        public void Step()
        {
            if (Count > 0)
            {
                Power -= PowerStep;
                --Count;
            }
        }

        /// <summary>
        /// ApplyQuake: how far the camera's follow point goes up (down when negative) this tick.
        /// </summary>
        public float GetLift()
        {
            if (Count <= 0)
            {
                return 0f;
            }

            if (Count % 2 != 0)
            {
                return Power;
            }

            return -Power;
        }
    }
}
