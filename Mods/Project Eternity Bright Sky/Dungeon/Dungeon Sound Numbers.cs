namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sound numbers the dungeon plays (the game's sound_effect.h and its SndSePlay calls). 100 to 299 go through the dungeon table of the
    /// floor's sound set, 400 to 499 through Toan's voice set, and footsteps are 500 plus four per ground kind, plus one for the right foot.
    /// </summary>
    public static class DungeonSoundNumbers
    {
        public const int MenuCursor = 0;
        public const int MenuConfirm = 1;
        public const int MenuRefuse = 2;

        /// <summary>
        /// SE_ATTACHMENT_SET and SE_ATTACHMENT_REMOVE (a chip set in a slot or taken out) and SE_SPARKLE (a part made whole).
        /// </summary>
        public const int AttachmentSet = 5;
        public const int AttachmentRemove = 6;
        public const int Sparkle = 15;

        /// <summary>
        /// SE_SAVE_START, once the save board's file is written.
        /// </summary>
        public const int SaveStart = 12;

        /// <summary>
        /// SE_PURCHASE of the town's basic sounds: a shop's sale or purchase.
        /// </summary>
        public const int Purchase = 154;
        public const int LockOn = 17;
        public const int EffectChime = 19;
        public const int Warning = 22;
        public const int WeaponEquip = 23;
        public const int WeaponRepair = 24;

        /// <summary>
        /// A looping crackle the game names SE_AMBIENT_CAVE_DRIPS, which it drives from the fire nearest to the camera.
        /// </summary>
        public const int AmbientFire = 53;

        /// <summary>
        /// A looping hiss (SE_AMBIENT_DUNGEON_HISS) that follows the water nearest to Toan.
        /// </summary>
        public const int AmbientWater = 61;

        /// <summary>
        /// The Shipwreck's slow creaks (SE_AMBIENT_SHIPWRECK), which its floors start at volume 0 and nothing raises.
        /// </summary>
        public const int AmbientShipwreck = 65;

        /// <summary>
        /// The falling wind of the Sun and Moon Temple and the dungeons after it (SE_AMBIENT_DEEP_DUNGEON), started at volume 0 and never raised.
        /// </summary>
        public const int AmbientDeepDungeon = 66;
        public const int FirstElement = 101;
        public const int HolyGem = 105;

        /// <summary>
        /// SE_STATUS_AILMENT: an ailment takes hold of Toan.
        /// </summary>
        public const int StatusAilment = 107;
        public const int Explosion = 108;
        public const int Throw = 150;
        public const int Drink = 151;
        public const int HitNoDamage = 159;
        public const int MonsterHit = 160;
        public const int PlayerHit = 161;
        public const int HitBlocked = 162;
        /// <summary>
        /// SE_CHEST_OPEN_BIG and SE_CHEST_OPEN_SMALL: a treasure box's lid opens, or lifts and falls back when the box is refused.
        /// </summary>
        public const int TownBoxOpen = 153;
        public const int LargeBoxOpen = 206;
        public const int SmallBoxOpen = 207;
        public const int ItemGet = 223;

        /// <summary>
        /// SE_POWER_UP: a monster flies into a rage at another monster's shot.
        /// </summary>
        public const int PowerUp = 111;

        /// <summary>
        /// SE_RANDOM_ITEM_EMPTY and SE_RANDOM_ITEM: a drop stops rising, money or anything else.
        /// </summary>
        public const int DropMoneyLanded = 221;
        public const int DropItemLanded = 222;
        public const int WeaponBreak = 224;
        public const int GateKeyGet = 296;

        /// <summary>
        /// SE_GORO_SMASH: a charged smash lets loose.
        /// </summary>
        public const int ChargedSmash = 264;
        public const int CharacterAction = 400;
        public const int CharacterAction2 = 401;
        public const int CharacterAction3 = 402;
        public const int CharacterAction4 = 403;

        /// <summary>
        /// Osmond's flame (kept alive while it burns) and his heavy gun's shot.
        /// </summary>
        public const int FlameGun = 404;
        public const int HeavyGunShot = 409;

        /// <summary>
        /// Osmond's voice set: the hum of his flying, asked for every 5 ticks while he is played (movechara).
        /// </summary>
        public const int OsmondFlight = 460;
        public const int CharacterShout = 420;
        public const int CharacterShout2 = 421;
        public const int CharacterShout3 = 422;
        public const int CharacterShout4 = 423;
        public const int CharacterHurtHeavy = 430;
        public const int CharacterHurt = 431;
        public const int CharacterKnockedOut = 433;
        public const int CharacterRecover = 440;
        public const int FirstFootStep = 500;
        public const int FootStepsPerGround = 4;

        /// <summary>
        /// SE_WATER_SPLASH, as the character drops into healing water.
        /// </summary>
        public const int WaterSplash = 547;

        /// <summary>
        /// The special sound of a weapon's level-up (SndSPSePlay(0x19), sound/special/sp25.snd).
        /// </summary>
        public const int WeaponLevelUpSpecial = 25;

        /// <summary>
        /// The special sounds of a status break (0x1A), of a build up (0x1C) and of a build up into a last weapon (0x15).
        /// </summary>
        public const int StatusBreakSpecial = 26;
        public const int WeaponBuildUpSpecial = 28;
        public const int LastWeaponBuildUpSpecial = 21;

        /// <summary>
        /// The fanfare of a treasure box's item (SndSPSePlay(2), sound/special/sp2.snd).
        /// </summary>
        public const int BoxItemSpecial = 2;

        /// <summary>
        /// The fanfare of the items that raise a value for good, and of the Revival Powder (SndSPSePlay(0x14)).
        /// </summary>
        public const int ItemUseSpecial = 20;
    }
}
