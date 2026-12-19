namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The map parts a run of random floors is built from (the dungeon script's _SET_DUNGEON_MAP with mode 1): a map pack and its cfg, from
    /// a floor on, counted from 1, until the next run starts; and the sound set its floors load (the Demon Shaft's program 100 loads one a map
    /// pack, 106 to 110), or NoSoundSet for the dungeon's.
    /// </summary>
    public class DungeonRandomMap
    {
        public const int NoSoundSet = -1;

        public readonly int FirstFloor;
        public readonly string PartPackPath;
        public readonly string PartConfigPath;
        public readonly int SoundSet;

        public DungeonRandomMap(int FirstFloor, string PartPackPath, string PartConfigPath)
            : this(FirstFloor, PartPackPath, PartConfigPath, NoSoundSet)
        {
        }

        public DungeonRandomMap(int FirstFloor, string PartPackPath, string PartConfigPath, int SoundSet)
        {
            this.FirstFloor = FirstFloor;
            this.PartPackPath = PartPackPath;
            this.PartConfigPath = PartConfigPath;
            this.SoundSet = SoundSet;
        }
    }
}
