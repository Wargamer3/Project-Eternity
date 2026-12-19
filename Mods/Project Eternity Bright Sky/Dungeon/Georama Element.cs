namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One element of a georama part (EDIT_CHIP_ATTACH_DATA): the Atla piece that completes it (an element number, or from 40 a villager),
    /// the slot of the same part that must be set first, the model objects it shows (names[0], space separated; a '-' before a name shows the
    /// object while the element is missing, a '*' only while it is set) and the villager it brings, -1 for none.
    /// </summary>
    public class GeoramaElement
    {
        public const int NoElement = -1;
        public const int NoVillager = -1;

        /// <summary>
        /// The first villager chip: an element from 40 is a person, whose objects EdPartsObjectOnOff leaves alone (it reads ids below 36).
        /// </summary>
        public const int FirstVillagerId = 40;
        public const int ObjectElementLimit = 36;

        /// <summary>
        /// GetElementObjName's prefixes: '-' shows the object while the element is missing; '*' takes only the object's own mesh away while it
        /// is missing (draw_flag 0), its children staying.
        /// </summary>
        public const char InvertPrefix = '-';
        public const char OwnOnlyPrefix = '*';

        public readonly int Id;
        public readonly int RequiredElement;
        public readonly string ObjectNames;
        public readonly int VillagerNumber;

        /// <summary>
        /// names[1] to names[3]: the objects of the house's interiors (EdPartsObjectOnOff with mode EdInteriorJumpID + 1), the first for the
        /// interior of its MAPJUMP 0, as Norune's "door2 -door1" opens the inner door once the hut is set.
        /// </summary>
        public readonly string[] ArrayInteriorObjectNames;
        public const int InteriorNameCount = 3;

        public GeoramaElement(int Id, int RequiredElement, string ObjectNames, int VillagerNumber)
            : this(Id, RequiredElement, ObjectNames, VillagerNumber, new string[0])
        {
        }

        public GeoramaElement(int Id, int RequiredElement, string ObjectNames, int VillagerNumber, string[] ArrayInteriorObjectNames)
        {
            this.ArrayInteriorObjectNames = new string[InteriorNameCount];
            for (int N = 0; N < InteriorNameCount; ++N)
            {
                this.ArrayInteriorObjectNames[N] = string.Empty;
                if (N < ArrayInteriorObjectNames.Length)
                {
                    this.ArrayInteriorObjectNames[N] = ArrayInteriorObjectNames[N];
                }
            }

            this.Id = Id;
            this.RequiredElement = RequiredElement;
            this.ObjectNames = ObjectNames;
            this.VillagerNumber = VillagerNumber;
        }

        public static GeoramaElement CreateEmpty()
        {
            return new GeoramaElement(NoElement, NoElement, string.Empty, NoVillager);
        }

        public bool IsUsed
        {
            get
            {
                return Id >= 0;
            }
        }

        /// <summary>
        /// Whether its objects are the part's own (EdPartsObjectOnOff skips the villagers).
        /// </summary>
        public bool HasObjects
        {
            get
            {
                return Id >= 0 && Id < ObjectElementLimit;
            }
        }
    }
}
