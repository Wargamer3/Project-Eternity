namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The restriction a floor places on the party (CUserStatus::res_limit_zone_current, ResLimitZone): one character only, no weapon change,
    /// or thirst five times as fast. A dungeon's event script sets it as the floor loads (_SET_LIMMIT_ZONE, _SET_RES_LIMMIT_ZONE), and every
    /// map load clears it first (_LOAD_DUNGEON_MAP2).
    /// </summary>
    public static class DungeonLimitZone
    {
        public enum LimitZones { None = -1, Toan = 0, Xiao = 1, Goro = 2, Ruby = 3, Ungaga = 4, Osmond = 5, NoWeaponChange = 10, Thirst = 11 }

        /// <summary>
        /// The special sound a zone plays as its floor starts (SndSPSePlay(0x1B), sound/special/sp27.snd).
        /// </summary>
        public const int ZoneSoundSpecial = 27;

        /// <summary>
        /// How long the floor's message stays (CDngMessageMan::LimmitZone, timer 0xF0).
        /// </summary>
        public const int FloorMessageTicks = 240;

        /// <summary>
        /// CDngStatusData's water drain is five times as fast in a thirst zone.
        /// </summary>
        public const float ThirstMultiplier = 5f;

        /// <summary>
        /// The messages a zone shows as its floor starts (dunmsd00, messages 0xB, 0xD and 0xE); 0xB names the character after its first line.
        /// </summary>
        public const string SingleCharacterFloorMessageStart = "Due to a mysterious force, ";
        public const string SingleCharacterFloorMessageEnd = " was summoned. No other characters are available here.";
        public const string NoWeaponChangeFloorMessage = "Wow! On this floor, using a weapon reduces Abs. Weapons can't be changed, either.";
        public const string ThirstFloorMessage = "Due to a mysterious force, on this floor, you get thirsty quicker.";

        /// <summary>
        /// The line the menu's icon bar shows while a zone holds (GetLimmitMsg: allmenu.mes 0x19E, 0x19F and 0x1A0, the first line yellow).
        /// </summary>
        public const string NoWeaponChangeMenuMessage = "~3Limited zone~0\nCannot disarm weapon\nAbs decreased.";
        public const string ThirstMenuMessage = "~3Limited zone~0\nCharacters get\nthirsty quicker.";
        public const string SingleCharacterMenuMessage = "~3Limited zone~0\nCannot take turn\nwith other ally.";

        /// <summary>
        /// The weapon page's warnings when the equipped weapon cannot be changed (WepMenu.warning_no 3 and 4: allmenu.mes 0x19B and 0x19C).
        /// </summary>
        public const string CursedWeaponNotice = "Cannot disarm due to \"spell\"";
        public const string NoWeaponChangeNotice = "Cannot change arms due to weapon limited zone.";

        /// <summary>
        /// Zones 0 to 5 keep the party to the character of that index: the Allies page refuses to open and no one stands in for a fallen one.
        /// </summary>
        public static bool IsSingleCharacter(LimitZones Zone)
        {
            return Zone >= LimitZones.Toan && Zone <= LimitZones.Osmond;
        }

        /// <summary>
        /// The message the floor starts with, naming the character the player controls; null without a zone.
        /// </summary>
        public static string GetFloorMessage(LimitZones Zone, string CharacterName)
        {
            if (IsSingleCharacter(Zone))
            {
                return SingleCharacterFloorMessageStart + CharacterName + SingleCharacterFloorMessageEnd;
            }

            if (Zone == LimitZones.NoWeaponChange)
            {
                return NoWeaponChangeFloorMessage;
            }

            if (Zone == LimitZones.Thirst)
            {
                return ThirstFloorMessage;
            }

            return null;
        }

        /// <summary>
        /// The menu's line for the zone; null without a zone.
        /// </summary>
        public static string GetMenuMessage(LimitZones Zone)
        {
            if (IsSingleCharacter(Zone))
            {
                return SingleCharacterMenuMessage;
            }

            if (Zone == LimitZones.NoWeaponChange)
            {
                return NoWeaponChangeMenuMessage;
            }

            if (Zone == LimitZones.Thirst)
            {
                return ThirstMenuMessage;
            }

            return null;
        }
    }
}
