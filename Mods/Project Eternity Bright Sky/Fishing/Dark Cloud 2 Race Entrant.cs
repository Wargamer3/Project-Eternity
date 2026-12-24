namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fish of a race as it enters it (grFISH_PARAM).
    /// </summary>
    public class DarkCloud2RaceEntrant
    {
        public const int SpeedCount = 3;

        public readonly PartyBagSlot Slot;
        public readonly string Name;

        /// <summary>
        /// Its line among the rivals of its class, or DarkCloud2RaceResult.NoRival for the player's fish.
        /// </summary>
        public readonly int RivalNumber;
        public readonly int RaceClass;
        public readonly int Tactics;
        public readonly int Lane;
        public readonly int Stamina;

        /// <summary>
        /// Its top speeds at the start, in the middle and at the end.
        /// </summary>
        public readonly int[] ArraySpeed;

        public DarkCloud2RaceEntrant(PartyBagSlot Slot, string Name, int RivalNumber, int RaceClass, int Tactics, int Lane, int Stamina)
        {
            this.Slot = Slot;
            this.Name = Name;
            this.RivalNumber = RivalNumber;
            this.RaceClass = RaceClass;
            this.Tactics = Tactics;
            this.Lane = Lane;
            this.Stamina = Stamina;
            ArraySpeed = new int[SpeedCount];
            ArraySpeed[0] = Slot.Fish.ArrayStat[(int)DarkCloud2Fish.Stats.Boost];
            ArraySpeed[1] = Slot.Fish.ArrayStat[(int)DarkCloud2Fish.Stats.Endurance];
            ArraySpeed[2] = Slot.Fish.ArrayStat[(int)DarkCloud2Fish.Stats.Tenacity];
        }

        public int Power
        {
            get
            {
                return Slot.Fish.ArrayStat[(int)DarkCloud2Fish.Stats.Battle];
            }
        }
    }
}
