using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// Reads the weapon, attachment and monster tables of the player's own Dark Cloud disc (NTSC-U, SCUS_971.11)
    /// and writes them as Bright Sky weapons, attachments and monsters under Content/Bright Sky, with the six characters.
    /// Stats come from the executable, names and descriptions from the game's message files.
    /// </summary>
    public class DarkCloudImport
    {
        public enum Languages { EnglishUS = 1, EnglishUK = 2, French = 3, German = 4, Italian = 5, Spanish = 6 }

        public const string ExecutableName = "SCUS_971.11";

        private const int ItemInfoAddress = 0x0027DE50;
        private const int ItemInfoCount = 296;
        private const int ItemInfoSize = 0x08;
        private const int WeaponListAddress = 0x0027A6C0;
        private const int WeaponCount = 120;
        private const int CharacterDescriptionMessage = 30;
        private const int WeaponSize = 0x4C;
        private const int AttachmentListAddress = 0x0027CA60;
        private const int AttachmentCount = 50;
        private const int AttachmentSize = 0x20;
        private const int ItemListAddress = 0x0027D0A0;

        /// <summary>
        /// PriceList: each item's buy and sell price (two shorts), from item 81 (ITEM_ATTACH_START) on.
        /// </summary>
        private const int PriceListAddress = 0x00291B80;
        private const int PriceSize = 4;

        /// <summary>
        /// ItemShopList2: 18 item shops of 20 goods (shorts), each list ended by -1.
        /// </summary>
        private const int ItemShopListAddress = 0x00292020;
        private const int ItemShopCount = 18;
        private const int ItemShopGoodsCount = 20;
        private const int ItemListSize = 0x14;
        private const int FirstDungeonItem = 132;
        private const int LastDungeonItem = 255;
        private const int MonsterTableAddress = 0x0027FB00;
        private const int MonsterCount = 167;
        private const int MonsterSize = 0x9C;
        private const int ShotEffectTableAddress = 0x0027FA70;
        private const int ShotEffectCount = 35;
        private const int ShotEndsInBlast = 100;
        private const int ShotsPerMonster = 2;
        private const int SoundInfoAddress = 0x0025DFB0;
        private const int SoundNumberCount = 2800;
        private const int TownSoundInfoAddress = 0x00262160;
        private const int DungeonSoundInfoAddress = 0x00262610;
        private const int BasicSoundInfoCount = 199;
        private const int ChapterSoundTablesAddress = 0x00265BA0;
        private const int ChapterSoundTableCount = 101;
        private const int VoiceSoundTablesAddress = 0x00266580;
        private const int VoiceSoundTableCount = 11;
        private const int SpecialSoundInfoAddress = 0x002665B0;
        private const int SpecialSoundCount = 65;
        private const int SoundInfoSize = 6;
        private const int SoundsPerTable = 100;
        private const int FirstBasicSound = 100;
        private const int FirstChapterSound = 300;
        private const int FirstVoiceSound = 400;
        private const int FirstOtherSound = 500;
        private const int TownSoundTable = 0;
        private const int DungeonSoundTable = 1;
        private const int DefaultSoundPort = 14;
        private const int SpecialSoundPort = 12;
        private const int FullSoundVolume = 127;
        private const int SpecialSoundDefaultVolume = 64;
        private const int FirstDungeonSoundSet = 100;
        private const int LastDungeonSoundSet = 110;
        private const int FirstBossSoundSet = 200;
        private const int LastBossSoundSet = 207;

        /// <summary>
        /// The sound set the Odd Tone Flute's scenes load (_LOAD_SOUND_SET(401)).
        /// </summary>
        private const int EventSoundSet = 401;
        private const string ShadowMotionTag = "SHADOW_MOTION";
        private const int CharacterVoiceSetCount = 6;

        /// <summary>
        /// The voice sets to write: the six characters' and the angler's (sound/voice/voice6.snd, _LOAD_VOICE_SET(6)).
        /// </summary>
        private const int VoiceSetCount = 7;
        private const int SoundListNameLength = 9;
        private const int SoundBankLetterIndex = 5;
        private const int FullSequenceVolume = 127;
        public const int ImportedTrack = 0;

        /// <summary>
        /// The ending over Norune (s41): its map's SOUND_SET and the ambient sequence its script plays (_PLAY_AMB_BGM(3)).
        /// </summary>
        private const char MusicBankLetter = 'a';
        private const char AmbientBankLetter = 'e';
        private const int StereoChannels = 2;

        private const int ItemKindAttachment = 0;
        private const int ItemKindItem = 1;
        private const int ItemKindWeapon = 2;
        private const int FirstAttachmentItem = 81;
        private const int WeaponItemAliasOffset = 175;
        private const int ItemNameMessageOffset = 500;
        private const int StoneDamage = 8;
        private const int FruitDamage = 2;
        private const int FirstDungeonThrowDamage = 30;
        private const int FlappingFishItem = 226;
        private const int FirstIceItem = 245;
        private const int LastIceItem = 247;
        private const int GemTicks = 10;
        private const int GemWait = 5;
        private const int HolyWaterTicks = Item.NoThrowTicks;
        private const int FirstGemItem = 161;
        private const int HolyWaterItem = 152;
        private const int HolyBurst = 4;
        private const string BurstModelName = "maseki_ex";
        private const int HolyWaterWait = 2;
        private const int MonsterNameMessageOffset = 3000;
        private const int BuildUpLowMaskLastPosition = 20;
        private const int DungeonCount = 7;
        private const int EnemyLayoutPointersAddress = 0x002917B0;
        private const int BackFloorEnemyLayoutPointersAddress = 0x002917D0;
        public const int EnemyLayoutSize = 0x0C;
        public const int EnemyLayoutCount = 9;
        public const int EnemyFloorSize = 0x70;
        private const int EnemyLayoutEnd = -1;
        private const int ItemPutListPointersAddress = 0x002763D0;
        private const int ItemSetRatePointersAddress = 0x00279D30;
        private const int ItemFreeAreaPointersAddress = 0x00279D50;
        private const int DividingFloorsAddress = 0x00279D70;
        private const int ItemPutSetSize = 0x208;
        private const int ItemPutSetItemCount = 128;
        private const int ItemPutListEnd = -1;
        private const int EarlyFloorsItemPutSet = 0x100;
        private const int LateFloorsItemPutSet = 0xFF;
        private const int ItemSetRateCount = 385;
        private const int PieroItemListPointersAddress = 0x00279CF0;

        /// <summary>
        /// The Atla tables of the six dungeons with Atla (the Demon Shaft has none): AtraAppearData, a pointer per dungeon to lines of three
        /// ints {id, floor, count} ending with id -1; CenterFloorTbl and MaxFloorTbl, an int per dungeon; noEntryTbl, a pointer per dungeon to
        /// floors ending with -1; EditElementData, 100 lines of 12 bytes {texture, message, unknown} per town, whose message gives the Atla's
        /// name in the town's messages (GetAtraMsgNo: message + town * 200 + 1000, 40 more from element 40 and 40 more again from 80).
        /// </summary>
        private const int AtlaDungeonCount = 6;
        private const int AtlaAppearPointersAddress = 0x0025DF30;
        private const int AtlaCenterFloorsAddress = 0x00279E20;
        private const int AtlaMaximumFloorsAddress = 0x0026B000;
        private const int AtlaNoEntryPointersAddress = 0x00279E00;
        private const int EditElementDataAddress = 0x0025AF00;
        private const int AtlaAppearSize = 12;
        private const int EditElementSize = 12;
        private const int EditElementCount = 100;
        private const int AtlaListEnd = -1;
        private const int AtlaMessageBase = 1000;
        private const int AtlaMessageTownStep = 200;
        private const int AtlaMessageElementStep = 40;
        private const int AtlaFirstElement = 40;
        private const int AtlaSecondElements = 80;
        private const int AtlaFloorListCount = 32;
        private const int PieroItemSetSize = 0x208;
        private const int PieroItemSetItemCount = 64;
        private const int TreasureKeyItem = 181;

        /// <summary>
        /// The event battles' prize (F_10710 of the Wise Owl Forest's script): one of the 12 gems from item 95, drawn by the script.
        /// </summary>
        private const int EventBattleFirstGem = 95;
        private const int EventBattleGemCount = 12;

        /// <summary>
        /// The Wise Owl Forest's nest (program 300): the Odd Tone Flute it takes, the Bone Pendant it gives, and the Serpent Sword
        /// Toan must hold (_SGET_EQUIP_WEAPON, old weapon number 12).
        /// </summary>
        private const int OddToneFluteItem = 240;
        private const int BonePendantItem = 239;
        private const int SerpentSwordItem = 268;

        /// <summary>
        /// The items the Shipwreck's script names by number: the Hook its floor 9 puts in a box (_SET_IBOX(-73, 0, -87, 201)) and the gate
        /// takes (program 161), the Music Box Key of floor 17 (program 400), and the Flapping Fish and the Rotten Fish the anglerfish asks for
        /// (program 200), and item 242, which Dran gives after the Ice Queen (gedit/s35 event 300, F_1694).
        /// </summary>
        private static readonly int[] ArrayShipwreckScriptItem = { 201, 209, 226, 227, 242 };

        /// <summary>
        /// The items Norune's scripts name by number: the Mayor's Cave Key and supplies (Tasty Water, Bread, Repair Powder, Escape Powder,
        /// Antidote, i01h06 program 128 and the villager talk's _SITEM_CHECK_ALL), the Manual of the Atla lesson, the World Map Dran gives
        /// (program 300), the Prickly of the Mayor's cabinet, and the houses' rewards: Stone Breaker, Dran's Feather, Candy, Soap, Cheese, the
        /// Fishing Rod and the Changing Potion Xiao drinks.
        /// </summary>
        private static readonly int[] ArrayNoruneScriptItem = { 236, 146, 148, 177, 175, 151, 253, 238, 199, 114, 235, 200, 153, 155, 185, 237 };

        /// <summary>
        /// The items Matataki's scripts name: Plant Buster, Power-Up Powder, Fruit of Eden, Gourd, the Candy, Moon Grass Seed, Sun Dew, Hunter's
        /// Earring, Ointment Leaf, Fire and Ice, and the weapons they give by old number (Wise Owl Sword 5, Mallet 34, Battle Ax 37, Turtle
        /// Shell 38, Frozen Tuna 40), kept under their own numbers.
        /// </summary>
        /// <summary>
        /// The items Queens' scripts name: Holy, Premium Water, Gooey Peach, the Search Warrant, Ice Block, Foundation, and the weapons they give
        /// by old number (Macho Sword 13, Big Bucks Hammer 39, Ruby's Gold Ring 47, Platinum Ring 50), kept under their own numbers.
        /// </summary>
        private static readonly int[] ArrayQueensScriptItem = { 85, 147, 167, 244, 245, 251, 269, 320, 332, 335 };

        private static readonly int[] ArrayMatatakiScriptItem = { 196, 198, 205, 115, 178, 180, 182, 200, 208, 225, 249, 250, 81, 82, 261, 315, 318, 319, 321 };

        /// <summary>
        /// The items the Sun and Moon Temple's script names by number: the King's Slate its gates take (program 161), the Sun and Moon Signets the
        /// King's Curse's stands take (programs 401 and 400), and the Secret Path Key of the way to its back floor (program 200).
        /// </summary>
        private static readonly int[] ArraySunMoonTempleScriptItem = { 202, 210, 211, 228 };

        /// <summary>
        /// The items the Moon Sea's script names by number: the Gun Powder its exit cannons take (program 161), the Admission Ticket of Joe's
        /// Coliseum (program 404), the Bravery Launch of the way to its back floor (program 200) and the Sun Sphere Joe's defeat shows (F_dec).
        /// </summary>
        // s2201's _SITEM_GET(71) is the old weapon number of Osmond's Machine Gun (TransWepNo), which he starts with here.
        private static readonly int[] ArrayMoonSeaScriptItem = { 203, 212, 229, 254, 252, 107 };

        /// <summary>
        /// The items the Gallery of Time's script names by number: the Clock Hands its clocks take (program 160) and the Flapping Duster that
        /// lifts the painting's carpet (program 200).
        /// </summary>
        private static readonly int[] ArrayGalleryOfTimeScriptItem = { 204, 230 };

        /// <summary>
        /// The items the Demon Shaft's script names by number: the Black Knight Crest its pedestals take (program 160), the Crystal Eyeball of the
        /// statue (program 200) and the Chronicle 2 the Black Knight's defeat gives (F_f63c).
        /// </summary>
        private static readonly int[] ArrayDemonShaftScriptItem = { 206, 231, 298 };

        /// <summary>
        /// What fishing names by number (esa_info, exitemlst): the thirteen baits, then the exchange's prizes.
        /// </summary>
        private static readonly int[] ArrayFishingItem = { 193, 197, 199, 166, 167, 168, 169, 170, 186, 187, 188, 189, 190, 151, 152, 153, 154, 111, 112, 113, 114, 115, 116,
            117, 118, 119, 120, 95, 96, 97, 98, 99, 100, 101, 102, 103, 104, 105, 106, 266, 311, 317, 337, 352, 368, 278 };

        /// <summary>
        /// The full-screen stills and titles Dark Heaven Castle's scenes draw by name (_DRAW_SPRITE, _SP_SET_TEX): Seda's story (s28), the
        /// castle's name (s30), 400 years ago (s15), the Sun Cannon (s40) and the ending's pictures and staff roll (s41), by pack.
        /// </summary>
        private static readonly string[] ArrayStoryStillPack = { "gedit/s28/chara/e501img.pak", "gedit/s28/chara/e501img2.pak", "gedit/s30/chara/boss_name.chr",
            "gedit/s15/chara/e502img1.pak", "gedit/s15/chara/e502img2.pak", "gedit/s15/chara/e502img3.pak", "gedit/s15/chara/400nen.pak",
            "gedit/s40/chara/e411_1img.chr", "gedit/s41/chara/sr_01.chr", "gedit/s41/chara/sr_02.chr", "gedit/s41/chara/sr_03.chr", "gedit/s41/chara/sr_04.chr",
            "gedit/s41/chara/sr_05.chr" };
        private static readonly string[][] ArrayStoryStillName =
        {
            new string[] { "e501_1", "e501_2", "e501_3", "e501_4", "e501_5" },
            new string[] { "e501_6", "e501_7" },
            new string[] { "shiro" },
            new string[] { "st1", "st2", "st3", "st3_2" },
            new string[] { "st4", "st5", "st6", "st7" },
            new string[] { "st8", "st9", "st10", "st11", "st12" },
            new string[] { "400nen" },
            new string[] { "e411_1" },
            new string[] { "e504_01", "e504_02", "e504_03", "e504_04", "e504_05", "e504_052" },
            new string[] { "e504_053", "e504_054", "e504_055", "e504_056", "e504_057", "e504_058" },
            new string[] { "e504_06", "e504_07", "e504_08", "e504_09", "e504_10", "e504_11" },
            new string[] { "e504_12", "e504_13", "endname1", "endname2" },
            new string[] { "endname3", "endname4", "theend" },
        };

        /// <summary>
        /// The pictures the Divine Beast Cave's first floors draw by name in their combat lessons (_DRAW_SPRITE), from gedit/s99/chara: each
        /// bank's pack, its name and the pictures taken from it (e29_5 and e29_6 repeat some of e29_4's).
        /// </summary>
        private static readonly string[] ArrayCaveLessonPack = { "e29img.pak", "e29img.pak", "e29img.pak", "e29img.pak", "e29img.pak", "e29img.pak",
            "e29img2.pak", "e29img2.pak", "e29img2.pak", "e29img2.pak", "e29img2.pak", "e29img2.pak", "e30img.pak", "e30img.pak", "e30img.pak", "e30img.pak",
            "e31img.pak", "e31img.pak", "e31img.pak", "e31img.pak", "e32img.pak", "e32img.pak", "e32img.pak", "e32img.pak", "e32img.pak", "e32img.pak",
            "e32img.pak" };
        private static readonly string[] ArrayCaveLessonBank = { "e29_1", "e29_2", "e29_3", "e29_4", "e29_5", "e29_6", "e29_7", "e29_8", "e29_9", "e29_10",
            "e29_11", "e29_12", "e30_1", "e30_2", "e30_3", "e30_4", "e31_1", "e31_2", "e31_3", "e31_4", "e32_1", "e32_2", "e32_3", "e32_4", "e32_5", "e32_6",
            "e32_7" };
        private static readonly string[][] ArrayCaveLessonPicture =
        {
            new string[] { "e29_1" },
            new string[] { "e29_2" },
            new string[] { "e29_3_1", "e29_3_2", "e29_3_3" },
            new string[] { "e29_4_1", "e29_4_2", "e29_4_3", "e29_4_4", "e29_4_5" },
            new string[] { "e29_5_1" },
            new string[] { "e29_6_1", "e29_6_2" },
            new string[] { "e29_7" },
            new string[] { "e29_8" },
            new string[] { "e29_9" },
            new string[] { "e29_10" },
            new string[] { "e29_11" },
            new string[] { "e29_12" },
            new string[] { "e30_1" },
            new string[] { "e30_2" },
            new string[] { "e30_3" },
            new string[] { "e30_4" },
            new string[] { "e31_1" },
            new string[] { "e31_2" },
            new string[] { "e31_3" },
            new string[] { "e31_4" },
            new string[] { "e32_1" },
            new string[] { "e32_2" },
            new string[] { "e32_3" },
            new string[] { "e32_4" },
            new string[] { "e32_5" },
            new string[] { "e32_6" },
            new string[] { "e32_7" },
        };

        /// <summary>
        /// The sound sets Dark Heaven Castle's scenes load themselves (_LOAD_SOUND_SET): Seda's story (38), the Sun Giant's flight (40) and its
        /// battle with the Genie (51 to 53).
        /// </summary>
        private static readonly int[] ArrayScriptSoundSet = { 38, 40, 51, 52, 53 };

        /// <summary>
        /// The Divine Beast Cave's floor 4 (F_40ba4): the boxes its skeletons' fight leaves (_SET_IBOX), item 112, or 178 for a perfect fight,
        /// and the gate key, 195.
        /// </summary>
        private static readonly int[] ArraySkeletonBoxItem = { 112, 178, 195 };

        /// <summary>
        /// The item the Divine Beast Cave's floor 8 gives once its duel is won (F_c154(237)).
        /// </summary>
        private const int DuelPrizeItem = 237;
        private const string EventScriptFolder = "dun/script/d0";
        private const string EventScriptName = "/event";
        private const string EventModelFolder = "dun/ex";

        /// <summary>
        /// The maps' own characters: PT_NPC lines of the map cfgs, whose files the map pack (dun/mpd_pack/name.mpd) holds.
        /// </summary>
        private const string MapNpcCommand = "PT_NPC";
        private const string MapNpcPackFolder = "dun/mpd_pack/";
        private const string MapPackExtension = ".mpd";

        /// <summary>
        /// The dungeons' own event packs (dun/d01/event, dun/d02/event), such as the Killer Snake's event battle, the scene packs the Odd Tone
        /// Flute's script loads (gedit/s97/chara), the Divine Beast Cave's floor 8 loads (gedit/s99/chara, its duel and the cat) and Xiao's
        /// jump over her gates (gedit/s87/chara), the Shipwreck's floor 9 pirates (gedit/s95/chara) and the Ice Queen's defeat (gedit/s34/chara),
        /// the Sun and Moon Temple's Ungaga scene (gedit/s79/chara), its floor 9 twins (gedit/s93/chara), the King's Curse's intro and defeat
        /// (gedit/s92/chara) and Muska Racka's scenes of its floors 4 and 7 (gedit/s32/chara), the Divine Beast Cave's stairs (dun/d01/stair_mos), and the item presentation's pack (chara/iget.chr).
        /// </summary>
        private static readonly string[] ArrayDungeonEventModelFolder = { "dun/d01/event", "dun/d02/event", "gedit/s97/chara", "gedit/s99/chara", "gedit/s87/chara",
            "gedit/s95/chara", "gedit/s34/chara", "gedit/s79/chara", "gedit/s93/chara", "gedit/s92/chara", "gedit/s32/chara", "gedit/e04/chara", "chara",
            "dun/d05/effect", "gedit/s90/chara", "gedit/s91/chara", "gedit/e05/chara", "gedit/s13/chara", "gedit/s31/chara",
            "gedit/s38/chara", "dun/d06/effect", "gedit/s88/chara", "gedit/s77/chara", "gedit/s28/chara", "gedit/s30/chara", "gedit/s37/chara", "gedit/s40/chara",
            "gedit/s15/chara", "gedit/s16/chara", "gedit/s41/chara", "gedit/s78/chara", "gedit/e01/chara", "gedit/e01/event", "gedit/s98/chara", "gedit/e02/chara",
            "gedit/s01/chara", "gedit/s03/chara", "gedit/s23/chara", "gedit/s96/chara", "gedit/e03/chara",
            "gedit/s09/chara", "gedit/s29/chara", "gedit/s33/chara", "gedit/s04/chara", "gedit/s24/chara", "gedit/s12/chara", "gedit/s11/chara", "opdat/chara", "opdat/toan",
            "dun/d01/stair_mos", "dun/d02/stair_mos" };
        private const int ItemFreeAreaSize = 0x64;
        private const int ItemFreeRectSize = 0x18;
        private const int ItemFreeRectCount = 4;
        private const int ItemFreeAreaEnd = -1;
        private const float ItemFreeAreaScale = 10f;
        private const int MapItem = 233;
        private const int MagicalCrystalItem = 234;
        private const string WeaponModelFolder = "dun/item/main_wep/";

        /// <summary>
        /// ITEM_NAME_TBL_NEW: the model name of each item from 81 (attachments first) in dun/item/main_data; an empty name has no model.
        /// </summary>
        private const int ItemModelNamesAddress = 0x0027E810;
        private const int ItemModelNameCount = 175;
        private const int ItemModelNameLength = 16;

        /// <summary>
        /// GaijiDataTbl: the message font's glyphs, eight words a row {code, u, v, width, height, x offset, y offset, cells}, codes from -0x300 up.
        /// The US executable ends it with a row coded -1 after code -0x264 (the PAL table the decompilation follows goes on to -0x252).
        /// </summary>
        private const int GaijiTableAddress = 0x002529D0;
        private const int GaijiRowSize = 0x20;
        private const int GaijiRowMaximum = 0xAE;
        private const int GaijiTableEnd = -1;
        private const string ItemModelFolder = "dun/item/main_data/";
        private const string BodySizeCommand = "BODY_SIZE";
        private const string MonsterFolder = "dun/monstor/";
        private const string EffectFolder = "dun/effect/";

        /// <summary>
        /// The motion of maseki_ex each MasekiEffect plays, by effect (fire, ice, thunder, wind, holy): MyEntryEffect_Maseki00 to 04 in the
        /// dungeon code. Thunder and wind play the fourth and third KEY.
        /// </summary>
        private static readonly int[] ArrayBurstMotion;

        private static readonly string[] ArrayMenuFolder;
        private static readonly string[] ArrayWeaponModelPrefix;
        private static readonly Monster.MonsterFamilies[] ArrayMonsterFamily;
        private static readonly char[] ArraySoundTableSeparator;
        private static readonly int[] ArrayImportedMusicSet;
        private static readonly int[] ArrayBattleMusicSoundSet;
        private static readonly string[] ArrayDungeonName;

        private readonly string ExtractedFolder;
        private readonly string UnpackedFolder;
        private readonly Languages Language;
        private readonly List<string> ListReport;
        private readonly List<string> ListRenamedPath;
        private readonly List<string> ListMonsterPathByNumber;

        /// <summary>
        /// The files the editors change, which the import can leave as they are.
        /// </summary>
        public readonly EditedFiles Files;

        private DarkCloudExecutable Executable;
        private List<List<string>> ListCharacterWeaponPath;

        /// <summary>
        /// The imported item, attachment and weapon of each game item number, for the treasure box lists.
        /// </summary>
        private Dictionary<int, DungeonBoxItem> DicBoxItemByItemNumber;
        private readonly List<int> ListTownBoxItemNumber;
        private DarkCloudMessages MenuMessages;
        private DarkCloudMessages DungeonMessages;
        private DarkCloudMessages TownMessages;

        static DarkCloudImport()
        {
            ArrayMenuFolder = new string[] { "a_jpn", "a_usa", "a_eng", "a_fre", "a_ger", "a_ita", "a_spa" };
            ArraySoundTableSeparator = new char[] { ' ', ';', ',', '\t', '\r', '\n' };
            ArrayImportedMusicSet = new int[] { 0, 3, 5, 7, 9, 11, 13, 16, 18, 20, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 100, 101, 102, 103, 104, 105, 106, 150, 151, 152,
                153, 154, 155, 156, 157 };
            ArrayBattleMusicSoundSet = new int[] { 100, 101, OpeningContent.AttractSoundSet };
            ArrayDungeonName = new string[] { "Divine Beast Cave", "Wise Owl Forest", "Shipwreck", "Sun and Moon Temple", "Moon Sea", "Gallery of Time", "Demon Shaft" };
            ArrayWeaponModelPrefix = new string[] { "c01w", "c04w", "c06w", "c05w", "c10w", "c18w" };
            ArrayBurstMotion = new int[] { 0, 1, 3, 2, 4 };
            ArrayMonsterFamily = new Monster.MonsterFamilies[]
            {
                Monster.MonsterFamilies.Dinosaur, Monster.MonsterFamilies.Undead, Monster.MonsterFamilies.Sea, Monster.MonsterFamilies.Stone, Monster.MonsterFamilies.Plant,
                Monster.MonsterFamilies.Beast, Monster.MonsterFamilies.Sky, Monster.MonsterFamilies.Metal, Monster.MonsterFamilies.Mimic, Monster.MonsterFamilies.Mage,
            };
        }

        /// <summary>
        /// ExtractedFolder holds the disc's files (SCUS_971.11), UnpackedFolder the files of DATA.DAT, both as the Dark Cloud Explorer writes them.
        /// </summary>
        public DarkCloudImport(string ExtractedFolder, string UnpackedFolder, Languages Language)
        {
            this.ExtractedFolder = ExtractedFolder;
            this.UnpackedFolder = UnpackedFolder;
            this.Language = Language;
            Files = new EditedFiles();
            ListReport = new List<string>();
            ListRenamedPath = new List<string>();
            ListMonsterPathByNumber = new List<string>();
            ListCharacterWeaponPath = new List<List<string>>();
            DicBoxItemByItemNumber = new Dictionary<int, DungeonBoxItem>();
            ListTownBoxItemNumber = new List<int>();
        }

        /// <summary>
        /// The first file the import needs that is not there, or an empty string when every file is there.
        /// </summary>
        public string GetMissingFilePath()
        {
            string[] ArrayRequiredFile = new string[] { GetExecutablePath(), GetMenuPackPath(), GetDungeonMessagePath() };

            foreach (string RequiredFile in ArrayRequiredFile)
            {
                if (!File.Exists(RequiredFile))
                {
                    return RequiredFile;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Writes every weapon, attachment, item and monster and returns a report of what was written.
        /// Files decides whether those with the same names are replaced; other files are left alone.
        /// </summary>
        public string Import()
        {
            ListReport.Clear();

            Executable = new DarkCloudExecutable(File.ReadAllBytes(GetExecutablePath()));
            if (!IsSupportedExecutable())
            {
                return GetExecutablePath() + " is not the NTSC-U executable of Dark Cloud. Only SCUS_971.11 is supported.";
            }

            byte[] ArrayMenuMessage = DarkCloudPack.GetMember(File.ReadAllBytes(GetMenuPackPath()), "allmenu.mes");
            if (ArrayMenuMessage == null)
            {
                return "allmenu.mes was not found in " + GetMenuPackPath() + ".";
            }

            MenuMessages = new DarkCloudMessages(ArrayMenuMessage);
            DungeonMessages = new DarkCloudMessages(File.ReadAllBytes(GetDungeonMessagePath()));

            int ImportedWeaponCount = ImportWeapons();
            new DarkCloudWeaponPowers().Save(Files);
            int ImportedAttachmentCount = ImportAttachments();
            int ImportedItemCount = ImportItems();
            int ImportedMonsterCount = ImportMonsters();
            int ImportedCharacterCount = ImportCharacters();
            int ImportedDungeonCount = ImportDungeons();
            ImportInterfaceTextures();
            ImportGaijiFont();
            ImportSounds();
            ImportMusic();
            ListReport.AddRange(new DarkCloudOpeningImport(UnpackedFolder).Import());

            StringBuilder Report = new StringBuilder();
            string KeptReport = Files.GetReport();
            if (KeptReport.Length > 0)
            {
                Report.AppendLine(KeptReport);
            }

            Report.AppendLine("Imported " + ImportedWeaponCount + " weapons, " + ImportedAttachmentCount + " attachments, " + ImportedItemCount + " items and "
                + ImportedMonsterCount + " monsters, " + ImportedCharacterCount + " characters and " + ImportedDungeonCount + " dungeons into Content/Bright Sky.");
            foreach (string ReportLine in ListReport)
            {
                Report.AppendLine(ReportLine);
            }

            return Report.ToString();
        }

        /// <summary>
        /// True when the chain position is one a weapon builds up into: positions up to 20 are bits of the low mask, the ones above are bits of the high mask counted from 20.
        /// </summary>
        public static bool IsBuildUpPosition(uint LowMask, uint HighMask, int Position)
        {
            if (Position <= BuildUpLowMaskLastPosition)
            {
                return (LowMask & (1u << Position)) != 0;
            }

            return (HighMask & (1u << (Position - BuildUpLowMaskLastPosition))) != 0;
        }

        /// <summary>
        /// The name of an item message: its first line without the quotes around it.
        /// </summary>
        public static string GetItemName(string ItemMessage)
        {
            string FirstLine = ItemMessage;
            int NewLineIndex = ItemMessage.IndexOf('\n');
            if (NewLineIndex >= 0)
            {
                FirstLine = ItemMessage.Substring(0, NewLineIndex);
            }

            if (FirstLine.StartsWith("\""))
            {
                int ClosingQuoteIndex = FirstLine.IndexOf('"', 1);
                if (ClosingQuoteIndex > 0)
                {
                    return FirstLine.Substring(1, ClosingQuoteIndex - 1).Trim();
                }

                return FirstLine.Substring(1).Trim();
            }

            return FirstLine.Trim();
        }

        /// <summary>
        /// The description of an item message: the lines after its name, broken where the game breaks them.
        /// </summary>
        public static string GetItemDescription(string ItemMessage)
        {
            int NewLineIndex = ItemMessage.IndexOf('\n');
            if (NewLineIndex < 0)
            {
                return string.Empty;
            }

            string[] ArrayLine = ItemMessage.Substring(NewLineIndex + 1).Trim().Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                ArrayLine[L] = ArrayLine[L].TrimEnd();
            }

            return string.Join("\n", ArrayLine);
        }

        private string GetExecutablePath()
        {
            return Path.Combine(ExtractedFolder, ExecutableName);
        }

        private string GetMenuPackPath()
        {
            return Path.Combine(GetMenuFolder(), "dungeon", "dunmenu5.pak");
        }

        private string GetMenuFolder()
        {
            return Path.Combine(UnpackedFolder, "commenu", ArrayMenuFolder[GetLanguageIndex()]);
        }

        private string GetDungeonMessagePath()
        {
            return Path.Combine(UnpackedFolder, "dun", "message", "ww_mes", "dunmsd00_" + GetLanguageIndex() + ".mes");
        }

        /// <summary>
        /// The town messages (meswin/system_N.mes) that name the Atla; the English ones when the language has none. Null without either.
        /// </summary>
        private DarkCloudMessages ReadTownMessages()
        {
            string MessagePath = Path.Combine(UnpackedFolder, "meswin", "system_" + GetLanguageIndex() + ".mes");
            if (!File.Exists(MessagePath))
            {
                MessagePath = Path.Combine(UnpackedFolder, "meswin", "system_1.mes");
            }

            if (!File.Exists(MessagePath))
            {
                return null;
            }

            return new DarkCloudMessages(File.ReadAllBytes(MessagePath));
        }

        private int GetLanguageIndex()
        {
            switch (Language)
            {
                case Languages.EnglishUK:
                    return 2;

                case Languages.French:
                    return 3;

                case Languages.German:
                    return 4;

                case Languages.Italian:
                    return 5;

                case Languages.Spanish:
                    return 6;

                default:
                    return 1;
            }
        }

        private bool IsSupportedExecutable()
        {
            if (!Executable.HasAddress(ItemInfoAddress, ItemInfoCount * ItemInfoSize) || !Executable.HasAddress(WeaponListAddress, WeaponCount * WeaponSize)
                || !Executable.HasAddress(AttachmentListAddress, AttachmentCount * AttachmentSize) || !Executable.HasAddress(MonsterTableAddress, MonsterCount * MonsterSize)
                || !Executable.HasAddress(ItemListAddress, (LastDungeonItem - FirstAttachmentItem + 1) * ItemListSize)
                || !Executable.HasAddress(PriceListAddress, ItemInfoCount * PriceSize)
                || !Executable.HasAddress(ItemShopListAddress, ItemShopCount * ItemShopGoodsCount * 2))
            {
                return false;
            }

            //The first weapon is the broken Dagger: 48 WHP, 1 attack, 70 speed, owned by Toan, listed as a weapon by item 257.
            int FirstWeaponInfoAddress = ItemInfoAddress + (257 - FirstAttachmentItem) * ItemInfoSize;
            return Executable.ReadInt16(WeaponListAddress) == 48 && Executable.ReadInt16(WeaponListAddress + 6) == 70 && Executable.ReadByte(WeaponListAddress + 0x0A) == 0
                && Executable.ReadByte(FirstWeaponInfoAddress) == ItemKindWeapon && Executable.ReadInt16(FirstWeaponInfoAddress + 2) == 0;
        }

        private int ImportWeapons()
        {
            int[] ArrayWeaponMessage = new int[WeaponCount];
            int[] ArrayWeaponItem = new int[WeaponCount];

            for (int I = 0; I < ItemInfoCount; ++I)
            {
                int InfoAddress = ItemInfoAddress + I * ItemInfoSize;
                int WeaponIndex = Executable.ReadInt16(InfoAddress + 2);

                if (Executable.ReadByte(InfoAddress) == ItemKindWeapon && WeaponIndex >= 0 && WeaponIndex < WeaponCount)
                {
                    ArrayWeaponMessage[WeaponIndex] = Executable.ReadInt16(InfoAddress + 6);
                    ArrayWeaponItem[WeaponIndex] = I + FirstAttachmentItem;
                }
            }

            ListRenamedPath.Clear();
            List<Weapon> ListWeapon = new List<Weapon>(WeaponCount);
            List<string> ListWeaponPath = new List<string>(WeaponCount);
            List<int> ListWeaponAddress = new List<int>(WeaponCount);
            List<List<string>> ListOwnerWeaponPath = new List<List<string>>(DarkCloudCharacters.CharacterCount);
            HashSet<string> SetUsedPath = new HashSet<string>();

            for (int C = 0; C < DarkCloudCharacters.CharacterCount; ++C)
            {
                ListOwnerWeaponPath.Add(new List<string>());
            }

            for (int W = 0; W < WeaponCount; ++W)
            {
                int WeaponAddress = WeaponListAddress + W * WeaponSize;
                int OwnerIndex = Executable.ReadByte(WeaponAddress + 0x0A);
                if (OwnerIndex >= DarkCloudCharacters.CharacterCount)
                {
                    ListReport.Add("Skipped weapon " + W + ": unknown owner " + OwnerIndex + ".");
                    continue;
                }

                int Position = ListOwnerWeaponPath[OwnerIndex].Count;
                string ItemMessage = MenuMessages.GetMessage(ArrayWeaponMessage[W] + ItemNameMessageOffset);

                Weapon NewWeapon = new Weapon();
                NewWeapon.Name = GetItemName(ItemMessage);
                NewWeapon.Description = GetItemDescription(ItemMessage);
                NewWeapon.Owner = OwnerIndex;
                NewWeapon.ModelPath = WeaponModelFolder + ArrayWeaponModelPrefix[OwnerIndex] + GetWeaponModelNumber(Position);
                NewWeapon.IconIndex = W;
                NewWeapon.BuyPrice = ReadBuyPrice(ArrayWeaponItem[W]);
                NewWeapon.SellPrice = ReadSellPrice(ArrayWeaponItem[W]);
                DarkCloudCharacters.SetGun(NewWeapon, ArrayWeaponItem[W]);

                NewWeapon.WHP = Executable.ReadInt16(WeaponAddress);
                NewWeapon.Attack = Executable.ReadInt16(WeaponAddress + 0x02);
                NewWeapon.Endurance = Executable.ReadInt16(WeaponAddress + 0x04);
                NewWeapon.Speed = Executable.ReadInt16(WeaponAddress + 0x06);
                NewWeapon.Magic = Executable.ReadInt16(WeaponAddress + 0x08);
                NewWeapon.AttackMaximum = Executable.ReadInt16(WeaponAddress + 0x44);
                NewWeapon.MagicMaximum = Executable.ReadInt16(WeaponAddress + 0x46);

                NewWeapon.Slot1 = GetSlotKind(Executable.ReadSignedByte(WeaponAddress + 0x0B));
                NewWeapon.Slot2 = GetSlotKind(Executable.ReadSignedByte(WeaponAddress + 0x0C));
                NewWeapon.Slot3 = GetSlotKind(Executable.ReadSignedByte(WeaponAddress + 0x0D));
                NewWeapon.Slot4 = GetSlotKind(Executable.ReadSignedByte(WeaponAddress + 0x0E));
                NewWeapon.Slot5 = GetSlotKind(Executable.ReadSignedByte(WeaponAddress + 0x0F));
                NewWeapon.Slot6 = GetSlotKind(Executable.ReadSignedByte(WeaponAddress + 0x10));

                NewWeapon.Attributes.Fire = Executable.ReadInt16(WeaponAddress + 0x12);
                NewWeapon.Attributes.Ice = Executable.ReadInt16(WeaponAddress + 0x14);
                NewWeapon.Attributes.Thunder = Executable.ReadInt16(WeaponAddress + 0x16);
                NewWeapon.Attributes.Wind = Executable.ReadInt16(WeaponAddress + 0x18);
                NewWeapon.Attributes.Holy = Executable.ReadInt16(WeaponAddress + 0x1A);
                NewWeapon.Attributes.Dinosaur = Executable.ReadInt16(WeaponAddress + 0x1C);
                NewWeapon.Attributes.Undead = Executable.ReadInt16(WeaponAddress + 0x1E);
                NewWeapon.Attributes.Sea = Executable.ReadInt16(WeaponAddress + 0x20);
                NewWeapon.Attributes.Stone = Executable.ReadInt16(WeaponAddress + 0x22);
                NewWeapon.Attributes.Plant = Executable.ReadInt16(WeaponAddress + 0x24);
                NewWeapon.Attributes.Beast = Executable.ReadInt16(WeaponAddress + 0x26);
                NewWeapon.Attributes.Sky = Executable.ReadInt16(WeaponAddress + 0x28);
                NewWeapon.Attributes.Metal = Executable.ReadInt16(WeaponAddress + 0x2A);
                NewWeapon.Attributes.Mimic = Executable.ReadInt16(WeaponAddress + 0x2C);
                NewWeapon.Attributes.Mage = Executable.ReadInt16(WeaponAddress + 0x2E);

                //Only the low byte of the ABS base is used by the game.
                NewWeapon.AbsBase = Executable.ReadSignedByte(WeaponAddress + 0x30);
                NewWeapon.AbsPerLevel = Executable.ReadInt16(WeaponAddress + 0x32);

                int Abilities = Executable.ReadInt16(WeaponAddress + 0x38);
                NewWeapon.BigBucks = (Abilities & 0x0002) != 0;
                NewWeapon.Poor = (Abilities & 0x0004) != 0;
                NewWeapon.Quench = (Abilities & 0x0008) != 0;
                NewWeapon.Thirst = (Abilities & 0x0010) != 0;
                NewWeapon.Poison = (Abilities & 0x0020) != 0;
                NewWeapon.Stop = (Abilities & 0x0040) != 0;
                NewWeapon.Steal = (Abilities & 0x0080) != 0;
                NewWeapon.Fragile = (Abilities & 0x0100) != 0;
                NewWeapon.Durable = (Abilities & 0x0200) != 0;
                NewWeapon.Drain = (Abilities & 0x0400) != 0;
                NewWeapon.Heal = (Abilities & 0x0800) != 0;
                NewWeapon.Critical = (Abilities & 0x1000) != 0;
                NewWeapon.AbsUp = (Abilities & 0x2000) != 0;

                string FileName = NewWeapon.Name;
                if (FileName.Length == 0)
                {
                    FileName = "Weapon " + ArrayWeaponItem[W];
                }

                //The first weapon of each character is the broken copy of its starting weapon, with the same name.
                if (Position == 0)
                {
                    FileName = FileName + " (Broken)";
                }

                string WeaponPath = GetUniquePath(SetUsedPath, DarkCloudCharacters.GetName(NewWeapon.Owner) + "/", FileName, ArrayWeaponItem[W]);

                DarkCloudWeaponPowers.AddPower(NewWeapon, WeaponPath);
                ListWeapon.Add(NewWeapon);
                ListWeaponPath.Add(WeaponPath);
                DicBoxItemByItemNumber[ArrayWeaponItem[W]] = new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Weapon, WeaponPath, 0);
                ListWeaponAddress.Add(WeaponAddress);
                ListOwnerWeaponPath[OwnerIndex].Add(WeaponPath);
            }

            for (int W = 0; W < ListWeapon.Count; ++W)
            {
                Weapon ActiveWeapon = ListWeapon[W];
                int OwnerIndex = ActiveWeapon.Owner;
                int WeaponAddress = ListWeaponAddress[W];
                uint LowMask = Executable.ReadUInt32(WeaponAddress + 0x3C);
                uint HighMask = Executable.ReadUInt32(WeaponAddress + 0x40);
                List<string> ListOwnerPath = ListOwnerWeaponPath[OwnerIndex];

                //Position 0 is the broken weapon and position 1 the starting one: nothing builds up into them.
                for (int P = 2; P < ListOwnerPath.Count; ++P)
                {
                    if (IsBuildUpPosition(LowMask, HighMask, P))
                    {
                        ActiveWeapon.ListBuildUpWeaponPath.Add(ListOwnerPath[P]);
                    }
                }

                WriteFile(Weapon.ContentPath + ListWeaponPath[W] + Weapon.FileExtension, ActiveWeapon);
            }

            ListCharacterWeaponPath = ListOwnerWeaponPath;
            AddRenamedPathReport("Weapons");
            return ListWeapon.Count;
        }

        private int ImportAttachments()
        {
            ListRenamedPath.Clear();
            HashSet<string> SetUsedPath = new HashSet<string>();
            int ImportedAttachmentCount = 0;

            for (int I = 0; I < ItemInfoCount; ++I)
            {
                int InfoAddress = ItemInfoAddress + I * ItemInfoSize;
                int AttachmentIndex = Executable.ReadInt16(InfoAddress + 2);
                int ItemNumber = I + FirstAttachmentItem;

                if (Executable.ReadByte(InfoAddress) != ItemKindAttachment || AttachmentIndex < 0 || AttachmentIndex >= AttachmentCount || !IsAttachmentItem(ItemNumber))
                {
                    continue;
                }

                int AttachmentAddress = AttachmentListAddress + AttachmentIndex * AttachmentSize;
                string ItemMessage = MenuMessages.GetMessage(Executable.ReadInt16(InfoAddress + 6) + ItemNameMessageOffset);

                Attachment NewAttachment = new Attachment();
                NewAttachment.Name = GetItemName(ItemMessage);
                NewAttachment.Description = GetItemDescription(ItemMessage);
                NewAttachment.Category = GetAttachmentCategory(ItemNumber);
                NewAttachment.IconIndex = Executable.ReadInt16(InfoAddress + 4);
                NewAttachment.BuyPrice = ReadBuyPrice(ItemNumber);
                NewAttachment.SellPrice = ReadSellPrice(ItemNumber);
                NewAttachment.Attack = Executable.ReadInt16(AttachmentAddress + 0x08);
                NewAttachment.Endurance = Executable.ReadInt16(AttachmentAddress + 0x0A);
                NewAttachment.Speed = Executable.ReadInt16(AttachmentAddress + 0x0C);
                NewAttachment.Magic = Executable.ReadInt16(AttachmentAddress + 0x0E);

                NewAttachment.Attributes.Fire = Executable.ReadByte(AttachmentAddress + 0x10);
                NewAttachment.Attributes.Ice = Executable.ReadByte(AttachmentAddress + 0x11);
                NewAttachment.Attributes.Thunder = Executable.ReadByte(AttachmentAddress + 0x12);
                NewAttachment.Attributes.Wind = Executable.ReadByte(AttachmentAddress + 0x13);
                NewAttachment.Attributes.Holy = Executable.ReadByte(AttachmentAddress + 0x14);
                NewAttachment.Attributes.Dinosaur = Executable.ReadByte(AttachmentAddress + 0x15);
                NewAttachment.Attributes.Undead = Executable.ReadByte(AttachmentAddress + 0x16);
                NewAttachment.Attributes.Sea = Executable.ReadByte(AttachmentAddress + 0x17);
                NewAttachment.Attributes.Stone = Executable.ReadByte(AttachmentAddress + 0x18);
                NewAttachment.Attributes.Plant = Executable.ReadByte(AttachmentAddress + 0x19);
                NewAttachment.Attributes.Beast = Executable.ReadByte(AttachmentAddress + 0x1A);
                NewAttachment.Attributes.Sky = Executable.ReadByte(AttachmentAddress + 0x1B);
                NewAttachment.Attributes.Metal = Executable.ReadByte(AttachmentAddress + 0x1C);
                NewAttachment.Attributes.Mimic = Executable.ReadByte(AttachmentAddress + 0x1D);
                NewAttachment.Attributes.Mage = Executable.ReadByte(AttachmentAddress + 0x1E);

                string FileName = NewAttachment.Name;
                if (FileName.Length == 0)
                {
                    FileName = "Attachment " + ItemNumber;
                }

                string AttachmentPath = GetUniquePath(SetUsedPath, string.Empty, FileName, ItemNumber);
                WriteFile(Attachment.ContentPath + AttachmentPath + Attachment.FileExtension, NewAttachment);
                DicBoxItemByItemNumber[ItemNumber] = new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Attachment, AttachmentPath, GetItemModelPath(ItemNumber), 0);
                ++ImportedAttachmentCount;
            }

            AddRenamedPathReport("Attachments");
            return ImportedAttachmentCount;
        }

        /// <summary>
        /// The dungeon items 132 to 255: one row of the item list each, named by the menu messages. Unnamed and dummy rows are skipped.
        /// </summary>
        private int ImportItems()
        {
            ListRenamedPath.Clear();
            HashSet<string> SetUsedPath = new HashSet<string>();
            int ImportedItemCount = 0;
            List<DarkCloudMotionKey> ListBurstKey = ReadMotionKeys(Path.Combine(UnpackedFolder, "dun", "effect", BurstModelName + ".chr"),
                BurstModelName + ".cfg", "the gem effects");

            for (int ItemNumber = FirstDungeonItem; ItemNumber <= LastDungeonItem; ++ItemNumber)
            {
                int InfoAddress = ItemInfoAddress + (ItemNumber - FirstAttachmentItem) * ItemInfoSize;
                if (Executable.ReadByte(InfoAddress) != ItemKindItem)
                {
                    continue;
                }

                string ItemMessage = MenuMessages.GetMessage(Executable.ReadInt16(InfoAddress + 6) + ItemNameMessageOffset);
                string ItemName = GetItemName(ItemMessage);
                if (ItemName.Length == 0 || ItemName.StartsWith("Dummy", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int ItemAddress = ItemListAddress + Executable.ReadInt16(InfoAddress + 2) * ItemListSize;

                Item NewItem = new Item();
                NewItem.Name = ItemName;
                NewItem.Description = GetItemDescription(ItemMessage);
                NewItem.Category = (Item.ItemCategories)Executable.ReadInt16(ItemAddress);
                NewItem.Uses = (Item.ItemUses)Executable.ReadUInt32(ItemAddress + 0x04);
                NewItem.Kinds = (Item.ItemKinds)Executable.ReadInt16(ItemAddress + 0x08);
                NewItem.Amount = Executable.ReadInt16(ItemAddress + 0x0A);
                NewItem.SecondAmount = Executable.ReadInt16(ItemAddress + 0x0C);
                NewItem.QuickSlotRule = (Item.QuickSlotRules)Executable.ReadInt32(ItemAddress + 0x10);
                NewItem.QuickUse = GetQuickUse(ItemNumber, NewItem);
                NewItem.SpecialEffect = GetSpecialEffect(ItemNumber);
                SetThrowEffect(ItemNumber, NewItem);
                SetBurstMotion(ItemNumber, NewItem, ListBurstKey);
                SetAging(ItemNumber, NewItem);
                NewItem.IconIndex = Executable.ReadInt16(InfoAddress + 4);
                NewItem.BuyPrice = ReadBuyPrice(ItemNumber);
                NewItem.SellPrice = ReadSellPrice(ItemNumber);

                string ItemPath = GetUniquePath(SetUsedPath, string.Empty, ItemName, ItemNumber);
                WriteFile(Item.ContentPath + ItemPath + Item.FileExtension, NewItem);
                DicBoxItemByItemNumber[ItemNumber] = new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Item, ItemPath, GetItemModelPath(ItemNumber), 0);
                ++ImportedItemCount;
            }

            AddRenamedPathReport("Items");
            return ImportedItemCount;
        }

        /// <summary>
        /// The pictures the HUD and the item menu draw, written as PNG files named after the game's textures: the HUD sheets (itempack, stayframe),
        /// the item and weapon icons, the menu sheets (perbrd, btstatus2, wepstatus, status), the attack gauge, the pause plate, the lock-on cursor (d01e04)
        /// and the hit mark sheet (basefx00). The torches' textures come from the fire bank of the cave's map pack, the one the dungeon loads:
        /// the flame shapes (d01e02, 16 cells of 64 in a 4 by 4 sheet), the flame colours (d01e03), the glow (lightling) and the soft mask of the
        /// heat shimmer above them (alpha01). The message font's sheet (gaiji) comes from meswin/mes_tex.pak, the page arrow (syst04) from meswin/syst04.img. The Allies page's ring, faces, status
        /// panel, empty places and name letters (dgring, charaface, charastb, nonchara, nonchara2, alphabet) come from charatex.img. Xiao's
        /// stones (basefx01) come from dun/effect, Osmond's flame (c05w_h) from his own pack, c18a.chr. Each dungeon's mini map tiles (minimap1 to
        /// minimap7) come from its first map pack. The event battle's sheets (ebat, ebat2) come from img/ebat.pak, the event item window's board
        /// (eventmnu) from the menu language's eventmnu2.pak, the outlines behind the held weapon on the weapon page (kagetoan to kageozu) and the floor exit window's town pictures (d01o to d07o) from commenu.
        /// </summary>
        private void ImportInterfaceTextures()
        {
            List<string> ListWrittenName = new List<string>();
            List<string> ListMissingSource = new List<string>();
            string MenuFolder = GetMenuFolder();
            string DungeonTexturePackPath = Path.Combine(UnpackedFolder, "dun", "pack", "teximg2.pac");

            ExportInterfaceTextures(ReadFile(Path.Combine(MenuFolder, "itempack.img"), ListMissingSource), new string[] { "itempack" }, ListWrittenName);
            ExportInterfaceTextures(ReadFile(Path.Combine(MenuFolder, "stayframe.img"), ListMissingSource), new string[] { "stayframe" }, ListWrittenName);
            ExportInterfaceTextures(ReadFile(Path.Combine(MenuFolder, "itemlst.img"), ListMissingSource), new string[] { "itemicon", "wepicon" }, ListWrittenName);
            ExportInterfaceTextures(ReadFile(Path.Combine(MenuFolder, "wepchara.img"), ListMissingSource), new string[] { "status" }, ListWrittenName);
            ExportInterfaceTextures(ReadFile(Path.Combine(MenuFolder, "charatex.img"), ListMissingSource),
                new string[] { "dgring", "charaface", "charastb", "nonchara", "nonchara2", "alphabet" }, ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(GetMenuPackPath(), "btlmenu.img", ListMissingSource), new string[] { "perbrd", "btstatus2", "wepstatus" }, ListWrittenName);
            foreach (string ShadowName in DarkCloudCharacters.ArrayMenuShadowName)
            {
                ExportInterfaceTextures(ReadFile(Path.Combine(UnpackedFolder, "commenu", ShadowName + ".img"), ListMissingSource), new string[] { ShadowName }, ListWrittenName);
            }

            ExportInterfaceTextures(ReadPackMember(DungeonTexturePackPath, "wepready.img", ListMissingSource), new string[] { "wepready" }, ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(DungeonTexturePackPath, "pause.img", ListMissingSource), new string[] { "pause" }, ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(DungeonTexturePackPath, "cursor.img", ListMissingSource), new string[] { "d01e04" }, ListWrittenName);
            ExportInterfaceTextures(ReadFile(Path.Combine(UnpackedFolder, "dun", "effect", "basefx00.img"), ListMissingSource), new string[] { "basefx00" }, ListWrittenName);
            ExportInterfaceTextures(ReadFile(Path.Combine(UnpackedFolder, "dun", "effect", "basefx01.img"), ListMissingSource), new string[] { "basefx01" }, ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "dun", "mainchara", "c18a.chr"), "c05w_h.img", ListMissingSource),
                new string[] { "c05w_h" }, ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "dun", "mpd_pack", "d01main_a.mpd"), "fire.img", ListMissingSource),
                new string[] { "d01e02", "d01e03", "lightling", "alpha01" }, ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "meswin", "mes_tex.pak"), "gaiji.img", ListMissingSource), new string[] { "gaiji" }, ListWrittenName);

            //ClsMes::Draw: the message windows' page arrow (syst04 of meswin/syst04.img, which the dungeon loads with its message textures).
            ExportInterfaceTextures(ReadFile(Path.Combine(UnpackedFolder, "meswin", "syst04.img"), ListMissingSource), new string[] { "syst04" }, ListWrittenName);

            //InitItemShop2: the shop's board sheet (shopbrd of itemshop.img in the language's itemshop.pak) and its messages (itemshop.bin, and the
            //keepers' lines, shopman.bin), copied as they are.
            string ShopPackPath = Path.Combine(MenuFolder, "itemshop.pak");
            ExportInterfaceTextures(ReadPackMember(ShopPackPath, "itemshop.img", ListMissingSource), new string[] { "shopbrd" }, ListWrittenName);
            CopyPackMember(ShopPackPath, "itemshop.bin", BrightSkyContent.DataPath + ItemShop.MenuMessagePath, ListMissingSource);
            CopyPackMember(ShopPackPath, "shopman.bin", BrightSkyContent.DataPath + ItemShop.KeeperMessagePath, ListMissingSource);

            //EditMenuInit and InitMenuAtoraSelect: the georama edit menu's textures (editmenu.img of emenu.pak) and each town's Atla board (a{n}.img of
            //a{n}.pak), prefixed since the packs reuse their names; the board's messages, the menu's allmenu.mes and the names over the plates.
            string EditMenuPackPath = Path.Combine(MenuFolder, "emenu.pak");
            ExportPrefixedInterfaceTextures(ReadPackMember(EditMenuPackPath, "editmenu.img", ListMissingSource), GeoramaMenuFiles.ArrayMenuTextureName,
                GeoramaMenuFiles.MenuTexturePrefix, ListWrittenName);
            CopyPackMember(EditMenuPackPath, "atrames.bin", BrightSkyContent.DataPath + GeoramaMenuFiles.BoardMessagePath, ListMissingSource);
            CopyPackMember(EditMenuPackPath, "allmenu.mes", BrightSkyContent.DataPath + GeoramaMenuFiles.MenuMessagePath, ListMissingSource);
            for (int T = 0; T < GeoramaMenuFiles.BoardTownCount; ++T)
            {
                string BoardName = GeoramaMenuFiles.BoardTexturePrefix + (T + 1);
                ExportPrefixedInterfaceTextures(ReadPackMember(Path.Combine(MenuFolder, BoardName + ".pak"), BoardName + ".img", ListMissingSource),
                    GeoramaMenuFiles.ArrayBoardTextureName, BoardName + "_", ListWrittenName);
            }

            ImportMemories(MenuFolder, ListWrittenName, ListMissingSource);
            ImportManual(MenuFolder, ListWrittenName, ListMissingSource);

            //InitMenuSave: the save board's sheet and the name letters (save and alphabet of saveimg.img in the language's savetex.pak), prefixed.
            ExportPrefixedInterfaceTextures(ReadPackMember(Path.Combine(MenuFolder, "savetex.pak"), "saveimg.img", ListMissingSource),
                SaveBoardMenu.ArrayTextureName, SaveBoardMenu.TexturePrefix, ListWrittenName);

            //LoadWorldMap: the world map page's sprites (menumove of menumove.img, which every region's map pack holds; Muska Racka's is read).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(MenuFolder, "map", "musuka.pac"), "menumove.img", ListMissingSource),
                new string[] { "menumove" }, ListWrittenName);

            //InitMenuOption: the Options screen's sheet (option2 of option.img in the language's option.pac).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(MenuFolder, "option.pac"), "option.img", ListMissingSource), new string[] { OptionMenu.SheetName },
                ListWrittenName);

            //GameInit: the messages of the dungeon's window 2, in the language of the disc.
            string LegendMessagePath = Path.Combine(UnpackedFolder, "dun", "message", "ww_mes", "font18_" + GetLanguageIndex() + ".mes");
            if (File.Exists(LegendMessagePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(BrightSkyContent.DataPath + DungeonMessageWindowSetting.LegendMessagePath));
                File.Copy(LegendMessagePath, BrightSkyContent.DataPath + DungeonMessageWindowSetting.LegendMessagePath, true);
            }
            else
            {
                ListMissingSource.Add(DungeonMessageWindowSetting.LegendMessagePath);
            }

            string SystemMessagePath = Path.Combine(UnpackedFolder, GeoramaMenuFiles.SystemMessagePath);
            if (File.Exists(SystemMessagePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(BrightSkyContent.DataPath + GeoramaMenuFiles.SystemMessagePath));
                File.Copy(SystemMessagePath, BrightSkyContent.DataPath + GeoramaMenuFiles.SystemMessagePath, true);
            }
            else
            {
                ListMissingSource.Add(GeoramaMenuFiles.SystemMessagePath);
            }

            //MakeFukidashi: the talk balloons' paper (fuki256 of meswin/fuki256.img, which the editor loads with its message textures).
            ExportInterfaceTextures(ReadFile(Path.Combine(UnpackedFolder, "meswin", "fuki256.img"), ListMissingSource), new string[] { "fuki256" }, ListWrittenName);

            //EBInit: the event battle's buttons and words (ebat, ebat2 of img/ebat.pak's ebat.img, which _LOAD_SPRITE_TEXTURE loads).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "img", "ebat.pak"), "ebat.img", ListMissingSource), new string[] { "ebat", "ebat2" },
                ListWrittenName);

            //_SP_SET_TEX: the Divine Beast Cave's floor 4 pictures (e28_1, e28_2) and blinking mark (e28_3), of dun/d01/event/pic.chr's e28.img.
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "dun", "d01", "event", "pic.chr"), "e28.img", ListMissingSource),
                new string[] { "e28_1", "e28_2", "e28_3" }, ListWrittenName);

            // Dran's name card (program 500) and the two pictures of his defeat (program 510: 16_1 of 10.1.img, 16_2 of 10.2.img).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s98", "chara", "boss.pak"), "boss_1.img", ListMissingSource),
                new string[] { "boss_1" }, ListWrittenName);
            for (int Still = 1; Still <= 2; ++Still)
            {
                ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s98", "chara", "img.pak"), "10." + Still + ".img",
                    ListMissingSource), new string[] { "16_" + Still }, ListWrittenName);
            }

            // Masterutan's name card, which his intro draws the same way (boss_2, a member of gedit/s96/chara/e111.chr).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s96", "chara", "e111.chr"), "boss_2.img", ListMissingSource),
                new string[] { "boss_2" }, ListWrittenName);

            // The picture a scene of Norune's house i01h02 draws (extex, a member of gedit/e01/chara/e07.chr).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "e01", "chara", "e07.chr"), "extex.img", ListMissingSource),
                new string[] { "extex" }, ListWrittenName);

            //_LOAD_SPRITE_TEXTURE("boss_3.img") then _DRAW_SPRITE: the Ice Queen's name card in the church scenes (boss_3 of gedit/s34/chara/boss.pak).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s34", "chara", "boss.pak"), "boss_3.img", ListMissingSource),
                new string[] { "boss_3" }, ListWrittenName);

            // The King's Curse's name card, which its intro draws the same way (boss_4 of gedit/s92/chara/boss.pak).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s92", "chara", "boss.pak"), "boss_4.img", ListMissingSource),
                new string[] { "boss_4" }, ListWrittenName);

            // Minotaur Joe's name card, which his intro draws the same way (boss_5, a member of gedit/s90/chara/e405.chr).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s90", "chara", "e405.chr"), "boss_5.img", ListMissingSource),
                new string[] { "boss_5" }, ListWrittenName);

            // The Dark Genie's name card, which program 199 fades in (boss_6 of gedit/s88/chara/boss.pak).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s88", "chara", "boss.pak"), "boss_6.img", ListMissingSource),
                new string[] { "boss_6" }, ListWrittenName);

            // Queens' story pictures: Joker's Life Sphere (e224img.pak) and La Saia's legend (e226img.pak).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "e03", "chara", "e224img.pak"), "e224_1.img", ListMissingSource),
                new string[] { "e224_1" }, ListWrittenName);
            for (int Still = 1; Still <= 4; ++Still)
            {
                ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "e03", "chara", "e226img.pak"), "e226_" + Still + ".img",
                    ListMissingSource), new string[] { "e226_" + Still }, ListWrittenName);
            }

            // Muska Racka's story pictures in i04h02 (e321img.pak), which programs 150 and 300 draw behind the characters (_DRAW_BG_SPRITE).
            for (int Still = 1; Still <= 3; ++Still)
            {
                ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "e04", "chara", "e321img.pak"), "e321_" + Still + ".img",
                    ListMissingSource), new string[] { "e321_" + Still }, ListWrittenName);
            }

            // Brownboo's sky as the moon ship's light falls (_DRAW_BG_SPRITE).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s04", "chara", "e211img.pak"), "e211_1.img", ListMissingSource),
                new string[] { "e211_1" }, ListWrittenName);

            // Matataki's story pictures, which _SP_SET_TEX / _DRAW_SPRITE show by name: Cacao's Fudoh stills (e121.chr), Fudoh's message in Goro's
            // house (e105img.chr) and the gate the old man shows in the dried Treant's cave (e132.chr).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "e02", "chara", "e121.chr"), "e121_1.img", ListMissingSource),
                new string[] { "e121_1" }, ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "e02", "chara", "e121.chr"), "e121_2.img", ListMissingSource),
                new string[] { "e121_2" }, ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "e02", "chara", "e121.chr"), "e121_3.img", ListMissingSource),
                new string[] { "e121_3" }, ListWrittenName);
            for (int Still = 1; Still <= 6; ++Still)
            {
                ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s01", "chara", "e105img.chr"), "105_" + Still + ".img",
                    ListMissingSource), new string[] { "105_" + Still }, ListWrittenName);
            }

            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s23", "chara", "e132.chr"), "gate.img", ListMissingSource),
                new string[] { "gate" }, ListWrittenName);

            // Norune's Atla lesson (F_a6e0): the pictures of e03img.pak's e3_1 to e3_5, which _DRAW_SPRITE shows by name.
            string[][] ArrayLessonPicture = new string[][] { new string[] { "e3_1_1", "e3_1_2" },
                new string[] { "e3_2_1", "e3_2_2", "e3_2_3", "e3_2_4", "e3_2_5", "e3_2_6", "e3_2_7" }, new string[] { "e3_3" }, new string[] { "e3_4" },
                new string[] { "e3_5" } };
            for (int L = 0; L < ArrayLessonPicture.Length; ++L)
            {
                ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "e01", "chara", "e03img.pak"), "e3_" + (L + 1) + ".img",
                    ListMissingSource), ArrayLessonPicture[L], ListWrittenName);
            }

            // The Divine Beast Cave's combat lessons and early scenes (program 199, F_277f4, F_2a024, F_2c830).
            for (int L = 0; L < ArrayCaveLessonBank.Length; ++L)
            {
                ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s99", "chara", ArrayCaveLessonPack[L]),
                    ArrayCaveLessonBank[L] + ".img", ListMissingSource), ArrayCaveLessonPicture[L], ListWrittenName);
            }

            // The Black Knight's name card, which the Demon Shaft's program 199 draws (boss_7 of gedit/s78/chara/boss.pak).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s78", "chara", "boss.pak"), "boss_7.img", ListMissingSource),
                new string[] { "boss_7" }, ListWrittenName);

            for (int P = 0; P < ArrayStoryStillPack.Length; ++P)
            {
                foreach (string StillName in ArrayStoryStillName[P])
                {
                    ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, ArrayStoryStillPack[P]), StillName + ".img", ListMissingSource),
                        new string[] { StillName }, ListWrittenName);
                }
            }

            //DrawDay: the towns' day banner (whatsday of the US English esys_2.pak, the language's esys).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "system", "esys_2.pak"), DungeonDayBanner.PictureName + ".img",
                ListMissingSource), new string[] { DungeonDayBanner.PictureName }, ListWrittenName);

            //ParamDraw and EdDrawClock: the building mode's cursor, the plate under a part's name and the towns' clock (syst08, pnplate and dayclock of the
            //same esys, in its system.img).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "system", "esys_2.pak"), "system.img", ListMissingSource),
                new string[] { GeoramaNamePlate.CursorSheetName, GeoramaNamePlate.PlateSheetName, TownClock.PictureName }, ListWrittenName);

            //EdDrawLensFlare: the towns' lens flare picture (lensfler, which every town's img.pak carries; Queens East Harbor's is taken).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s09", "img.pak"), "lensfler.img", ListMissingSource),
                new string[] { DungeonLensFlare.PictureName }, ListWrittenName);

            //InitEventItemSelect: the event item window's board (eventmnu of the menu language's eventmnu2.pak).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(MenuFolder, "eventmnu2.pak"), "eventmnu.img", ListMissingSource), new string[] { "eventmnu" },
                ListWrittenName);

            //FishMenuTextureLoad and FishRecordTextureEnter: the fishing exchange's board, the records' and their messages; the board that refuses
            //a bait; the rings on the water (EffectHamon, the same in every town's img.pak); the towns' help messages (EditSystemMes).
            string FishingMenuPackPath = Path.Combine(MenuFolder, "fishmenu.pac");
            ExportInterfaceTextures(ReadPackMember(FishingMenuPackPath, "fishing.img", ListMissingSource), new string[] { FishingContent.ExchangeSheetName },
                ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(Path.Combine(MenuFolder, "fishrec.pak"), "fishrec.img", ListMissingSource),
                new string[] { FishingContent.RecordSheetName }, ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(Path.Combine(MenuFolder, "eventmnu2.pak"), "fishmnu.img", ListMissingSource),
                new string[] { FishingContent.BaitSheetName }, ListWrittenName);
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "s09", "img.pak"), "effect.img", ListMissingSource),
                new string[] { FishingContent.RippleSheetName }, ListWrittenName);

            //EffectSmoke, EffectWaterSpray: the chimneys' smoke and the waterfall's spray, in the same bank.
            ExportInterfaceTextures(ReadPackMember(Path.Combine(UnpackedFolder, "gedit", "e02", "img.pak"), "effect.img", ListMissingSource),
                new string[] { DungeonTownPuffs.SmokeSheetName, DungeonTownPuffs.SpraySheetName }, ListWrittenName);
            CopyPackMember(FishingMenuPackPath, "fishmes.bin", BrightSkyContent.DataPath + FishingContent.MenuMessagePath, ListMissingSource);
            CopyPackMember(Path.Combine(MenuFolder, "eventmnu2.pak"), "eventuse.bin", BrightSkyContent.DataPath + FishingContent.RefusalMessagePath, ListMissingSource);
            string HelpMessagePath = Path.Combine(UnpackedFolder, FishingContent.HelpMessagePath);
            if (File.Exists(HelpMessagePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(BrightSkyContent.DataPath + FishingContent.HelpMessagePath));
                File.Copy(HelpMessagePath, BrightSkyContent.DataPath + FishingContent.HelpMessagePath, true);
            }
            else
            {
                ListMissingSource.Add(FishingContent.HelpMessagePath);
            }

            //StartQuickChange: the quick change ring's portraits, money plate and Stand-in Powder icon (quickchara of quickchr.pac's quickchr.img).
            ExportInterfaceTextures(ReadPackMember(Path.Combine(MenuFolder, "quickchr.pac"), "quickchr.img", ListMissingSource), new string[] { "quickchara" },
                ListWrittenName);

            //CRunEffect: the run dust's two sheets, which the game loads from the cave's effect folder (texdata__2).
            ExportInterfaceTextures(ReadFile(Path.Combine(UnpackedFolder, "dun", "d01", "effect", "fx_foot.img"), ListMissingSource), new string[] { "fx_foot", "fx_foot2" },
                ListWrittenName);

            //DrawWaterLing: the rings on healing water are a cell of d00e01, which water_sp.chr of maindat.pac carries.
            byte[] ArraySplash = ReadPackMember(Path.Combine(UnpackedFolder, "dun", "pack", "maindat.pac"), "water_sp.chr", ListMissingSource);
            if (ArraySplash != null)
            {
                byte[] ArraySplashImage = DarkCloudPack.GetMember(ArraySplash, "water_sp.img");
                if (ArraySplashImage == null)
                {
                    ListMissingSource.Add("maindat.pac/water_sp.chr/water_sp.img");
                }

                ExportInterfaceTextures(ArraySplashImage, new string[] { "d00e01" }, ListWrittenName);
            }

            //GoldTex: the sheet CRandomItem draws the money and items on the ground with, gatekey0 and the dungeon's number plus 1 (gatekey01 to gatekey07).
            for (int D = 0; D < ArrayDungeonName.Length; ++D)
            {
                string GoldSheetName = "gatekey0" + (D + 1);
                ExportInterfaceTextures(ReadPackMember(DungeonTexturePackPath, GoldSheetName + ".img", ListMissingSource), new string[] { GoldSheetName }, ListWrittenName);
            }

            //LoadStartLogo: each dungeon's floor title (floor00 to floor06) from dun/img/us/dname0N.img, the folder the US build reads (NameExchg).
            for (int D = 0; D < ArrayDungeonName.Length; ++D)
            {
                ExportInterfaceTextures(ReadFile(Path.Combine(UnpackedFolder, "dun", "img", "us", "dname0" + D + ".img"), ListMissingSource), new string[] { "floor0" + D },
                    ListWrittenName);
            }

            //DrawMiniMap: each dungeon's mini map tiles (MINIMAP_IMG, minimapN.img of its dNNmain packs). Every bank names its picture
            //minimap1, so each is written under its file's name.
            for (int D = 0; D < ArrayDungeonName.Length; ++D)
            {
                string MiniMapName = "minimap" + (D + 1);
                string MapPackPath = Path.Combine(UnpackedFolder, "dun", "mpd_pack", "d0" + (D + 1) + "main_a.mpd");
                ExportRenamedInterfaceTexture(ReadPackMember(MapPackPath, MiniMapName + ".img", ListMissingSource), MiniMapName, ListWrittenName);
            }

            //InitDunEnterMenu: the entrance board (dunenter), the floor names and digits (kaisou), the same in every dungeon's
            //commenu/dunenter/dunenterN.pak, and each dungeon's own background (frame), written as dunframe0 to dunframe6.
            for (int D = 0; D < ArrayDungeonName.Length; ++D)
            {
                byte[] ArrayEntranceBank = ReadPackMember(Path.Combine(MenuFolder, "dunenter", "dunenter" + D + ".pak"), "dunenter.img", ListMissingSource);
                ExportInterfaceTextures(ArrayEntranceBank, new string[] { "dunenter", "kaisou" }, ListWrittenName);
                ExportNamedInterfaceTexture(ArrayEntranceBank, "frame", "dunframe" + D, ListWrittenName);
            }

            //DngEscapeMsgInit: the town picture behind the floor exit window (d0No of commenu/d0No.img, N one past the dungeon's number).
            for (int D = 0; D < ArrayDungeonName.Length; ++D)
            {
                string TownName = "d0" + (D + 1) + "o";
                ExportInterfaceTextures(ReadFile(Path.Combine(UnpackedFolder, "commenu", TownName + ".img"), ListMissingSource), new string[] { TownName }, ListWrittenName);
            }

            ListReport.Add("Wrote " + ListWrittenName.Count + " interface textures into " + BrightSkyContent.InterfacePath + ": " + string.Join(", ", ListWrittenName) + ".");
            if (ListMissingSource.Count > 0)
            {
                ListReport.Add("Interface texture files not found: " + string.Join(", ", ListMissingSource) + ".");
            }
        }

        /// <summary>
        /// The dungeons' sound effects, one WAV file per sound number of each dungeon sound set (sound/set/snd100.snd to snd110.snd), one per voice
        /// sound of each character's voice set (sound/voice/voiceN.snd, which SndVoiceLoad loads for the controlled character) and one per special
        /// sound (sound/special/spN.snd). A number goes through the executable's tables the way GetSeInfo reads them: 100 to 299 through the set's
        /// basic table (the first number of TABLE in its cfg, 1 for the dungeon table), 300 to 399 through the chapter table its second number picks,
        /// 400 to 499 through the voice set's table (voice_info), any other through se_info. The entry gives a program, a key and a port, and the port
        /// is the bank the set's list loaded there, by the sixth letter of its name. Each file plays at the rate of its key's pitch and carries the
        /// default volume of sound/tbl/setbl.txt, full when the program and key have no row there (half for a special sound).
        /// </summary>
        private void ImportSounds()
        {
            List<string> ListMissingSource = new List<string>();
            string SoundFolder = Path.Combine(UnpackedFolder, "sound");
            byte[] ArrayVolumeTable = ReadFile(Path.Combine(SoundFolder, "tbl", "setbl.txt"), ListMissingSource);
            if (ArrayVolumeTable == null || !Executable.HasAddress(SoundInfoAddress, SoundNumberCount * SoundInfoSize)
                || !Executable.HasAddress(DungeonSoundInfoAddress, BasicSoundInfoCount * SoundInfoSize) || !Executable.HasAddress(TownSoundInfoAddress, BasicSoundInfoCount * SoundInfoSize)
                || !Executable.HasAddress(ChapterSoundTablesAddress, ChapterSoundTableCount * 4) || !Executable.HasAddress(VoiceSoundTablesAddress, VoiceSoundTableCount * 4)
                || !Executable.HasAddress(SpecialSoundInfoAddress, SpecialSoundCount * SoundInfoSize))
            {
                ListReport.Add("No sound was imported: sound/tbl/setbl.txt or the executable's sound tables are missing.");
                return;
            }

            Dictionary<int, int> DicSoundVolume = ReadSoundVolumes(ArrayVolumeTable);
            List<int> ListTableAddress = GetSoundTableAddresses();

            int WrittenCount = 0;
            foreach (int S in GetDungeonSoundSets())
            {
                byte[] ArrayPack = ReadFile(Path.Combine(SoundFolder, "set", "snd" + S + ".snd"), ListMissingSource);
                if (ArrayPack == null)
                {
                    continue;
                }

                Dictionary<int, DarkCloudSoundBank> DicBankByPort = new Dictionary<int, DarkCloudSoundBank>();
                ReadSoundBanks(ArrayPack, "snd" + S, DicBankByPort);

                int BasicTableIndex;
                int ChapterTableIndex;
                byte[] ArraySetConfig = DarkCloudPack.GetMember(ArrayPack, "snd" + S + ".cfg");
                ReadSoundTableIndexes(ArraySetConfig, out BasicTableIndex, out ChapterTableIndex);
                DarkCloudReverb SetReverb = ReadSoundReverb(ArraySetConfig);

                int BasicTableAddress = 0;
                if (BasicTableIndex == TownSoundTable)
                {
                    BasicTableAddress = TownSoundInfoAddress;
                }
                else if (BasicTableIndex == DungeonSoundTable)
                {
                    BasicTableAddress = DungeonSoundInfoAddress;
                }

                int ChapterTableAddress = 0;
                if (ChapterTableIndex >= 0 && ChapterTableIndex < ChapterSoundTableCount)
                {
                    ChapterTableAddress = Executable.ReadInt32(ChapterSoundTablesAddress + ChapterTableIndex * 4);
                }

                int ChapterTableCount = GetSoundTableCount(ChapterTableAddress, ListTableAddress);

                for (int N = 0; N < SoundNumberCount; ++N)
                {
                    if (N >= FirstVoiceSound && N < FirstOtherSound)
                    {
                        continue;
                    }

                    int InfoAddress = GetSoundInfoAddress(N, BasicTableAddress, ChapterTableAddress, ChapterTableCount, 0, 0);
                    if (InfoAddress < 0)
                    {
                        continue;
                    }

                    int Port = Executable.ReadSignedByte(InfoAddress + 3);
                    if (Port < 0)
                    {
                        Port = DefaultSoundPort;
                    }

                    if (ExportSound(InfoAddress, Port, FullSoundVolume, DicBankByPort, DicSoundVolume, SetReverb, BrightSkyContent.GetSoundPath(S, N)))
                    {
                        ++WrittenCount;
                    }
                }
            }

            int VoiceWrittenCount = 0;
            for (int V = 0; V < VoiceSetCount; ++V)
            {
                byte[] ArrayVoicePack = ReadFile(Path.Combine(SoundFolder, "voice", "voice" + V + ".snd"), ListMissingSource);
                int VoiceTableAddress = Executable.ReadInt32(VoiceSoundTablesAddress + V * 4);
                if (ArrayVoicePack == null || VoiceTableAddress == 0)
                {
                    continue;
                }

                Dictionary<int, DarkCloudSoundBank> DicVoiceBankByPort = new Dictionary<int, DarkCloudSoundBank>();
                ReadSoundBanks(ArrayVoicePack, "voice" + V, DicVoiceBankByPort);
                int VoiceTableCount = GetSoundTableCount(VoiceTableAddress, ListTableAddress);
                for (int N = FirstVoiceSound; N < FirstOtherSound && N - FirstVoiceSound < VoiceTableCount; ++N)
                {
                    int InfoAddress = VoiceTableAddress + (N - FirstVoiceSound) * SoundInfoSize;
                    int Port = Executable.ReadSignedByte(InfoAddress + 3);
                    if (Port < 0)
                    {
                        Port = DefaultSoundPort;
                    }

                    if (ExportSound(InfoAddress, Port, FullSoundVolume, DicVoiceBankByPort, DicSoundVolume, null, BrightSkyContent.GetVoicePath(V, N)))
                    {
                        ++VoiceWrittenCount;
                    }
                }
            }

            int SpecialWrittenCount = 0;
            for (int P = 0; P < SpecialSoundCount; ++P)
            {
                string SpecialPackPath = Path.Combine(SoundFolder, "special", "sp" + P + ".snd");
                if (!File.Exists(SpecialPackPath))
                {
                    continue;
                }

                Dictionary<int, DarkCloudSoundBank> DicSpecialBankByPort = new Dictionary<int, DarkCloudSoundBank>();
                ReadSoundBanks(File.ReadAllBytes(SpecialPackPath), "sp" + P, DicSpecialBankByPort);
                if (ExportSound(SpecialSoundInfoAddress + P * SoundInfoSize, SpecialSoundPort, SpecialSoundDefaultVolume, DicSpecialBankByPort, DicSoundVolume, null,
                    BrightSkyContent.GetSpecialSoundPath(P)))
                {
                    ++SpecialWrittenCount;
                }
            }

            ListReport.Add("Wrote " + WrittenCount + " sound effects of sets snd" + FirstDungeonSoundSet + " to snd" + LastDungeonSoundSet + " and snd" + FirstBossSoundSet
                + " to snd" + LastBossSoundSet + ", snd" + EventSoundSet + " and the scene maps' sets, " + VoiceWrittenCount
                + " voice sounds of the " + CharacterVoiceSetCount + " characters and of fishing and " + SpecialWrittenCount + " special sounds into " + BrightSkyContent.SoundsPath + ".");
            if (ListMissingSource.Count > 0)
            {
                ListReport.Add("Sound files not found: " + string.Join(", ", ListMissingSource) + ".");
            }
        }

        /// <summary>
        /// InitEastKingEvent: the paintings of the East King's twelve memories (st, and the third's st1, of st.img in the language's eastk/st{n}.pak)
        /// and their messages, the same in every pack.
        /// </summary>
        private void ImportMemories(string MenuFolder, List<string> ListWrittenName, List<string> ListMissingSource)
        {
            for (int M = 0; M < MemoryScene.MemoryCount; ++M)
            {
                ExportPrefixedInterfaceTextures(ReadPackMember(GetMemoryPackPath(MenuFolder, M), "st.img", ListMissingSource),
                    new string[] { GeoramaMenuFiles.MemoryTextureName, GeoramaMenuFiles.SecondMemoryTextureName }, GeoramaMenuFiles.GetMemoryTextureName(M, string.Empty),
                    ListWrittenName);
            }

            CopyPackMember(GetMemoryPackPath(MenuFolder, 0), "eastking.bin", BrightSkyContent.DataPath + GeoramaMenuFiles.MemoryMessagePath, ListMissingSource);
        }

        /// <summary>
        /// InitMenuManual and ManualImgLoad: the Manuals page's arrows and messages (the language's manual/mndata.pak), and the pictures of every
        /// entry (manual/m{n}.pac, those from the fourth on in m{n}b.pac), prefixed.
        /// </summary>
        private void ImportManual(string MenuFolder, List<string> ListWrittenName, List<string> ListMissingSource)
        {
            string ManualFolder = Path.Combine(MenuFolder, "manual");
            string DataPackPath = Path.Combine(ManualFolder, "mndata.pak");
            ExportInterfaceTextures(ReadPackMember(DataPackPath, "mncursor.img", ListMissingSource), new string[] { ManualPage.CursorSheetName }, ListWrittenName);
            CopyPackMember(DataPackPath, "manual.bin", BrightSkyContent.DataPath + ManualPage.MessagePath, ListMissingSource);

            for (int C = 0; C < ManualPage.CategoryCount; ++C)
            {
                for (int E = 0; E < ManualPage.GetEntryCount(C); ++E)
                {
                    int PictureCount = ManualPage.GetPictureCount(C, E);
                    string[] ArrayPictureName = new string[PictureCount];
                    for (int P = 0; P < PictureCount; ++P)
                    {
                        ArrayPictureName[P] = ManualPage.GetPictureName(C, E, P);
                    }

                    string PackName = "m" + ((C + 1) * 10 + E);
                    string BankName = (C + 1) + "_" + (E + 1);
                    ExportPrefixedInterfaceTextures(ReadPackMember(Path.Combine(ManualFolder, PackName + ".pac"), BankName + ".img", ListMissingSource),
                        ArrayPictureName, ManualPage.PicturePrefix, ListWrittenName);
                    if (PictureCount > ManualPage.FirstPackPictureCount)
                    {
                        ExportPrefixedInterfaceTextures(ReadPackMember(Path.Combine(ManualFolder, PackName + "b.pac"), BankName + "b.img", ListMissingSource),
                            ArrayPictureName, ManualPage.PicturePrefix, ListWrittenName);
                    }
                }
            }
        }

        private static string GetMemoryPackPath(string MenuFolder, int MemoryNumber)
        {
            return Path.Combine(MenuFolder, "eastk", "st" + (MemoryNumber + 1) + ".pak");
        }

        /// <summary>
        /// The music of the Divine Beast Cave, the Wise Owl Forest and the Shipwreck, one looping stereo WAV file per sequence: sequence 0 of each
        /// music set of ArrayImportedMusicSet (sound/bgm/bgmN.snd, the floors' music, Dran's, Masterutan's and the Ice Queen's, the event battles' 20, and the
        /// Divine Beast Cave's floor 8 duel's 105 and its end's 35) and sequence 0 of the ambient port of each set of
        /// ArrayBattleMusicSoundSet (the battle music the game lays over the floors' music, and the attract movie's ambience). The towns' ambience is the
        /// ambient port of their SOUND_SET, one sequence per part of the day (EdAmbientPlay); the ending closes on Norune's night. A set's list names its bank and its sequences in order; a
        /// sequence plays with the bank of the same sixth letter, at the default volume sound/tbl/sqtbl.txt gives its name. A sequence the table
        /// does not name is not counted, as the game skips it.
        /// </summary>
        private void ImportMusic()
        {
            List<string> ListMissingSource = new List<string>();
            string SoundFolder = Path.Combine(UnpackedFolder, "sound");
            byte[] ArrayVolumeTable = ReadFile(Path.Combine(SoundFolder, "tbl", "sqtbl.txt"), ListMissingSource);
            if (ArrayVolumeTable == null)
            {
                ListReport.Add("No music was imported: sound/tbl/sqtbl.txt is missing.");
                return;
            }

            Dictionary<string, int> DicSequenceVolume = ReadSequenceVolumes(ArrayVolumeTable);
            int WrittenCount = 0;
            float Peak = 0f;

            // The towns the player walks in play their own music (their cfg's BGM_NO), such as Muska Racka's 4, over the ambience of the hour. A map
            // whose clock stands only plays the day's.
            List<int> ListMusicSet = new List<int>(ArrayImportedMusicSet);
            List<string> ListAmbientPath = new List<string>();
            foreach (DungeonFloorSetup ActiveSetup in DungeonFloorSetup.CreateDungeons())
            {
                foreach (DungeonSceneMap ActiveSceneMap in ActiveSetup.ListSceneMap)
                {
                    string SceneConfigPath = Path.Combine(UnpackedFolder, ActiveSceneMap.ConfigPath);
                    if (!ActiveSceneMap.IsWalkable || !File.Exists(SceneConfigPath))
                    {
                        continue;
                    }

                    DungeonPartSet TownPartSet = new DungeonPartSet(SceneConfigPath);
                    int TownMusicSet = TownPartSet.MusicNumber;
                    if (TownMusicSet != DungeonPartSet.NoMusic && !ListMusicSet.Contains(TownMusicSet))
                    {
                        ListMusicSet.Add(TownMusicSet);
                    }

                    if (TownPartSet.SoundSetNumber == DungeonPartSet.NoSoundSet || TownPartSet.IsAmbientOff)
                    {
                        continue;
                    }

                    for (int T = 0; T < DungeonPartSet.PeriodCount; ++T)
                    {
                        string AmbientPath = BrightSkyContent.GetAmbientMusicPath(TownPartSet.SoundSetNumber, T);
                        if ((TownPartSet.IsTimeStopped && T != TownPartSet.GetAmbientTrack()) || ListAmbientPath.Contains(AmbientPath))
                        {
                            continue;
                        }

                        ListAmbientPath.Add(AmbientPath);
                        byte[] ArrayTownPack = ReadFile(Path.Combine(SoundFolder, "set", "snd" + TownPartSet.SoundSetNumber + ".snd"), ListMissingSource);
                        if (ExportMusic(ArrayTownPack, "snd" + TownPartSet.SoundSetNumber, AmbientBankLetter, DicSequenceVolume, T, AmbientPath, ref Peak))
                        {
                            ++WrittenCount;
                        }
                    }
                }
            }

            foreach (int ActiveMusicSet in ListMusicSet)
            {
                byte[] ArrayPack = ReadFile(Path.Combine(SoundFolder, "bgm", "bgm" + ActiveMusicSet + ".snd"), ListMissingSource);
                if (ExportMusic(ArrayPack, "bgm" + ActiveMusicSet, MusicBankLetter, DicSequenceVolume, ImportedTrack,
                    BrightSkyContent.GetMusicPath(ActiveMusicSet, ImportedTrack), ref Peak))
                {
                    ++WrittenCount;
                }
            }

            foreach (int BattleMusicSoundSet in ArrayBattleMusicSoundSet)
            {
                byte[] ArraySoundPack = ReadFile(Path.Combine(SoundFolder, "set", "snd" + BattleMusicSoundSet + ".snd"), ListMissingSource);
                if (ExportMusic(ArraySoundPack, "snd" + BattleMusicSoundSet, AmbientBankLetter, DicSequenceVolume, ImportedTrack,
                    BrightSkyContent.GetAmbientMusicPath(BattleMusicSoundSet, ImportedTrack), ref Peak))
                {
                    ++WrittenCount;
                }
            }

            ListReport.Add("Wrote " + WrittenCount + " music files into " + BrightSkyContent.MusicPath + " (loudest sample at " + Peak.ToString("0.00") + " of full scale).");
            if (ListMissingSource.Count > 0)
            {
                ListReport.Add("Music files not found: " + string.Join(", ", ListMissingSource) + ".");
            }
        }

        /// <summary>
        /// Plays sequence Track of the set's list with the bank of BankLetter and writes it to MusicPath at the sequence's default volume.
        /// Peak keeps the loudest sample written, as a share of full scale. False when the set, its bank or that sequence is missing.
        /// </summary>
        private static bool ExportMusic(byte[] ArrayPack, string SetName, char BankLetter, Dictionary<string, int> DicSequenceVolume, int Track, string MusicPath,
            ref float Peak)
        {
            if (ArrayPack == null)
            {
                return false;
            }

            return WriteMusic(ArrayPack, SetName, BankLetter, DicSequenceVolume, ReadSoundReverb(DarkCloudPack.GetMember(ArrayPack, SetName + ".cfg")), Track, MusicPath,
                ref Peak);
        }

        /// <summary>
        /// ExportMusic with the reverb given, for the opening's lists, whose code sets it.
        /// </summary>
        public static bool WriteMusic(byte[] ArrayPack, string SetName, char BankLetter, Dictionary<string, int> DicSequenceVolume, DarkCloudReverb SetReverb,
            int Track, string MusicPath, ref float Peak)
        {
            if (ArrayPack == null)
            {
                return false;
            }

            byte[] ArrayList = DarkCloudPack.GetMember(ArrayPack, SetName + ".txt");
            if (ArrayList == null)
            {
                return false;
            }

            DarkCloudSoundBank Bank = null;
            List<string> ListSequenceName = new List<string>();

            foreach (string ActiveLine in Encoding.ASCII.GetString(ArrayList).Split('\n'))
            {
                if (ActiveLine.Length < SoundListNameLength || ActiveLine[SoundBankLetterIndex] != BankLetter)
                {
                    continue;
                }

                string MemberName = ActiveLine.Substring(0, SoundListNameLength);
                if (MemberName.EndsWith(".hd") && Bank == null)
                {
                    string SampleDataName = MemberName.Substring(0, SoundListNameLength - 2) + "bd";
                    Bank = new DarkCloudSoundBank(DarkCloudPack.GetMember(ArrayPack, MemberName), DarkCloudPack.GetMember(ArrayPack, SampleDataName));
                }
                else if (MemberName.EndsWith(".sq") && DicSequenceVolume.ContainsKey(MemberName))
                {
                    ListSequenceName.Add(MemberName);
                }
            }

            if (Bank == null || !Bank.IsValid || ListSequenceName.Count <= Track)
            {
                return false;
            }

            string SequenceName = ListSequenceName[Track];
            List<DarkCloudSequence> ListSequence = DarkCloudSequence.ReadSequences(DarkCloudPack.GetMember(ArrayPack, SequenceName));
            if (ListSequence.Count == 0)
            {
                return false;
            }

            DarkCloudSequenceRenderer Renderer = new DarkCloudSequenceRenderer(Bank, ListSequence[0], SetReverb);
            float Gain = DicSequenceVolume[SequenceName] / (float)FullSequenceVolume;
            int LoopStart;
            short[] ArraySample = Renderer.Render(Gain, out LoopStart);
            Peak = Math.Max(Peak, Renderer.Peak * Gain);

            Directory.CreateDirectory(Path.GetDirectoryName(MusicPath));
            File.WriteAllBytes(MusicPath, DarkCloudSoundBank.GetWave(ArraySample, StereoChannels, DarkCloudSequenceRenderer.OutputRate, 1f, LoopStart));
            return true;
        }

        /// <summary>
        /// The sets a dungeon plays its effects from: each dungeon's (map + 100, SndSoundLoad) and each boss fight's, which the dungeon's event
        /// script loads when the fight starts (_LOAD_SOUND_SET; 200 for Dran: set 100 with his monster bank), then the SOUND_SET of each scene
        /// map the dungeons jump to (19 for Queens' East Harbor and its sea).
        /// </summary>
        private List<int> GetDungeonSoundSets()
        {
            List<int> ListSoundSet = new List<int>();
            for (int S = FirstDungeonSoundSet; S <= LastDungeonSoundSet; ++S)
            {
                ListSoundSet.Add(S);
            }

            for (int S = FirstBossSoundSet; S <= LastBossSoundSet; ++S)
            {
                ListSoundSet.Add(S);
            }

            ListSoundSet.Add(EventSoundSet);
            ListSoundSet.Add(OpeningContent.AttractSoundSet);
            foreach (int ScriptSoundSet in ArrayScriptSoundSet)
            {
                if (!ListSoundSet.Contains(ScriptSoundSet))
                {
                    ListSoundSet.Add(ScriptSoundSet);
                }
            }

            foreach (DungeonFloorSetup ActiveSetup in DungeonFloorSetup.CreateDungeons())
            {
                foreach (DungeonSceneMap ActiveSceneMap in ActiveSetup.ListSceneMap)
                {
                    string SceneConfigPath = Path.Combine(UnpackedFolder, ActiveSceneMap.ConfigPath);
                    if (!File.Exists(SceneConfigPath))
                    {
                        continue;
                    }

                    int SceneSoundSet = new DungeonPartSet(SceneConfigPath).SoundSetNumber;
                    if (SceneSoundSet != DungeonPartSet.NoSoundSet && !ListSoundSet.Contains(SceneSoundSet))
                    {
                        ListSoundSet.Add(SceneSoundSet);
                    }
                }
            }

            return ListSoundSet;
        }

        /// <summary>
        /// Writes the sound of the program and key at InfoAddress, played by the bank of Port, at its default volume: the row of setbl.txt for that
        /// program and key, or DefaultVolume. False when the entry is empty (program -1) or the bank has no sample for that key.
        /// A sound whose sample sends to the reverb is written at 48000 Hz with the reverb of SetReverb (its set's configuration); without one, or for
        /// a sample that does not send, it plays at its own rate as decoded. Voices and special sounds are left dry: they play with whichever set is loaded.
        /// </summary>
        private bool ExportSound(int InfoAddress, int Port, int DefaultVolume, Dictionary<int, DarkCloudSoundBank> DicBankByPort, Dictionary<int, int> DicSoundVolume,
            DarkCloudReverb SetReverb, string SoundPath)
        {
            int Program = Executable.ReadSignedByte(InfoAddress);
            int Key = Executable.ReadSignedByte(InfoAddress + 1);
            if (Program < 0 || Key < 0 || !DicBankByPort.ContainsKey(Port))
            {
                return false;
            }

            return WriteSound(DicBankByPort[Port], Program, Key, DefaultVolume, DicSoundVolume, SetReverb, SoundPath);
        }

        /// <summary>
        /// Writes a program's key of a bank as ExportSound does. False when the bank has no sample for it.
        /// </summary>
        public static bool WriteSound(DarkCloudSoundBank Bank, int Program, int Key, int DefaultVolume, Dictionary<int, int> DicSoundVolume, DarkCloudReverb SetReverb,
            string SoundPath)
        {
            DarkCloudBankNote Note = Bank.GetBankNote(Program, Key);
            if (Note == null)
            {
                return false;
            }

            int LoopStart;
            short[] ArraySample = Bank.DecodeVag(Note.VagOffset, Note.IsLooping, out LoopStart);
            if (ArraySample.Length == 0)
            {
                return false;
            }

            int Volume = DefaultVolume;
            int VolumeKey = GetSoundVolumeKey(Program, Key);
            if (DicSoundVolume.ContainsKey(VolumeKey))
            {
                Volume = DicSoundVolume[VolumeKey];
            }

            Directory.CreateDirectory(Path.GetDirectoryName(SoundPath));
            float SoundGain = Note.Gain * Volume / FullSoundVolume;
            if (SetReverb != null && Note.IsReverbSent)
            {
                int ReverbLoopStart;
                short[] ArrayReverbSample = SetReverb.AddToMono(ArraySample, Note.PlaybackRate, SoundGain, LoopStart, out ReverbLoopStart);
                File.WriteAllBytes(SoundPath, DarkCloudSoundBank.GetWave(ArrayReverbSample, 1, DarkCloudReverb.OutputRate, 1f, ReverbLoopStart));
                return true;
            }

            File.WriteAllBytes(SoundPath, DarkCloudSoundBank.GetWave(ArraySample, 1, (int)Math.Round(Note.PlaybackRate), SoundGain, LoopStart));
            return true;
        }

        /// <summary>
        /// The 6-byte entry of SoundNumber in the table GetSeInfo picks for it, or -1 when the number is past the end of that table.
        /// A table address of 0 means the set has no such table, so the number falls through to se_info.
        /// </summary>
        private static int GetSoundInfoAddress(int SoundNumber, int BasicTableAddress, int ChapterTableAddress, int ChapterTableCount, int VoiceTableAddress, int VoiceTableCount)
        {
            int TableAddress = SoundInfoAddress;
            int Index = SoundNumber;
            int Count = SoundNumberCount;

            if (SoundNumber >= FirstBasicSound && SoundNumber < FirstChapterSound && BasicTableAddress != 0)
            {
                TableAddress = BasicTableAddress;
                Index = SoundNumber - FirstBasicSound;
                Count = BasicSoundInfoCount;
            }
            else if (SoundNumber >= FirstChapterSound && SoundNumber < FirstVoiceSound && ChapterTableAddress != 0)
            {
                TableAddress = ChapterTableAddress;
                Index = SoundNumber - FirstChapterSound;
                Count = ChapterTableCount;
            }
            else if (SoundNumber >= FirstVoiceSound && SoundNumber < FirstOtherSound && VoiceTableAddress != 0)
            {
                TableAddress = VoiceTableAddress;
                Index = SoundNumber - FirstVoiceSound;
                Count = VoiceTableCount;
            }

            if (Index >= Count)
            {
                return -1;
            }

            return TableAddress + Index * SoundInfoSize;
        }

        /// <summary>
        /// Where every sound table starts: se_info, the basic tables, the pointer arrays and the chapter and voice tables they point to.
        /// A chapter or voice table ends where the next table starts.
        /// </summary>
        private List<int> GetSoundTableAddresses()
        {
            List<int> ListTableAddress = new List<int>();
            ListTableAddress.Add(SoundInfoAddress);
            ListTableAddress.Add(TownSoundInfoAddress);
            ListTableAddress.Add(DungeonSoundInfoAddress);
            ListTableAddress.Add(ChapterSoundTablesAddress);
            ListTableAddress.Add(VoiceSoundTablesAddress);
            ListTableAddress.Add(SpecialSoundInfoAddress);

            for (int C = 0; C < ChapterSoundTableCount; ++C)
            {
                int TableAddress = Executable.ReadInt32(ChapterSoundTablesAddress + C * 4);
                if (TableAddress != 0)
                {
                    ListTableAddress.Add(TableAddress);
                }
            }

            for (int V = 0; V < VoiceSoundTableCount; ++V)
            {
                int TableAddress = Executable.ReadInt32(VoiceSoundTablesAddress + V * 4);
                if (TableAddress != 0)
                {
                    ListTableAddress.Add(TableAddress);
                }
            }

            return ListTableAddress;
        }

        /// <summary>
        /// How many entries the table at TableAddress holds: up to the next table, at most one per number of its hundred. 0 for no table.
        /// </summary>
        private int GetSoundTableCount(int TableAddress, List<int> ListTableAddress)
        {
            if (TableAddress == 0)
            {
                return 0;
            }

            int NextAddress = int.MaxValue;
            foreach (int ActiveAddress in ListTableAddress)
            {
                if (ActiveAddress > TableAddress && ActiveAddress < NextAddress)
                {
                    NextAddress = ActiveAddress;
                }
            }

            int Count = (int)Math.Min(SoundsPerTable, ((long)NextAddress - TableAddress) / SoundInfoSize);
            if (!Executable.HasAddress(TableAddress, Count * SoundInfoSize))
            {
                return 0;
            }

            return Count;
        }

        /// <summary>
        /// The banks a set's list (SetName.txt in the pack) loads, by port. The game copies the first 9 characters of each line; a name ending in .hd is a bank,
        /// its .bd is the same name ending in bd, and the sixth letter picks the ports it plays on. Missing, empty or broken banks are left out.
        /// </summary>
        public static void ReadSoundBanks(byte[] ArrayPack, string SetName, Dictionary<int, DarkCloudSoundBank> DicBankByPort)
        {
            if (ArrayPack == null)
            {
                return;
            }

            byte[] ArrayList = DarkCloudPack.GetMember(ArrayPack, SetName + ".txt");
            if (ArrayList == null)
            {
                return;
            }

            foreach (string ActiveLine in Encoding.ASCII.GetString(ArrayList).Split('\n'))
            {
                if (ActiveLine.Length < SoundListNameLength)
                {
                    continue;
                }

                string BankName = ActiveLine.Substring(0, SoundListNameLength);
                if (!BankName.EndsWith(".hd"))
                {
                    continue;
                }

                string SampleDataName = BankName.Substring(0, SoundListNameLength - 2) + "bd";
                DarkCloudSoundBank NewBank = new DarkCloudSoundBank(DarkCloudPack.GetMember(ArrayPack, BankName), DarkCloudPack.GetMember(ArrayPack, SampleDataName));
                if (!NewBank.IsValid)
                {
                    continue;
                }

                foreach (int ActivePort in GetSoundBankPorts(BankName[SoundBankLetterIndex]))
                {
                    DicBankByPort[ActivePort] = NewBank;
                }
            }
        }

        /// <summary>
        /// The ports LoadHdBd_X binds a bank to, by the sixth letter of its name: a for the music, c for ambient loops, e for the battle layer,
        /// g for monsters, i for the basic sounds (on two ports), m for menus, q for special sounds and s for a character's voice.
        /// </summary>
        private static int[] GetSoundBankPorts(char BankLetter)
        {
            switch (BankLetter)
            {
                case 'a':
                    return new int[] { 0 };

                case 'c':
                    return new int[] { 15 };

                case 'e':
                    return new int[] { 1 };

                case 'g':
                    return new int[] { 10 };

                case 'i':
                    return new int[] { 14, 2 };

                case 'm':
                    return new int[] { 13 };

                case 'q':
                    return new int[] { SpecialSoundPort };

                case 's':
                    return new int[] { 11 };

                default:
                    return new int[0];
            }
        }

        /// <summary>
        /// The reverb of a set's configuration (REVERBE mode, depth: CommandREVERBE, which SetSoundFile and SetBGMFile hand to CSound::SetReverb),
        /// or null when it has none or it adds nothing.
        /// </summary>
        private static DarkCloudReverb ReadSoundReverb(byte[] ArrayConfig)
        {
            if (ArrayConfig == null)
            {
                return null;
            }

            string[] ArrayToken = Encoding.ASCII.GetString(ArrayConfig).Split(ArraySoundTableSeparator, StringSplitOptions.RemoveEmptyEntries);
            for (int T = 0; T + 2 < ArrayToken.Length; ++T)
            {
                int Mode;
                int Depth;
                if (ArrayToken[T] == "REVERBE" && int.TryParse(ArrayToken[T + 1], out Mode) && int.TryParse(ArrayToken[T + 2], out Depth))
                {
                    return DarkCloudReverb.Create(Mode, Depth);
                }
            }

            return null;
        }

        /// <summary>
        /// The two numbers of TABLE in a set's cfg (LoadSoundInfo): the basic table and the chapter table. -1 for both without a cfg or a TABLE line.
        /// </summary>
        private static void ReadSoundTableIndexes(byte[] ArrayConfig, out int BasicTableIndex, out int ChapterTableIndex)
        {
            BasicTableIndex = -1;
            ChapterTableIndex = -1;
            if (ArrayConfig == null)
            {
                return;
            }

            string[] ArrayToken = Encoding.ASCII.GetString(ArrayConfig).Split(ArraySoundTableSeparator, StringSplitOptions.RemoveEmptyEntries);
            for (int T = 0; T + 2 < ArrayToken.Length; ++T)
            {
                if (ArrayToken[T] == "TABLE")
                {
                    int.TryParse(ArrayToken[T + 1], out BasicTableIndex);
                    int.TryParse(ArrayToken[T + 2], out ChapterTableIndex);
                    return;
                }
            }
        }

        /// <summary>
        /// The volume of each program and key in setbl.txt (LoadSeInf): after the header line, rows of program, key and volume. The first row of a pair wins.
        /// </summary>
        public static Dictionary<int, int> ReadSoundVolumes(byte[] ArrayVolumeTable)
        {
            Dictionary<int, int> DicSoundVolume = new Dictionary<int, int>();
            string[] ArrayLine = Encoding.ASCII.GetString(ArrayVolumeTable).Split('\n');

            for (int L = 1; L < ArrayLine.Length; ++L)
            {
                string[] ArrayValue = ArrayLine[L].Split(ArraySoundTableSeparator, StringSplitOptions.RemoveEmptyEntries);
                int Program;
                int Key;
                int Volume;
                if (ArrayValue.Length < 3 || !int.TryParse(ArrayValue[0], out Program) || !int.TryParse(ArrayValue[1], out Key) || !int.TryParse(ArrayValue[2], out Volume))
                {
                    continue;
                }

                int VolumeKey = GetSoundVolumeKey(Program, Key);
                if (!DicSoundVolume.ContainsKey(VolumeKey))
                {
                    DicSoundVolume.Add(VolumeKey, Volume);
                }
            }

            return DicSoundVolume;
        }

        /// <summary>
        /// The default volume of each sequence in sqtbl.txt (the game's sq_inf_tbl): after the header line, rows of a sequence name and its volume.
        /// The first row of a name wins.
        /// </summary>
        public static Dictionary<string, int> ReadSequenceVolumes(byte[] ArrayVolumeTable)
        {
            Dictionary<string, int> DicSequenceVolume = new Dictionary<string, int>();
            string[] ArrayLine = Encoding.ASCII.GetString(ArrayVolumeTable).Split('\n');

            for (int L = 1; L < ArrayLine.Length; ++L)
            {
                string[] ArrayField = ArrayLine[L].Split(ArraySoundTableSeparator, StringSplitOptions.RemoveEmptyEntries);
                int Volume;
                if (ArrayField.Length >= 2 && int.TryParse(ArrayField[1], out Volume) && !DicSequenceVolume.ContainsKey(ArrayField[0]))
                {
                    DicSequenceVolume.Add(ArrayField[0], Volume);
                }
            }

            return DicSequenceVolume;
        }

        private static int GetSoundVolumeKey(int Program, int Key)
        {
            return Program * 256 + Key;
        }

        /// <summary>
        /// The message font (GaijiDataTbl), each glyph with the letter the messages write with its code, saved beside the gaiji picture.
        /// </summary>
        private void ImportGaijiFont()
        {
            GaijiFont NewFont = new GaijiFont();
            for (int R = 0; R < GaijiRowMaximum; ++R)
            {
                int RowAddress = GaijiTableAddress + R * GaijiRowSize;
                int Code = Executable.ReadInt32(RowAddress);
                if (Code == GaijiTableEnd)
                {
                    break;
                }

                NewFont.ListGlyph.Add(new GaijiGlyph(Code, Executable.ReadInt32(RowAddress + 4), Executable.ReadInt32(RowAddress + 8), Executable.ReadInt32(RowAddress + 12),
                    Executable.ReadInt32(RowAddress + 16), Executable.ReadInt32(RowAddress + 20), Executable.ReadInt32(RowAddress + 24), Executable.ReadInt32(RowAddress + 28),
                    DarkCloudMessages.GetLetter(Code)));
            }

            Directory.CreateDirectory(Path.GetDirectoryName(GaijiFont.FontPath));
            FileStream FS = new FileStream(GaijiFont.FontPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
            NewFont.Save(BW);
            BW.Close();
            FS.Close();

            ListReport.Add("Wrote the " + NewFont.ListGlyph.Count + " glyphs of the message font into " + GaijiFont.FontPath + ".");
        }

        private static void ExportInterfaceTextures(byte[] ArrayBank, string[] ArrayTextureName, List<string> ListWrittenName)
        {
            if (ArrayBank == null)
            {
                return;
            }

            foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(ArrayBank))
            {
                if (Array.IndexOf(ArrayTextureName, ActivePicture.Name) < 0 || ListWrittenName.Contains(ActivePicture.Name))
                {
                    continue;
                }

                ActivePicture.SavePng(BrightSkyContent.InterfacePath + ActivePicture.Name + BrightSkyContent.InterfaceExtension);
                ListWrittenName.Add(ActivePicture.Name);
            }
        }

        /// <summary>
        /// The named pictures of a bank, each written as Prefix + its name.
        /// </summary>
        private static void ExportPrefixedInterfaceTextures(byte[] ArrayBank, string[] ArrayTextureName, string Prefix, List<string> ListWrittenName)
        {
            if (ArrayBank == null)
            {
                return;
            }

            foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(ArrayBank))
            {
                string FileName = Prefix + ActivePicture.Name;
                if (Array.IndexOf(ArrayTextureName, ActivePicture.Name) < 0 || ListWrittenName.Contains(FileName))
                {
                    continue;
                }

                ActivePicture.SavePng(BrightSkyContent.InterfacePath + FileName + BrightSkyContent.InterfaceExtension);
                ListWrittenName.Add(FileName);
            }
        }

        /// <summary>
        /// The first picture of the bank, written as FileName.
        /// </summary>
        private static void ExportRenamedInterfaceTexture(byte[] ArrayBank, string FileName, List<string> ListWrittenName)
        {
            if (ArrayBank == null)
            {
                return;
            }

            foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(ArrayBank))
            {
                ActivePicture.SavePng(BrightSkyContent.InterfacePath + FileName + BrightSkyContent.InterfaceExtension);
                ListWrittenName.Add(FileName);
                return;
            }
        }

        /// <summary>
        /// The bank's picture named PictureName, written as FileName.
        /// </summary>
        private static void ExportNamedInterfaceTexture(byte[] ArrayBank, string PictureName, string FileName, List<string> ListWrittenName)
        {
            if (ArrayBank == null)
            {
                return;
            }

            foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(ArrayBank))
            {
                if (ActivePicture.Name == PictureName)
                {
                    ActivePicture.SavePng(BrightSkyContent.InterfacePath + FileName + BrightSkyContent.InterfaceExtension);
                    ListWrittenName.Add(FileName);
                    return;
                }
            }
        }

        public static byte[] ReadFile(string FilePath, List<string> ListMissingSource)
        {
            if (!File.Exists(FilePath))
            {
                ListMissingSource.Add(FilePath);
                return null;
            }

            return File.ReadAllBytes(FilePath);
        }

        private static void CopyPackMember(string PackPath, string MemberName, string TargetPath, List<string> ListMissingSource)
        {
            byte[] ArrayMember = ReadPackMember(PackPath, MemberName, ListMissingSource);
            if (ArrayMember == null)
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(TargetPath));
            File.WriteAllBytes(TargetPath, ArrayMember);
        }

        public static byte[] ReadPackMember(string PackPath, string MemberName, List<string> ListMissingSource)
        {
            byte[] ArrayPack = ReadFile(PackPath, ListMissingSource);
            if (ArrayPack == null)
            {
                return null;
            }

            byte[] ArrayMember = DarkCloudPack.GetMember(ArrayPack, MemberName);
            if (ArrayMember == null)
            {
                ListMissingSource.Add(PackPath + "/" + MemberName);
            }

            return ArrayMember;
        }

        private int ImportMonsters()
        {
            ListRenamedPath.Clear();
            ListMonsterPathByNumber.Clear();
            HashSet<string> SetUsedPath = new HashSet<string>();

            for (int M = 0; M < MonsterCount; ++M)
            {
                int MonsterAddress = MonsterTableAddress + M * MonsterSize;
                string ModelName = Executable.ReadString(MonsterAddress, 16);

                Monster NewMonster = new Monster();
                NewMonster.Name = DungeonMessages.GetMessage(Executable.ReadInt16(MonsterAddress + 0x7C) + MonsterNameMessageOffset).Replace('\n', ' ').Trim();
                NewMonster.Kind = GetMonsterKind(Executable.ReadInt16(MonsterAddress + 0x78));
                NewMonster.ModelPath = MonsterFolder + ModelName;

                for (int A = 1; A < 4; ++A)
                {
                    string AttachedModelName = Executable.ReadString(MonsterAddress + A * 16, 16);
                    if (AttachedModelName.Length > 0)
                    {
                        MonsterAttachment NewAttachment = new MonsterAttachment(MonsterFolder + AttachedModelName);
                        byte[] ArrayAttachmentConfig = ReadMonsterConfig(NewMonster, AttachedModelName);
                        if (ArrayAttachmentConfig != null)
                        {
                            foreach (DarkCloudMotionKey ActiveKey in DarkCloudMotionKey.ReadKeys(ArrayAttachmentConfig))
                            {
                                NewAttachment.ListMotion.Add(new MonsterMotion(ActiveKey.Start, ActiveKey.End, ActiveKey.Speed));
                            }
                        }

                        NewMonster.ListAttachment.Add(NewAttachment);
                    }
                }

                NewMonster.ScriptPath = MonsterFolder + Executable.ReadString(MonsterAddress + 0x40, 16);
                NewMonster.MaximumHP = Executable.ReadInt32(MonsterAddress + 0x50);

                int FamilyIndex = Executable.ReadInt16(MonsterAddress + 0x54);
                if (FamilyIndex >= 0 && FamilyIndex < ArrayMonsterFamily.Length)
                {
                    NewMonster.Family = ArrayMonsterFamily[FamilyIndex];
                }

                NewMonster.FireRate = Executable.ReadInt16(MonsterAddress + 0x56);
                NewMonster.IceRate = Executable.ReadInt16(MonsterAddress + 0x58);
                NewMonster.ThunderRate = Executable.ReadInt16(MonsterAddress + 0x5A);
                NewMonster.WindRate = Executable.ReadInt16(MonsterAddress + 0x5C);
                NewMonster.HolyRate = Executable.ReadInt16(MonsterAddress + 0x5E);
                NewMonster.CollisionRadius = Executable.ReadSingle(MonsterAddress + 0x60);
                NewMonster.Defense = Executable.ReadInt16(MonsterAddress + 0x64);
                NewMonster.Hardness = Executable.ReadInt16(MonsterAddress + 0x66);
                NewMonster.Abs = Executable.ReadInt16(MonsterAddress + 0x6C);
                NewMonster.Money = Executable.ReadInt32(MonsterAddress + 0x70);
                NewMonster.MoneyChance = Executable.ReadInt32(MonsterAddress + 0x74);
                NewMonster.StealItem = GetItemNameByNumber(Executable.ReadInt16(MonsterAddress + 0x80));
                NewMonster.DropsItems = Executable.ReadInt16(MonsterAddress + 0x82) != 0;
                NewMonster.ItemDamageRate = Executable.ReadInt16(MonsterAddress + 0x84);
                NewMonster.StatusChance = Executable.ReadInt16(MonsterAddress + 0x86);
                NewMonster.RareItem = GetItemNameByNumber(Executable.ReadInt16(MonsterAddress + 0x88));
                NewMonster.ToanDamageRate = Executable.ReadInt16(MonsterAddress + 0x8A);
                NewMonster.XiaoDamageRate = Executable.ReadInt16(MonsterAddress + 0x8C);
                NewMonster.GoroDamageRate = Executable.ReadInt16(MonsterAddress + 0x8E);
                NewMonster.RubyDamageRate = Executable.ReadInt16(MonsterAddress + 0x90);
                NewMonster.UngagaDamageRate = Executable.ReadInt16(MonsterAddress + 0x92);
                NewMonster.OsmondDamageRate = Executable.ReadInt16(MonsterAddress + 0x94);
                NewMonster.KnockbackScale = Executable.ReadSingle(MonsterAddress + 0x98);

                ImportMonsterMotions(NewMonster, ModelName);

                for (int S = 0; S < ShotsPerMonster; ++S)
                {
                    int ShotEffect = Executable.ReadInt16(MonsterAddress + 0x68 + S * 2);
                    if (ShotEffect >= 0)
                    {
                        NewMonster.ListShot.Add(ReadShot(NewMonster, ShotEffect));
                    }
                }

                string FileName = NewMonster.Name;
                if (FileName.Length == 0)
                {
                    FileName = ModelName;
                }

                string MonsterPath = GetUniquePath(SetUsedPath, string.Empty, FileName, M);
                ListMonsterPathByNumber.Add(MonsterPath);
                WriteFile(Monster.ContentPath + MonsterPath + Monster.FileExtension, NewMonster);
            }

            AddRenamedPathReport("Monsters");
            ImportBeeSwarmPicture();
            return MonsterCount;
        }

        /// <summary>
        /// The picture DrawBee draws the King's Curse's spirit with (c15a03 of c15a.chr's c15a01.img), which no TEX_ANIME line names.
        /// </summary>
        private void ImportBeeSwarmPicture()
        {
            string PackPath = Path.Combine(UnpackedFolder, DungeonBeeSwarm.PicturePackPath.Replace('/', Path.DirectorySeparatorChar) + ".chr");
            if (!File.Exists(PackPath))
            {
                ListReport.Add("No swarm picture: " + PackPath + " is missing.");
                return;
            }

            byte[] ArrayPack = File.ReadAllBytes(PackPath);
            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
            {
                byte[] ArrayBank = DarkCloudPack.GetMember(ArrayPack, MemberName);
                if (!MemberName.EndsWith(".img") || ArrayBank == null || !DarkCloudTextureBank.IsBank(ArrayBank))
                {
                    continue;
                }

                foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(ArrayBank))
                {
                    if (ActivePicture.Name == DungeonBeeSwarm.PictureName)
                    {
                        ActivePicture.SavePng(BrightSkyContent.GetCharacterPicturePath(DungeonBeeSwarm.PicturePackPath, ActivePicture.Name));
                        return;
                    }
                }
            }

            ListReport.Add("No swarm picture: " + DungeonBeeSwarm.PictureName + " is not in " + PackPath + ".");
        }

        /// <summary>
        /// The KEY lines of the model's info.cfg become the monster's motions, so its script's key frames match the exported animations; its
        /// SHADOW_MODEL names the model drawn as its shadow. The script itself is the game's .stb file, copied with the other data files.
        /// </summary>
        private void ImportMonsterMotions(Monster NewMonster, string ModelName)
        {
            byte[] ArrayConfig = ReadMonsterConfig(NewMonster, ModelName);
            if (ArrayConfig == null)
            {
                return;
            }

            foreach (DarkCloudMotionKey ActiveKey in DarkCloudMotionKey.ReadKeys(ArrayConfig))
            {
                NewMonster.ListMotion.Add(new MonsterMotion(ActiveKey.Start, ActiveKey.End, ActiveKey.Speed));
            }

            NewMonster.BodyHeight = ReadConfigBodyHeight(ArrayConfig);
            NewMonster.ShadowModelName = DarkCloudCharacters.ReadModelName(ArrayConfig, DarkCloudCharacters.ShadowModelTag);
            ImportMonsterTextureAnimations(NewMonster, ModelName, ArrayConfig);
        }

        /// <summary>
        /// The TEX_ANIME groups of the model's info.cfg, and every picture of the pack's texture banks they name as a PNG file. LoadCFGFile drops a
        /// record whose source or destination it cannot find (TexManager.GetTexture), and TexAnime only draws on the monsters' texture block,
        /// so a record naming a picture outside the pack (e62a's e14a02, b3_reiki's f_boll) is left out.
        /// </summary>
        private void ImportMonsterTextureAnimations(Monster NewMonster, string ModelName, byte[] ArrayConfig)
        {
            List<MonsterTextureGroup> ListGroup = DarkCloudTextureAnimations.ReadGroups(ArrayConfig);
            if (ListGroup.Count == 0)
            {
                return;
            }

            string CharacterPath = MonsterFolder + ModelName;
            byte[] ArrayPack = File.ReadAllBytes(Path.Combine(UnpackedFolder, "dun", "monstor", ModelName + ".chr"));
            Dictionary<string, DarkCloudPicture> DicPictureByName = new Dictionary<string, DarkCloudPicture>();
            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
            {
                byte[] ArrayBank = DarkCloudPack.GetMember(ArrayPack, MemberName);
                if (!MemberName.EndsWith(".img") || ArrayBank == null || !DarkCloudTextureBank.IsBank(ArrayBank))
                {
                    continue;
                }

                foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(ArrayBank))
                {
                    if (!DicPictureByName.ContainsKey(ActivePicture.Name))
                    {
                        DicPictureByName.Add(ActivePicture.Name, ActivePicture);
                    }
                }
            }

            HashSet<string> SetSavedPicture = new HashSet<string>();
            HashSet<string> SetMissingPicture = new HashSet<string>();
            string MonsterLabel = NewMonster.Name;
            if (MonsterLabel.Length == 0)
            {
                MonsterLabel = ModelName;
            }

            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                for (int F = ActiveGroup.ListFrame.Count - 1; F >= 0; --F)
                {
                    MonsterTextureFrame ActiveFrame = ActiveGroup.ListFrame[F];
                    if (!DicPictureByName.ContainsKey(ActiveFrame.SourceName) || !DicPictureByName.ContainsKey(ActiveFrame.DestinationName))
                    {
                        string MissingName = ActiveFrame.SourceName;
                        if (DicPictureByName.ContainsKey(MissingName))
                        {
                            MissingName = ActiveFrame.DestinationName;
                        }

                        if (SetMissingPicture.Add(MissingName))
                        {
                            ListReport.Add("The texture animations of " + MonsterLabel + " name " + MissingName + ", which " + ModelName
                                + ".chr does not hold; its records are left out, as the game's are when it is not on the monsters' texture block.");
                        }

                        ActiveGroup.ListFrame.RemoveAt(F);
                        continue;
                    }

                    SavePicture(DicPictureByName[ActiveFrame.SourceName], CharacterPath, SetSavedPicture);
                    SavePicture(DicPictureByName[ActiveFrame.DestinationName], CharacterPath, SetSavedPicture);
                }

                NewMonster.ListTextureGroup.Add(ActiveGroup);
            }
        }

        private static void SavePicture(DarkCloudPicture ActivePicture, string CharacterPath, HashSet<string> SetSavedPicture)
        {
            if (SetSavedPicture.Add(ActivePicture.Name))
            {
                ActivePicture.SavePng(BrightSkyContent.GetCharacterPicturePath(CharacterPath, ActivePicture.Name));
            }
        }

        /// <summary>
        /// The info.cfg of a model of dun/monstor (the monster's own or one it carries), or null with a line in the report.
        /// </summary>
        private byte[] ReadMonsterConfig(Monster NewMonster, string ModelName)
        {
            string CharacterPackPath = Path.Combine(UnpackedFolder, "dun", "monstor", ModelName + ".chr");
            if (!File.Exists(CharacterPackPath))
            {
                ListReport.Add("The motions of " + NewMonster.Name + " need " + CharacterPackPath + ".");
                return null;
            }

            byte[] ArrayConfig = DarkCloudPack.GetMember(File.ReadAllBytes(CharacterPackPath), "info.cfg");
            if (ArrayConfig == null)
            {
                ListReport.Add("The motions of " + NewMonster.Name + " need info.cfg in " + CharacterPackPath + ".");
            }

            return ArrayConfig;
        }

        /// <summary>
        /// A shot effect of BtEntryEffectTbl (BT_SHOT_EFFECT, 0x70 bytes): its model, its four phases and their sounds, its hit and the explosion
        /// it can end in.
        /// The motions of its model come from the KEY lines of the .cfg file in dun/effect/name.chr.
        /// </summary>
        private MonsterShot ReadShot(Monster NewMonster, int ShotEffect)
        {
            MonsterShot NewShot = new MonsterShot();
            NewShot.EffectNumber = ShotEffect;

            if (ShotEffect >= ShotEffectCount)
            {
                ListReport.Add(NewMonster.Name + " fires shot effect " + ShotEffect + ", past the end of the table.");
                return NewShot;
            }

            int ShotAddress = Executable.ReadInt32(ShotEffectTableAddress + ShotEffect * 4);
            string ModelName = Executable.ReadString(ShotAddress, 16);

            NewShot.ModelPath = EffectFolder + ModelName;
            NewShot.IsStationary = Executable.ReadInt32(ShotAddress + 0x10) != 0;
            NewShot.FacesFlight = Executable.ReadInt32(ShotAddress + 0x14) != 0;

            for (int P = 0; P < MonsterShot.PhaseCount; ++P)
            {
                NewShot.ArraySpeed[P] = Executable.ReadSingle(ShotAddress + 0x18 + P * 4);
                NewShot.ArrayRadius[P] = Executable.ReadSingle(ShotAddress + 0x28 + P * 4);
                NewShot.ArrayMotion[P] = Executable.ReadInt16(ShotAddress + 0x4C + P * 2);
                NewShot.ArraySound[P] = Executable.ReadInt32(ShotAddress + 0x60 + P * 4);
            }

            NewShot.FlightTicks = Executable.ReadInt32(ShotAddress + 0x38);
            NewShot.Damage = Executable.ReadInt32(ShotAddress + 0x3C);
            NewShot.HitFlags = Executable.ReadInt32(ShotAddress + 0x40);
            NewShot.HitKind = Executable.ReadInt32(ShotAddress + 0x44);
            NewShot.Target = Executable.ReadInt32(ShotAddress + 0x48);
            NewShot.ExplodesAtEnd = Executable.ReadInt16(ShotAddress + 0x54) == ShotEndsInBlast;
            NewShot.BlastScale = Executable.ReadSingle(ShotAddress + 0x58);
            NewShot.BlastDamage = Executable.ReadInt32(ShotAddress + 0x5C);

            string CharacterPackPath = Path.Combine(UnpackedFolder, "dun", "effect", ModelName + ".chr");
            if (!File.Exists(CharacterPackPath))
            {
                ListReport.Add("The shot of " + NewMonster.Name + " needs " + CharacterPackPath + ".");
                return NewShot;
            }

            byte[] ArrayConfig = DarkCloudPack.GetMember(File.ReadAllBytes(CharacterPackPath), ModelName + ".cfg");
            if (ArrayConfig == null)
            {
                ListReport.Add("The shot of " + NewMonster.Name + " needs " + ModelName + ".cfg in " + CharacterPackPath + ".");
                return NewShot;
            }

            foreach (DarkCloudMotionKey ActiveKey in DarkCloudMotionKey.ReadKeys(ArrayConfig))
            {
                NewShot.ListMotion.Add(new MonsterMotion(ActiveKey.Start, ActiveKey.End, ActiveKey.Speed));
            }

            return NewShot;
        }

        /// <summary>
        /// The item lists ItemPutListPtr[ListIndex] points to, ended by floor -1: each a floor's own list, or the early or late floors' list.
        /// </summary>
        private List<DungeonBoxItemSet> ReadBoxItemSets(int ListIndex, int RateAddress, HashSet<int> SetMissingItem)
        {
            List<DungeonBoxItemSet> ListSet = new List<DungeonBoxItemSet>();
            int SetAddress = Executable.ReadInt32(ItemPutListPointersAddress + ListIndex * 4);

            for (int Floor = Executable.ReadInt32(SetAddress); Floor != ItemPutListEnd; Floor = Executable.ReadInt32(SetAddress))
            {
                DungeonBoxItemSet NewSet = new DungeonBoxItemSet(DungeonBoxItemSet.BoxItemSetFloors.OneFloor, Floor);
                if (Floor == EarlyFloorsItemPutSet)
                {
                    NewSet = new DungeonBoxItemSet(DungeonBoxItemSet.BoxItemSetFloors.EarlyFloors, 0);
                }
                else if (Floor == LateFloorsItemPutSet)
                {
                    NewSet = new DungeonBoxItemSet(DungeonBoxItemSet.BoxItemSetFloors.LateFloors, 0);
                }

                int ItemCount = Math.Min(Executable.ReadInt32(SetAddress + 4), ItemPutSetItemCount);
                for (int I = 0; I < ItemCount; ++I)
                {
                    DungeonBoxItem NewItem = GetBoxItem(Executable.ReadInt32(SetAddress + 8 + I * 4), RateAddress, SetMissingItem);
                    if (NewItem != null)
                    {
                        NewSet.ListItem.Add(NewItem);
                    }
                }

                ListSet.Add(NewSet);
                SetAddress += ItemPutSetSize;
            }

            return ListSet;
        }

        /// <summary>
        /// A dungeon's enemy layout (BT_ENEMY_FLOOR): for each floor, the numbers of up to nine monsters, ended by -1. The game reads neither the
        /// value before a number nor the one after it (which adds up to 100 on a floor): it draws the monsters with even odds.
        /// </summary>
        public static List<DungeonMonsterSet> ReadMonsterSets(DarkCloudExecutable Executable, int LayoutAddress, int FloorCount, int MonsterCount,
            List<string> ListMonsterPathByNumber)
        {
            List<DungeonMonsterSet> ListMonsterSet = new List<DungeonMonsterSet>();
            for (int F = 0; F < FloorCount; ++F)
            {
                DungeonMonsterSet NewSet = new DungeonMonsterSet(F + 1, MonsterCount);
                for (int M = 0; M < EnemyLayoutCount; ++M)
                {
                    int MonsterNumber = Executable.ReadInt32(LayoutAddress + F * EnemyFloorSize + M * EnemyLayoutSize + 4);
                    if (MonsterNumber == EnemyLayoutEnd)
                    {
                        break;
                    }

                    NewSet.ListMonster.Add(new DungeonMonsterChoice(ListMonsterPathByNumber[MonsterNumber]));
                }

                ListMonsterSet.Add(NewSet);
            }

            return ListMonsterSet;
        }

        /// <summary>
        /// The seven dungeons' treasure box tables: the item lists of their front floors (ItemPutListPtr 0 to 6, a list per floor or for the
        /// floors before or from floorNum, ended by floor -1) and of their back floors (ItemPutListPtr 7 to 13), each item's refusal chance (ItemSetRateTbl, by item number), the Map and the
        /// Magical Crystal the first two small boxes hold (buildEventData), and where boxes and monsters stand on each map part
        /// (ItemFreeAreaAll, ended by part -1, at a tenth of world scale). Items the import did not write are reported and left out.
        /// Each dungeon also gets its event script (dun/script/d0N/event, which the asset copy copies), the Happy Clown's two sets
        /// (PieroItemListPtr, the early and the late floors), the items its script names by number (the Treasure Chest Key and the clown's)
        /// and the characters of dun/ex its script loads, and the monsters of its floors and back floors (BtEnemyLayoutList, BtUraEnemyLayoutList).
        /// The monsters must be imported first.
        /// </summary>
        private int ImportDungeons()
        {
            HashSet<int> SetMissingItem = new HashSet<int>();
            List<DungeonEventModel> ListEventModel = ReadEventModels();

            List<DungeonFloorSetup> ListDungeonSetup = DungeonFloorSetup.CreateDungeons();

            ReadTownBoxItems();
            for (int D = 0; D < DungeonCount; ++D)
            {
                DungeonDefinition NewDungeon = new DungeonDefinition();
                NewDungeon.Name = ArrayDungeonName[D];
                NewDungeon.MapNumber = D;
                NewDungeon.EventScriptPath = EventScriptFolder + (D + 1) + EventScriptName;
                NewDungeon.ListEventModel.AddRange(ListEventModel);
                NewDungeon.DividingFloor = Executable.ReadInt32(DividingFloorsAddress + D * 4);

                int RateAddress = Executable.ReadInt32(ItemSetRatePointersAddress + D * 4);
                NewDungeon.ListBoxItemSet.AddRange(ReadBoxItemSets(D, RateAddress, SetMissingItem));
                NewDungeon.ListBackFloorBoxItemSet.AddRange(ReadBoxItemSets(DungeonCount + D, RateAddress, SetMissingItem));

                DungeonBoxItem MapBoxItem = GetBoxItem(MapItem, RateAddress, SetMissingItem);
                DungeonBoxItem CrystalBoxItem = GetBoxItem(MagicalCrystalItem, RateAddress, SetMissingItem);
                if (MapBoxItem != null && CrystalBoxItem != null)
                {
                    NewDungeon.ListFirstSmallBoxItem.Add(new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Map, MapBoxItem.Path, MapBoxItem.ModelPath, MapBoxItem.RefusalRate));
                    NewDungeon.ListFirstSmallBoxItem.Add(new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.MagicalCrystal, CrystalBoxItem.Path, CrystalBoxItem.ModelPath,
                        CrystalBoxItem.RefusalRate));
                }

                int AreaAddress = Executable.ReadInt32(ItemFreeAreaPointersAddress + D * 4);
                for (int PartNumber = Executable.ReadSignedByte(AreaAddress); PartNumber != ItemFreeAreaEnd; PartNumber = Executable.ReadSignedByte(AreaAddress))
                {
                    DungeonBoxArea NewArea = new DungeonBoxArea();
                    NewArea.PartNumber = PartNumber;
                    NewArea.Direction = Executable.ReadSignedByte(AreaAddress + 2);

                    int RectCount = Math.Min(Executable.ReadSignedByte(AreaAddress + 1), ItemFreeRectCount);
                    for (int R = 0; R < RectCount; ++R)
                    {
                        int RectAddress = AreaAddress + 4 + R * ItemFreeRectSize;
                        NewArea.ListRect.Add(new DungeonBoxRect(Executable.ReadSingle(RectAddress) * ItemFreeAreaScale, Executable.ReadSingle(RectAddress + 4) * ItemFreeAreaScale,
                            Executable.ReadSingle(RectAddress + 8) * ItemFreeAreaScale, Executable.ReadSingle(RectAddress + 12) * ItemFreeAreaScale,
                            Executable.ReadSingle(RectAddress + 16) * ItemFreeAreaScale, Executable.ReadSingle(RectAddress + 20) * ItemFreeAreaScale));
                    }

                    NewDungeon.ListBoxArea.Add(NewArea);
                    AreaAddress += ItemFreeAreaSize;
                }

                ImportClownItems(NewDungeon, D, RateAddress, SetMissingItem);
                ImportShops(NewDungeon, SetMissingItem);
                ImportAtla(NewDungeon, D);
                ImportTrapCircle(NewDungeon);

                int FloorCount = ListDungeonSetup[D].FloorCount;
                NewDungeon.ListFloorMonsterSet.AddRange(ReadMonsterSets(Executable, Executable.ReadInt32(EnemyLayoutPointersAddress + D * 4), FloorCount,
                    DungeonMonsterSet.DefaultMonsterCount, ListMonsterPathByNumber));
                NewDungeon.ListBackFloorMonsterSet.AddRange(ReadMonsterSets(Executable, Executable.ReadInt32(BackFloorEnemyLayoutPointersAddress + D * 4), FloorCount,
                    DungeonMonsterSet.BackFloorMonsterCount, ListMonsterPathByNumber));

                WriteFile(DungeonDefinition.ContentPath + NewDungeon.Name + DungeonDefinition.FileExtension, NewDungeon);
            }

            if (SetMissingItem.Count > 0)
            {
                List<int> ListMissingItem = new List<int>(SetMissingItem);
                ListMissingItem.Sort();
                ListReport.Add("Treasure box items left out because the import did not write them: " + string.Join(", ", ListMissingItem) + ".");
            }

            return DungeonCount;
        }

        /// <summary>
        /// BtAtraListMake's tables for the dungeon: its centre and last floors, the floors it never puts an Atla on, and its Atla lines with the
        /// names GetAtraMsgNo gives them.
        /// </summary>
        private void ImportAtla(DungeonDefinition NewDungeon, int D)
        {
            if (D >= AtlaDungeonCount)
            {
                return;
            }

            if (TownMessages == null)
            {
                TownMessages = ReadTownMessages();
            }

            NewDungeon.AtlaCenterFloor = Executable.ReadInt32(AtlaCenterFloorsAddress + D * 4);
            NewDungeon.AtlaLastFloor = Executable.ReadInt32(AtlaMaximumFloorsAddress + D * 4);

            int NoEntryAddress = Executable.ReadInt32(AtlaNoEntryPointersAddress + D * 4);
            for (int F = 0; F < AtlaFloorListCount; ++F)
            {
                int Floor = Executable.ReadInt32(NoEntryAddress + F * 4);
                if (Floor == AtlaListEnd)
                {
                    break;
                }

                NewDungeon.ListNoAtlaFloor.Add(Floor);
            }

            int AppearAddress = Executable.ReadInt32(AtlaAppearPointersAddress + D * 4);
            for (int Id = Executable.ReadInt32(AppearAddress); Id != AtlaListEnd; Id = Executable.ReadInt32(AppearAddress))
            {
                int Floor = Executable.ReadInt32(AppearAddress + 4);
                int Count = Executable.ReadInt32(AppearAddress + 8);
                NewDungeon.ListAtla.Add(new DungeonAtla(Id, Floor, Count, GetAtlaName(D, Id)));
                AppearAddress += AtlaAppearSize;
            }
        }

        /// <summary>
        /// The TEX_ANIME groups of the trap circle (trap01.chr of dun/pack/maindat.pac, which every dungeon loads), and the pictures they name as
        /// PNG files beside its model; a record naming a picture the pack does not hold is left out, as LoadCFGFile drops it.
        /// </summary>
        private void ImportTrapCircle(DungeonDefinition NewDungeon)
        {
            List<string> ListMissingSource = new List<string>();
            byte[] ArrayCircle = ReadPackMember(Path.Combine(UnpackedFolder, "dun", "pack", "maindat.pac"), DungeonTrapCircles.ModelName + ".chr", ListMissingSource);
            byte[] ArrayConfig = null;
            if (ArrayCircle != null)
            {
                ArrayConfig = DarkCloudPack.GetMember(ArrayCircle, "info.cfg");
            }

            if (ArrayConfig == null)
            {
                ListReport.Add("The trap circles have no texture animations: maindat.pac/" + DungeonTrapCircles.ModelName + ".chr/info.cfg is missing.");
                return;
            }

            Dictionary<string, DarkCloudPicture> DicPictureByName = new Dictionary<string, DarkCloudPicture>();
            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayCircle))
            {
                byte[] ArrayBank = DarkCloudPack.GetMember(ArrayCircle, MemberName);
                if (!MemberName.EndsWith(".img") || ArrayBank == null || !DarkCloudTextureBank.IsBank(ArrayBank))
                {
                    continue;
                }

                foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(ArrayBank))
                {
                    if (!DicPictureByName.ContainsKey(ActivePicture.Name))
                    {
                        DicPictureByName.Add(ActivePicture.Name, ActivePicture);
                    }
                }
            }

            HashSet<string> SetSavedPicture = new HashSet<string>();
            foreach (MonsterTextureGroup ActiveGroup in DarkCloudTextureAnimations.ReadGroups(ArrayConfig))
            {
                for (int F = ActiveGroup.ListFrame.Count - 1; F >= 0; --F)
                {
                    MonsterTextureFrame ActiveFrame = ActiveGroup.ListFrame[F];
                    if (!DicPictureByName.ContainsKey(ActiveFrame.SourceName) || !DicPictureByName.ContainsKey(ActiveFrame.DestinationName))
                    {
                        ActiveGroup.ListFrame.RemoveAt(F);
                        continue;
                    }

                    SavePicture(DicPictureByName[ActiveFrame.SourceName], DungeonTrapCircles.PicturePackPath, SetSavedPicture);
                    SavePicture(DicPictureByName[ActiveFrame.DestinationName], DungeonTrapCircles.PicturePackPath, SetSavedPicture);
                }

                NewDungeon.ListTrapCircleTextureGroup.Add(ActiveGroup);
            }
        }

        /// <summary>
        /// GetAtraMsgNo's name of an Atla of the town; empty for a number outside the 100 elements or without the town messages.
        /// </summary>
        private string GetAtlaName(int Town, int Id)
        {
            if (TownMessages == null || Id < 0 || Id >= EditElementCount)
            {
                return string.Empty;
            }

            int MessageNumber = Executable.ReadInt32(EditElementDataAddress + (Town * EditElementCount + Id) * EditElementSize + 4)
                + Town * AtlaMessageTownStep + AtlaMessageBase;
            if (Id >= AtlaFirstElement)
            {
                MessageNumber += AtlaMessageElementStep;
            }

            if (Id >= AtlaSecondElements)
            {
                MessageNumber += AtlaMessageElementStep;
            }

            return TownMessages.GetMessage(MessageNumber);
        }

        /// <summary>
        /// GetPieroItem's two sets of the dungeon (PieroItemList, entry 0 before floorNum, 1 from it), each a count per list then 64 numbers per
        /// list, and the script items: the Treasure Chest Key, the event battles' gems, the nest's flute, pendant and Serpent Sword, the cave's
        /// skeleton boxes, its duel's prize, the Shipwreck's Hook, Music Box Key and fish, the key of its room gates (216 plus the dungeon's
        /// number) and every item of the sets. Items the import did not write are left out.
        /// </summary>
        /// <summary>
        /// The game's item shops (ItemShopList2) into every dungeon, whose towns' talks open them by number: each list's goods up to its -1, as
        /// the items, weapons and attachments imported for those numbers.
        /// </summary>
        private void ImportShops(DungeonDefinition NewDungeon, HashSet<int> SetMissingItem)
        {
            for (int S = 0; S < ItemShopCount; ++S)
            {
                DungeonShop NewShop = new DungeonShop(S);
                for (int G = 0; G < ItemShopGoodsCount; ++G)
                {
                    int ItemNumber = Executable.ReadInt16(ItemShopListAddress + (S * ItemShopGoodsCount + G) * 2);
                    if (ItemNumber < 0)
                    {
                        break;
                    }

                    DungeonBoxItem Goods;
                    if (!DicBoxItemByItemNumber.TryGetValue(ItemNumber, out Goods))
                    {
                        SetMissingItem.Add(ItemNumber);
                        continue;
                    }

                    NewShop.ListGoods.Add(new DungeonBoxItem(Goods.Kind, Goods.Path, Goods.ModelPath, 0));
                }

                NewDungeon.ListShop.Add(NewShop);
            }
        }

        /// <summary>
        /// The items of the treasure boxes of every town map and house (the EPARTS_FUNC_ITEM_BOX records of their .scn), such as the Horned Key
        /// of Dran's Windmill: each dungeon's file names them, as its towns give them.
        /// </summary>
        private void ReadTownBoxItems()
        {
            ListTownBoxItemNumber.Clear();
            string TownFolder = Path.Combine(UnpackedFolder, "gedit");
            if (!Directory.Exists(TownFolder))
            {
                ListReport.Add("No town treasure boxes: " + TownFolder + " is missing.");
                return;
            }

            foreach (string ScenePath in Directory.GetFiles(TownFolder, "*.scn", SearchOption.AllDirectories))
            {
                foreach (DungeonSceneFunction ActiveFunction in DungeonSceneFunction.ReadAll(ScenePath))
                {
                    int ItemNumber = (int)ActiveFunction.Values.X;
                    if (ActiveFunction.Kind == DungeonSceneFunction.ItemBoxKind && ItemNumber > 0 && !ListTownBoxItemNumber.Contains(ItemNumber))
                    {
                        ListTownBoxItemNumber.Add(ItemNumber);
                    }
                }
            }

            ListTownBoxItemNumber.Sort();
        }

        private void ImportClownItems(DungeonDefinition NewDungeon, int D, int RateAddress, HashSet<int> SetMissingItem)
        {
            HashSet<int> SetScriptItemNumber = new HashSet<int>();
            List<int> ListScriptItemNumber = new List<int>();
            ListScriptItemNumber.Add(TreasureKeyItem);
            SetScriptItemNumber.Add(TreasureKeyItem);
            for (int G = 0; G < EventBattleGemCount; ++G)
            {
                ListScriptItemNumber.Add(EventBattleFirstGem + G);
                SetScriptItemNumber.Add(EventBattleFirstGem + G);
            }

            ListScriptItemNumber.Add(OddToneFluteItem);
            SetScriptItemNumber.Add(OddToneFluteItem);
            ListScriptItemNumber.Add(BonePendantItem);
            SetScriptItemNumber.Add(BonePendantItem);
            ListScriptItemNumber.Add(SerpentSwordItem);
            SetScriptItemNumber.Add(SerpentSwordItem);
            foreach (int ItemNumber in ArraySkeletonBoxItem)
            {
                ListScriptItemNumber.Add(ItemNumber);
                SetScriptItemNumber.Add(ItemNumber);
            }

            ListScriptItemNumber.Add(DuelPrizeItem);
            SetScriptItemNumber.Add(DuelPrizeItem);
            foreach (int ItemNumber in ArrayShipwreckScriptItem)
            {
                ListScriptItemNumber.Add(ItemNumber);
                SetScriptItemNumber.Add(ItemNumber);
            }

            foreach (int ItemNumber in ArrayNoruneScriptItem)
            {
                if (SetScriptItemNumber.Add(ItemNumber))
                {
                    ListScriptItemNumber.Add(ItemNumber);
                }
            }

            foreach (int ItemNumber in ArrayQueensScriptItem)
            {
                if (SetScriptItemNumber.Add(ItemNumber))
                {
                    ListScriptItemNumber.Add(ItemNumber);
                }
            }

            foreach (int ItemNumber in ArrayMatatakiScriptItem)
            {
                if (SetScriptItemNumber.Add(ItemNumber))
                {
                    ListScriptItemNumber.Add(ItemNumber);
                }
            }

            foreach (int ItemNumber in ArraySunMoonTempleScriptItem)
            {
                ListScriptItemNumber.Add(ItemNumber);
                SetScriptItemNumber.Add(ItemNumber);
            }

            foreach (int ItemNumber in ArrayMoonSeaScriptItem)
            {
                ListScriptItemNumber.Add(ItemNumber);
                SetScriptItemNumber.Add(ItemNumber);
            }

            foreach (int ItemNumber in ArrayGalleryOfTimeScriptItem)
            {
                ListScriptItemNumber.Add(ItemNumber);
                SetScriptItemNumber.Add(ItemNumber);
            }

            foreach (int ItemNumber in ArrayDemonShaftScriptItem)
            {
                ListScriptItemNumber.Add(ItemNumber);
                SetScriptItemNumber.Add(ItemNumber);
            }

            foreach (int ItemNumber in ArrayFishingItem)
            {
                if (SetScriptItemNumber.Add(ItemNumber))
                {
                    ListScriptItemNumber.Add(ItemNumber);
                }
            }

            foreach (int ItemNumber in ListTownBoxItemNumber)
            {
                if (SetScriptItemNumber.Add(ItemNumber))
                {
                    ListScriptItemNumber.Add(ItemNumber);
                }
            }

            ListScriptItemNumber.Add(DungeonFloorSetup.FirstRoomKeyItem + D);
            SetScriptItemNumber.Add(DungeonFloorSetup.FirstRoomKeyItem + D);

            int ListAddress = Executable.ReadInt32(PieroItemListPointersAddress + D * 4);
            for (int S = 0; S < 2; ++S)
            {
                DungeonBoxItemSet.BoxItemSetFloors Floors = DungeonBoxItemSet.BoxItemSetFloors.EarlyFloors;
                if (S == 1)
                {
                    Floors = DungeonBoxItemSet.BoxItemSetFloors.LateFloors;
                }

                DungeonClownItemSet NewSet = new DungeonClownItemSet(Floors);
                int SetAddress = ListAddress + S * PieroItemSetSize;
                for (int L = 0; L < 2; ++L)
                {
                    List<int> ListItemNumber = NewSet.ListBigItemNumber;
                    if (L == 1)
                    {
                        ListItemNumber = NewSet.ListSmallItemNumber;
                    }

                    int ItemCount = Math.Min(Executable.ReadInt32(SetAddress + L * 4), PieroItemSetItemCount);
                    for (int I = 0; I < ItemCount; ++I)
                    {
                        int ItemNumber = Executable.ReadInt32(SetAddress + 8 + (L * PieroItemSetItemCount + I) * 4);
                        if (ItemNumber <= 0 || ItemNumber > ItemSetRateCount || !DicBoxItemByItemNumber.ContainsKey(ItemNumber))
                        {
                            SetMissingItem.Add(ItemNumber);
                            continue;
                        }

                        ListItemNumber.Add(ItemNumber);
                        if (SetScriptItemNumber.Add(ItemNumber))
                        {
                            ListScriptItemNumber.Add(ItemNumber);
                        }
                    }
                }

                NewDungeon.ListClownItemSet.Add(NewSet);
            }

            foreach (int ItemNumber in ListScriptItemNumber)
            {
                DungeonBoxItem ScriptItem = GetBoxItem(ItemNumber, RateAddress, SetMissingItem);
                if (ScriptItem != null)
                {
                    NewDungeon.ListScriptItem.Add(new DungeonScriptItem(ItemNumber, ScriptItem));
                }
            }
        }

        /// <summary>
        /// The cfg members of the character packs of dun/ex and of the dungeons' event folders, which event scripts load: the model each names
        /// (MODEL), the number its first KEY line plays as (KEY_START) and its KEY lines. A cfg with KEY lines and no model of its own (such as
        /// c01deb02.cfg, which _LOAD_CHARA(-1) loads onto Toan) is exported on the main character's mesh, as a model named after the cfg.
        /// </summary>
        private List<DungeonEventModel> ReadEventModels()
        {
            List<DungeonEventModel> ListEventModel = new List<DungeonEventModel>();
            string EventModelSourceFolder = Path.Combine(UnpackedFolder, "dun", "ex");
            if (!Directory.Exists(EventModelSourceFolder))
            {
                ListReport.Add("No event characters: " + EventModelSourceFolder + " is missing.");
                return ListEventModel;
            }

            ReadEventModels(EventModelSourceFolder, EventModelFolder, ListEventModel);
            ReadMapNpcModels(ListEventModel);
            ReadMotionPartModels(ListEventModel);
            // ShopPersonReadStart: the shopkeepers' packs (commenu/shopchara/name.pac) with their info.cfg motions.
            string KeeperSourceFolder = Path.Combine(UnpackedFolder, "commenu", "shopchara");
            if (Directory.Exists(KeeperSourceFolder))
            {
                ReadEventModels(KeeperSourceFolder, ItemShop.KeeperFolder.TrimEnd('/'), ListEventModel, "*" + ItemShop.KeeperExtension);
            }

            foreach (string DungeonEventFolder in ArrayDungeonEventModelFolder)
            {
                string DungeonEventSourceFolder = Path.Combine(UnpackedFolder, DungeonEventFolder.Replace('/', Path.DirectorySeparatorChar));
                if (Directory.Exists(DungeonEventSourceFolder))
                {
                    ReadEventModels(DungeonEventSourceFolder, DungeonEventFolder, ListEventModel);
                }
                else
                {
                    ListReport.Add("No event characters in " + DungeonEventFolder + ": " + DungeonEventSourceFolder + " is missing.");
                }
            }

            // EdLoadMainChara, FishingLoadFish and GetFishFileName: the angler, the shadow fish and the fish landed.
            foreach (string FishingPack in FishingContent.GetCharacterPacks())
            {
                string FishingPackPath = Path.Combine(UnpackedFolder, FishingPack);
                if (File.Exists(FishingPackPath))
                {
                    AddAnimatedEventModels(File.ReadAllBytes(FishingPackPath), FishingPack, ListEventModel);
                }
                else
                {
                    ListReport.Add("No fishing characters in " + FishingPack + ": it is missing.");
                }
            }

            for (int S = 0; S < OpeningContent.AttractSceneCount; ++S)
            {
                ReadAttractModels(OpeningContent.GetAttractPackPath(S), ListEventModel);
            }

            foreach (string OpeningPack in DarkCloudOpeningImport.ArrayCharacterPack)
            {
                string OpeningPackPath = Path.Combine(UnpackedFolder, OpeningPack);
                if (File.Exists(OpeningPackPath))
                {
                    AddPackEventModels(File.ReadAllBytes(OpeningPackPath), OpeningPack, ListEventModel);
                }
                else
                {
                    ListReport.Add("No opening characters in " + OpeningPack + ": it is missing.");
                }
            }

            return ListEventModel;
        }

        /// <summary>
        /// The characters of a scene of the attract movie, with the texture animations their cfgs give their faces and water.
        /// </summary>
        private void ReadAttractModels(string PackPath, List<DungeonEventModel> ListEventModel)
        {
            string SourcePath = Path.Combine(UnpackedFolder, PackPath);
            if (!File.Exists(SourcePath))
            {
                ListReport.Add("No attract movie characters in " + PackPath + ": it is missing.");
                return;
            }

            AddAnimatedEventModels(File.ReadAllBytes(SourcePath), PackPath, ListEventModel);
        }

        /// <summary>
        /// The characters of a pack with the texture animations of their cfgs, their pictures written beside each cfg's model.
        /// </summary>
        private void AddAnimatedEventModels(byte[] ArrayPack, string PackPath, List<DungeonEventModel> ListEventModel)
        {
            int FirstModel = ListEventModel.Count;
            AddPackEventModels(ArrayPack, PackPath, ListEventModel);
            for (int M = FirstModel; M < ListEventModel.Count; ++M)
            {
                ImportMapNpcTextureAnimations(ArrayPack, PackPath, ListEventModel[M].ConfigName, ListEventModel[M]);
            }
        }

        private void ReadEventModels(string SourceFolder, string PackFolder, List<DungeonEventModel> ListEventModel)
        {
            ReadEventModels(SourceFolder, PackFolder, ListEventModel, "*.chr");
        }

        private void ReadEventModels(string SourceFolder, string PackFolder, List<DungeonEventModel> ListEventModel, string SearchPattern)
        {
            foreach (string PackPath in Directory.GetFiles(SourceFolder, SearchPattern))
            {
                AddAnimatedEventModels(File.ReadAllBytes(PackPath), PackFolder + "/" + Path.GetFileName(PackPath), ListEventModel);
            }
        }

        /// <summary>
        /// The characters of the maps' own (PT_NPC lines of dun/*.cfg, such as the Shipwreck's anglerfish d03v01.chr): each character file
        /// packed in the cfg's map pack (dun/mpd_pack/name.mpd), its cfg members read as an event pack's, named by the map pack then the file.
        /// </summary>
        private void ReadMapNpcModels(List<DungeonEventModel> ListEventModel)
        {
            string MapFolder = Path.Combine(UnpackedFolder, "dun");
            foreach (string ConfigPath in Directory.GetFiles(MapFolder, "*.cfg"))
            {
                string MapPackName = Path.GetFileNameWithoutExtension(ConfigPath) + MapPackExtension;
                string MapPackPath = Path.Combine(MapFolder, "mpd_pack", MapPackName);
                List<string> ListCharacterFile = ReadMapNpcFiles(File.ReadAllLines(ConfigPath, Encoding.Latin1));
                if (ListCharacterFile.Count == 0 || !File.Exists(MapPackPath))
                {
                    continue;
                }

                byte[] ArrayMapPack = File.ReadAllBytes(MapPackPath);
                foreach (string CharacterFile in ListCharacterFile)
                {
                    byte[] ArrayCharacterPack = DarkCloudPack.GetMember(ArrayMapPack, CharacterFile);
                    if (ArrayCharacterPack == null)
                    {
                        ListReport.Add("No " + CharacterFile + " in " + MapPackName + " for its PT_NPC line.");
                        continue;
                    }

                    int FirstModel = ListEventModel.Count;
                    AddPackEventModels(ArrayCharacterPack, MapNpcPackFolder + MapPackName + "/" + CharacterFile, ListEventModel);
                    for (int M = FirstModel; M < ListEventModel.Count; ++M)
                    {
                        ImportMapNpcTextureAnimations(ArrayCharacterPack, MapNpcPackFolder + MapPackName, CharacterFile, ListEventModel[M]);
                    }
                }
            }
        }

        /// <summary>
        /// The MOTION_PARTS of the scene maps, such as Brownboo's pat.chr: character files packed in the map's mds.pak, named by it then the file.
        /// Those an interior names by a path of their own come with their event folder.
        /// </summary>
        private void ReadMotionPartModels(List<DungeonEventModel> ListEventModel)
        {
            foreach (DungeonFloorSetup ActiveSetup in DungeonFloorSetup.CreateDungeons())
            {
                foreach (DungeonSceneMap ActiveSceneMap in ActiveSetup.ListSceneMap)
                {
                    string SceneConfigPath = Path.Combine(UnpackedFolder, ActiveSceneMap.ConfigPath);
                    string MapPackPath = ActiveSceneMap.Folder + "/" + DungeonSceneMap.PackedModelPackName;
                    if (!File.Exists(SceneConfigPath) || !File.Exists(Path.Combine(UnpackedFolder, MapPackPath)))
                    {
                        continue;
                    }

                    foreach (DungeonMotionPart ActivePart in new DungeonPartSet(SceneConfigPath).ListMotionPart)
                    {
                        if (ActivePart.IsOwnPack)
                        {
                            continue;
                        }

                        byte[] ArrayCharacterPack = DarkCloudPack.GetMember(File.ReadAllBytes(Path.Combine(UnpackedFolder, MapPackPath)), ActivePart.CharacterFile);
                        if (ArrayCharacterPack == null)
                        {
                            ListReport.Add("No " + ActivePart.CharacterFile + " in " + MapPackPath + " for its MOTION_PARTS line.");
                            continue;
                        }

                        AddAnimatedEventModels(ArrayCharacterPack, MapPackPath + "/" + ActivePart.CharacterFile, ListEventModel);
                    }
                }
            }
        }

        /// <summary>
        /// A map or event character's TEX_ANIME groups (SetNPC loads them in BtNPCTexAnimeData), with every picture of its pack's texture banks they
        /// name written beside its model. A cfg of motions draws on the pictures of the character it is loaded onto: the main character, or one of
        /// the packs beside its own, such as the Dark Genie's c17a.chr for e503c17a.cfg.
        /// A record naming a picture neither holds is left out, as LoadCFGFile drops it.
        /// </summary>
        private void ImportMapNpcTextureAnimations(byte[] ArrayCharacterPack, string MapPackPath, string CharacterFile, DungeonEventModel Model)
        {
            byte[] ArrayConfig = DarkCloudPack.GetMember(ArrayCharacterPack, Model.ConfigName);
            if (ArrayConfig == null)
            {
                return;
            }

            List<MonsterTextureGroup> ListGroup = DarkCloudTextureAnimations.ReadGroups(ArrayConfig);
            if (ListGroup.Count == 0)
            {
                return;
            }

            Dictionary<string, DarkCloudPicture> DicPictureByName = new Dictionary<string, DarkCloudPicture>();
            AddPackPictures(ArrayCharacterPack, DicPictureByName);
            if (Model.ModelName == Model.ConfigName)
            {
                AddPackPictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, DungeonSceneMap.MainCharacterPackPath)), DicPictureByName);
                AddCarrierPictures(Model.PackPath, ListGroup, DicPictureByName);
            }

            HashSet<string> SetSavedPicture = new HashSet<string>();
            HashSet<string> SetMissingPicture = new HashSet<string>();
            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                for (int F = ActiveGroup.ListFrame.Count - 1; F >= 0; --F)
                {
                    MonsterTextureFrame ActiveFrame = ActiveGroup.ListFrame[F];
                    if (!DicPictureByName.ContainsKey(ActiveFrame.SourceName) || !DicPictureByName.ContainsKey(ActiveFrame.DestinationName))
                    {
                        string MissingName = ActiveFrame.SourceName;
                        if (DicPictureByName.ContainsKey(MissingName))
                        {
                            MissingName = ActiveFrame.DestinationName;
                        }

                        if (SetMissingPicture.Add(MissingName))
                        {
                            ListReport.Add("The texture animations of " + CharacterFile + " in " + MapPackPath + " name " + MissingName
                                + ", which its pack does not hold; its records are left out.");
                        }

                        ActiveGroup.ListFrame.RemoveAt(F);
                        continue;
                    }

                    SaveMapNpcPicture(DicPictureByName[ActiveFrame.SourceName], MapPackPath, CharacterFile, SetSavedPicture);
                    SaveMapNpcPicture(DicPictureByName[ActiveFrame.DestinationName], MapPackPath, CharacterFile, SetSavedPicture);
                }

                Model.ListTextureGroup.Add(ActiveGroup);
            }
        }

        /// <summary>
        /// The pictures of the first pack beside a cfg's own that holds one its records draw on, when none known does.
        /// </summary>
        private void AddCarrierPictures(string PackPath, List<MonsterTextureGroup> ListGroup, Dictionary<string, DarkCloudPicture> DicPictureByName)
        {
            string MissingName = string.Empty;
            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                foreach (MonsterTextureFrame ActiveFrame in ActiveGroup.ListFrame)
                {
                    if (!DicPictureByName.ContainsKey(ActiveFrame.DestinationName))
                    {
                        MissingName = ActiveFrame.DestinationName;
                    }
                }
            }

            string PackFolder = Path.GetDirectoryName(Path.Combine(UnpackedFolder, PackPath));
            if (MissingName.Length == 0 || !Directory.Exists(PackFolder))
            {
                return;
            }

            foreach (string CarrierPath in Directory.GetFiles(PackFolder, "*.chr"))
            {
                Dictionary<string, DarkCloudPicture> DicCarrierPicture = new Dictionary<string, DarkCloudPicture>();
                AddPackPictures(File.ReadAllBytes(CarrierPath), DicCarrierPicture);
                if (!DicCarrierPicture.ContainsKey(MissingName))
                {
                    continue;
                }

                foreach (KeyValuePair<string, DarkCloudPicture> ActivePicture in DicCarrierPicture)
                {
                    if (!DicPictureByName.ContainsKey(ActivePicture.Key))
                    {
                        DicPictureByName.Add(ActivePicture.Key, ActivePicture.Value);
                    }
                }

                return;
            }
        }

        /// <summary>
        /// Every picture of a pack's texture banks not known yet, by name.
        /// </summary>
        private static void AddPackPictures(byte[] ArrayPack, Dictionary<string, DarkCloudPicture> DicPictureByName)
        {
            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
            {
                byte[] ArrayBank = DarkCloudPack.GetMember(ArrayPack, MemberName);
                if (!MemberName.EndsWith(".img") || ArrayBank == null || !DarkCloudTextureBank.IsBank(ArrayBank))
                {
                    continue;
                }

                foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(ArrayBank))
                {
                    if (!DicPictureByName.ContainsKey(ActivePicture.Name))
                    {
                        DicPictureByName.Add(ActivePicture.Name, ActivePicture);
                    }
                }
            }
        }

        private static void SaveMapNpcPicture(DarkCloudPicture ActivePicture, string MapPackPath, string CharacterFile, HashSet<string> SetSavedPicture)
        {
            if (!SetSavedPicture.Add(ActivePicture.Name))
            {
                return;
            }

            string PicturePath = BrightSkyContent.GetMapCharacterPicturePath(MapPackPath, CharacterFile, ActivePicture.Name);
            Directory.CreateDirectory(Path.GetDirectoryName(PicturePath));
            ActivePicture.SavePng(PicturePath);
        }

        /// <summary>
        /// The character files a cfg's PT_NPC lines name (the quoted first argument), each once.
        /// </summary>
        public static List<string> ReadMapNpcFiles(string[] ArrayLine)
        {
            List<string> ListCharacterFile = new List<string>();
            foreach (string ActiveLine in ArrayLine)
            {
                string Line = ActiveLine.Trim();
                if (!Line.StartsWith(MapNpcCommand))
                {
                    continue;
                }

                int FirstQuote = Line.IndexOf('"');
                int SecondQuote = Line.IndexOf('"', FirstQuote + 1);
                if (FirstQuote < 0 || SecondQuote < 0)
                {
                    continue;
                }

                string CharacterFile = Line.Substring(FirstQuote + 1, SecondQuote - FirstQuote - 1);
                if (!ListCharacterFile.Contains(CharacterFile))
                {
                    ListCharacterFile.Add(CharacterFile);
                }
            }

            return ListCharacterFile;
        }

        private static void AddPackEventModels(byte[] ArrayPack, string PackPath, List<DungeonEventModel> ListEventModel)
        {
            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
            {
                if (!MemberName.EndsWith(".cfg", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                byte[] ArrayConfig = DarkCloudPack.GetMember(ArrayPack, MemberName);
                List<DarkCloudMotionKey> ListKey = DarkCloudMotionKey.ReadKeys(ArrayConfig);
                string ModelName = ReadConfigModelName(ArrayConfig);
                if (ModelName.Length == 0 && ListKey.Count > 0)
                {
                    ModelName = MemberName;
                }

                if (ModelName.Length == 0)
                {
                    continue;
                }

                DungeonEventModel NewModel = new DungeonEventModel(PackPath, MemberName, ModelName);
                NewModel.FirstMotion = DarkCloudMotionKey.ReadFirstKey(ArrayConfig);
                NewModel.BodyHeight = ReadConfigBodyHeight(ArrayConfig);
                NewModel.ListMotionSound = DarkCloudCharacters.ReadMotionSounds(ArrayConfig);
                NewModel.ShadowModelName = DarkCloudCharacters.ReadModelName(ArrayConfig, DarkCloudCharacters.ShadowModelTag);
                if (ModelName == MemberName)
                {
                    NewModel.ShadowModelName = ReadShadowMotionName(ArrayConfig, PackPath);
                }

                foreach (DarkCloudMotionKey ActiveKey in ListKey)
                {
                    NewModel.ListMotion.Add(new MonsterMotion(ActiveKey.Start, ActiveKey.End, ActiveKey.Speed));
                }

                ListEventModel.Add(NewModel);
            }
        }

        /// <summary>
        /// The motion a cfg of motions alone gives the character's shadow (SHADOW_MOTION "rm04c01s.mot", ...), whose export is the shadow's model
        /// playing it; empty without one, or when it was not exported (only the attract movie's are).
        /// </summary>
        private static string ReadShadowMotionName(byte[] ArrayConfig, string PackPath)
        {
            string[] ArrayName = DarkCloudCharacters.ReadModelName(ArrayConfig, ShadowMotionTag).Split('"');
            if (ArrayName[0].Length == 0 || !File.Exists(BrightSkyContent.GetPackedModelPath(PackPath, ArrayName[0])))
            {
                return string.Empty;
            }

            return ArrayName[0];
        }

        /// <summary>
        /// The height of BODY_SIZE height, width, depth (CommandBODY_SIZE; the last line counts), or 17 without one (CCharacter::Initialize).
        /// </summary>
        private static float ReadConfigBodyHeight(byte[] ArrayConfig)
        {
            float BodyHeight = Monster.DefaultBodyHeight;
            foreach (string ActiveLine in Encoding.Latin1.GetString(ArrayConfig).Split('\n'))
            {
                string Line = ActiveLine;
                int CommentIndex = Line.IndexOf("//");
                if (CommentIndex >= 0)
                {
                    Line = Line.Substring(0, CommentIndex);
                }

                Line = Line.Trim();
                if (!Line.StartsWith(BodySizeCommand) || Line.Length <= BodySizeCommand.Length || !char.IsWhiteSpace(Line[BodySizeCommand.Length]))
                {
                    continue;
                }

                string[] ArrayValue = Line.Substring(BodySizeCommand.Length).Split(',');
                float Height;
                if (float.TryParse(ArrayValue[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out Height))
                {
                    BodyHeight = Height;
                }
            }

            return BodyHeight;
        }

        /// <summary>
        /// GetItemMoney: PriceList's buy price of an item number (ITEM_ATTACH_START on), 0 before it.
        /// </summary>
        private int ReadBuyPrice(int ItemNumber)
        {
            if (ItemNumber < FirstAttachmentItem || ItemNumber >= FirstAttachmentItem + ItemInfoCount)
            {
                return 0;
            }

            return Executable.ReadInt16(PriceListAddress + (ItemNumber - FirstAttachmentItem) * PriceSize);
        }

        private int ReadSellPrice(int ItemNumber)
        {
            if (ItemNumber < FirstAttachmentItem || ItemNumber >= FirstAttachmentItem + ItemInfoCount)
            {
                return 0;
            }

            return Executable.ReadInt16(PriceListAddress + (ItemNumber - FirstAttachmentItem) * PriceSize + 2);
        }

        private static string ReadConfigModelName(byte[] ArrayConfig)
        {
            if (ArrayConfig == null)
            {
                return string.Empty;
            }

            foreach (string ActiveLine in Encoding.Latin1.GetString(ArrayConfig).Split('\n'))
            {
                string Line = ActiveLine.Trim();
                if (Line.StartsWith("MODEL ") || Line.StartsWith("MODEL\t"))
                {
                    int FirstQuote = Line.IndexOf('"');
                    int LastQuote = Line.LastIndexOf('"');
                    if (FirstQuote >= 0 && LastQuote > FirstQuote)
                    {
                        return Line.Substring(FirstQuote + 1, LastQuote - FirstQuote - 1);
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// The imported item of a game item number with its refusal chance in the dungeon's rate table (by item number from 1), or null.
        /// </summary>
        private DungeonBoxItem GetBoxItem(int ItemNumber, int RateAddress, HashSet<int> SetMissingItem)
        {
            DungeonBoxItem ImportedItem;
            if (ItemNumber <= 0 || ItemNumber > ItemSetRateCount || !DicBoxItemByItemNumber.TryGetValue(ItemNumber, out ImportedItem))
            {
                SetMissingItem.Add(ItemNumber);
                return null;
            }

            return new DungeonBoxItem(ImportedItem.Kind, ImportedItem.Path, ImportedItem.ModelPath, Executable.ReadInt16(RateAddress + (ItemNumber - 1) * 2));
        }

        /// <summary>
        /// ItemPaths for an item or attachment: dun/item/main_data/ and its ITEM_NAME_TBL_NEW name, or empty when the name is empty.
        /// </summary>
        private string GetItemModelPath(int ItemNumber)
        {
            int NameIndex = ItemNumber - FirstAttachmentItem;
            if (NameIndex < 0 || NameIndex >= ItemModelNameCount)
            {
                return string.Empty;
            }

            string ModelName = Executable.ReadString(Executable.ReadInt32(ItemModelNamesAddress + NameIndex * 4), ItemModelNameLength);
            if (ModelName.Length == 0)
            {
                return string.Empty;
            }

            return ItemModelFolder + ModelName;
        }

        /// <summary>
        /// The six characters: the numbers of DarkCloudCharacters, the broken and the starting weapon of each (the first two it owns), what
        /// the Allies page says of it (allmenu.mes 30 to 35, after its quoted name), the motions, steps and shadow model of its base.cfg and the
        /// motions of the models of its shots.
        /// </summary>
        private int ImportCharacters()
        {
            for (int C = 0; C < DarkCloudCharacters.CharacterCount; ++C)
            {
                PlayerCharacter NewCharacter = DarkCloudCharacters.CreateCharacter(C);

                if (C < ListCharacterWeaponPath.Count && ListCharacterWeaponPath[C].Count > 1)
                {
                    NewCharacter.BrokenWeaponPath = ListCharacterWeaponPath[C][0];
                    NewCharacter.StartingWeaponPath = ListCharacterWeaponPath[C][1];
                }
                else
                {
                    ListReport.Add(NewCharacter.Name + " has no broken and starting weapon.");
                }

                NewCharacter.Description = GetCharacterDescription(MenuMessages.GetMessage(CharacterDescriptionMessage + C));

                string ModelPackPath = Path.Combine(UnpackedFolder, "dun", "mainchara", DarkCloudCharacters.GetModelName(C) + ".chr");
                foreach (DarkCloudMotionKey ActiveKey in ReadMotionKeys(ModelPackPath, DarkCloudCharacters.ModelConfigName, NewCharacter.Name))
                {
                    NewCharacter.ListMotion.Add(new MonsterMotion(ActiveKey.Start, ActiveKey.End, ActiveKey.Speed));
                }

                byte[] ArrayModelConfig = ReadConfig(ModelPackPath, DarkCloudCharacters.ModelConfigName, NewCharacter.Name);
                if (ArrayModelConfig != null)
                {
                    NewCharacter.ListFootStep.AddRange(DarkCloudCharacters.ReadFootSteps(ArrayModelConfig));
                    NewCharacter.ShadowModelName = DarkCloudCharacters.ReadModelName(ArrayModelConfig, DarkCloudCharacters.ShadowModelTag);
                }

                if (DarkCloudCharacters.HasHand(C))
                {
                    ImportHand(NewCharacter, ModelPackPath);
                }

                foreach (MonsterShot ActiveShot in NewCharacter.ListShot)
                {
                    string ShotName = Path.GetFileName(ActiveShot.ModelPath);
                    string ShotPackPath = Path.Combine(UnpackedFolder, "dun", "mainchara", "wep_eff", ShotName + ".chr");
                    foreach (DarkCloudMotionKey ActiveKey in ReadMotionKeys(ShotPackPath, ShotName + ".cfg", NewCharacter.Name))
                    {
                        ActiveShot.ListMotion.Add(new MonsterMotion(ActiveKey.Start, ActiveKey.End, ActiveKey.Speed));
                    }
                }

                WriteFile(PlayerCharacter.ContentPath + NewCharacter.Name + PlayerCharacter.FileExtension, NewCharacter);
            }

            return DarkCloudCharacters.CharacterCount;
        }

        /// <summary>
        /// The arm of a character in the eye camera from its pack's hand_up.cfg: the model its MODEL line names and its KEY lines.
        /// </summary>
        private void ImportHand(PlayerCharacter NewCharacter, string ModelPackPath)
        {
            byte[] ArrayHandConfig = ReadConfig(ModelPackPath, DarkCloudCharacters.HandConfigName, NewCharacter.Name);
            if (ArrayHandConfig == null)
            {
                return;
            }

            NewCharacter.HandModelName = DarkCloudCharacters.ReadModelName(ArrayHandConfig, DarkCloudCharacters.ModelTag);
            foreach (DarkCloudMotionKey ActiveKey in DarkCloudMotionKey.ReadKeys(ArrayHandConfig))
            {
                NewCharacter.ListHandMotion.Add(new MonsterMotion(ActiveKey.Start, ActiveKey.End, ActiveKey.Speed));
            }
        }

        /// <summary>
        /// The KEY lines of a .cfg member of a pack, or none, with a line in the report, when the pack or the member is missing.
        /// </summary>
        private List<DarkCloudMotionKey> ReadMotionKeys(string PackPath, string ConfigName, string OwnerName)
        {
            byte[] ArrayConfig = ReadConfig(PackPath, ConfigName, OwnerName);
            if (ArrayConfig == null)
            {
                return new List<DarkCloudMotionKey>();
            }

            return DarkCloudMotionKey.ReadKeys(ArrayConfig);
        }

        /// <summary>
        /// A .cfg member of a pack, or null, with a line in the report, when the pack or the member is missing.
        /// </summary>
        private byte[] ReadConfig(string PackPath, string ConfigName, string OwnerName)
        {
            if (!File.Exists(PackPath))
            {
                ListReport.Add("The motions of " + OwnerName + " need " + PackPath + ".");
                return null;
            }

            byte[] ArrayConfig = DarkCloudPack.GetMember(File.ReadAllBytes(PackPath), ConfigName);
            if (ArrayConfig == null)
            {
                ListReport.Add("The motions of " + OwnerName + " need " + ConfigName + " in " + PackPath + ".");
            }

            return ArrayConfig;
        }

        /// <summary>
        /// The Allies page's help for a character: its allmenu message without the quoted name and the line break after it.
        /// </summary>
        private static string GetCharacterDescription(string Message)
        {
            if (!Message.StartsWith("\""))
            {
                return Message;
            }

            int NameEnd = Message.IndexOf('"', 1);
            if (NameEnd < 0)
            {
                return Message;
            }

            return Message.Substring(NameEnd + 1).TrimStart('\n', '\r');
        }

        private void AddRenamedPathReport(string KindName)
        {
            if (ListRenamedPath.Count == 0)
            {
                return;
            }

            ListReport.Add(KindName + " whose name is used by an earlier entry, saved with the game's number for them: " + string.Join(", ", ListRenamedPath) + ".");
        }

        private string GetItemNameByNumber(int ItemNumber)
        {
            if (ItemNumber <= 0)
            {
                return string.Empty;
            }

            //Item numbers below the first attachment are aliases of the weapons.
            int InfoIndex = ItemNumber - FirstAttachmentItem;
            if (ItemNumber < FirstAttachmentItem)
            {
                InfoIndex = ItemNumber + WeaponItemAliasOffset;
            }

            if (InfoIndex >= ItemInfoCount)
            {
                return string.Empty;
            }

            int MessageID = Executable.ReadInt16(ItemInfoAddress + InfoIndex * ItemInfoSize + 6);
            return GetItemName(MenuMessages.GetMessage(MessageID + ItemNameMessageOffset));
        }

        /// <summary>
        /// A path in Folder, named after FileName, that no other imported file of the same kind uses. A repeated name gets the game's number for it and is reported.
        /// </summary>
        private string GetUniquePath(HashSet<string> SetUsedPath, string Folder, string FileName, int GameNumber)
        {
            string SafeFileName = GetSafeFileName(FileName);
            string UniquePath = Folder + SafeFileName;

            if (SetUsedPath.Contains(UniquePath.ToLowerInvariant()))
            {
                string RenamedPath = Folder + SafeFileName + " (" + GameNumber + ")";
                ListRenamedPath.Add(RenamedPath);
                UniquePath = RenamedPath;
            }

            SetUsedPath.Add(UniquePath.ToLowerInvariant());
            return UniquePath;
        }

        private static string GetSafeFileName(string FileName)
        {
            StringBuilder SafeFileName = new StringBuilder(FileName.Length);
            char[] ArrayInvalidCharacter = Path.GetInvalidFileNameChars();

            foreach (char ActiveCharacter in FileName)
            {
                if (Array.IndexOf(ArrayInvalidCharacter, ActiveCharacter) >= 0)
                {
                    SafeFileName.Append('_');
                }
                else
                {
                    SafeFileName.Append(ActiveCharacter);
                }
            }

            return SafeFileName.ToString().Trim().TrimEnd('.');
        }

        private static string GetWeaponModelNumber(int Position)
        {
            if (Position < 10)
            {
                return "0" + Position;
            }

            return Position.ToString();
        }

        private static Weapon.SlotKinds GetSlotKind(int SlotValue)
        {
            switch (SlotValue)
            {
                case 1:
                    return Weapon.SlotKinds.Attachment;

                case 2:
                    return Weapon.SlotKinds.Synthesis;

                default:
                    return Weapon.SlotKinds.None;
            }
        }

        private static Monster.MonsterKinds GetMonsterKind(int KindValue)
        {
            switch (KindValue)
            {
                case 2:
                    return Monster.MonsterKinds.NoLockOn;

                case 3:
                    return Monster.MonsterKinds.MimicSmall;

                case 4:
                    return Monster.MonsterKinds.MimicLarge;

                default:
                    return Monster.MonsterKinds.Normal;
            }
        }

        private static bool IsAttachmentItem(int ItemNumber)
        {
            return (ItemNumber >= 81 && ItemNumber <= 85) || (ItemNumber >= 90 && ItemNumber <= 107) || (ItemNumber >= 111 && ItemNumber <= 120);
        }

        private static Attachment.AttachmentCategories GetAttachmentCategory(int ItemNumber)
        {
            if (ItemNumber <= 85)
            {
                return Attachment.AttachmentCategories.Element;
            }

            if (ItemNumber == 90)
            {
                return Attachment.AttachmentCategories.SynthesisSphere;
            }

            if (ItemNumber <= 94)
            {
                return Attachment.AttachmentCategories.Stat;
            }

            if (ItemNumber <= 107)
            {
                return Attachment.AttachmentCategories.Gem;
            }

            return Attachment.AttachmentCategories.Slayer;
        }

        /// <summary>
        /// What a quick-use slot does with the item (CActiveItemPack::CheckStatusType): waters are drunk, foods and cures eaten,
        /// the other offensive items thrown, and Dran's Feather held.
        /// </summary>
        private static Item.QuickUses GetQuickUse(int ItemNumber, Item NewItem)
        {
            switch (ItemNumber)
            {
                case 145:
                case 146:
                case 147:
                case 150:
                case 151:
                    return Item.QuickUses.Drink;

                case 148:
                case 149:
                case 153:
                case 154:
                case 155:
                case 170:
                    return Item.QuickUses.Eat;

                case 235:
                    return Item.QuickUses.Feather;
            }

            if (NewItem.HasKind(Item.ItemKinds.Thrown))
            {
                return Item.QuickUses.Throw;
            }

            return Item.QuickUses.None;
        }

        /// <summary>
        /// The items the game handles by number rather than by their flags: the amulets 132 to 135 (Anti-Freeze, Anti-Curse, Anti-Goo, Antidote),
        /// and the characters' favourite foods 136 to 141, from Toan's doughnut to Osmond's cookie.
        /// </summary>
        private static Item.SpecialEffects GetSpecialEffect(int ItemNumber)
        {
            switch (ItemNumber)
            {
                case 132:
                    return Item.SpecialEffects.FreezeAmulet;

                case 133:
                    return Item.SpecialEffects.CurseAmulet;

                case 134:
                    return Item.SpecialEffects.GooAmulet;

                case 135:
                    return Item.SpecialEffects.PoisonAmulet;

                case 136:
                case 137:
                case 138:
                case 139:
                case 140:
                case 141:
                    return Item.SpecialEffects.FavouriteFood;

                case 170:
                    return Item.SpecialEffects.HealWithThirst;

                case 174:
                    return Item.SpecialEffects.StandIn;

                case 175:
                    return Item.SpecialEffects.Escape;

                case 176:
                    return Item.SpecialEffects.Revive;

                case 177:
                    return Item.SpecialEffects.RepairWeapon;

                case 178:
                    return Item.SpecialEffects.PowerUpWeapon;

                case 179:
                    return Item.SpecialEffects.AddPackSlots;

                case 180:
                    return Item.SpecialEffects.AddMaximumHP;

                case 182:
                    return Item.SpecialEffects.AddMaximumWater;

                case 183:
                    return Item.SpecialEffects.AutoRepairWeapon;

                case 235:
                    return Item.SpecialEffects.SpeedBoost;
            }

            return Item.SpecialEffects.None;
        }

        /// <summary>
        /// What a thrown item does where it lands (CMainItemModel::Step). The Stone hits for 8 and the three fruits for 2, with the ailment
        /// their use flags hold. Holy Water and the gems start the Atlamillia effect of their element (MasekiEffect): Holy Water has no life and
        /// hits every 3 ticks as long as it shows, only Undead monsters; a gem hits every 6 ticks for 10 ticks. Every other thrown item explodes
        /// like the Bomb.
        /// The game makes the explosion and the effects 30 times the dungeon's number, counted from 1; the item keeps the first dungeon's.
        /// </summary>
        /// <summary>
        /// The effect model and motion a gem or Holy Water shows (MasekiEffect from dun/effect/maseki_ex.chr): gems 161 to 165 take the effects
        /// of fire, ice, thunder, wind and holy in turn, Holy Water the holy one.
        /// </summary>
        private static void SetBurstMotion(int ItemNumber, Item NewItem, List<DarkCloudMotionKey> ListBurstKey)
        {
            if (NewItem.ThrowEffect != Item.ThrowEffects.Burst)
            {
                return;
            }

            int Burst = HolyBurst;
            if (ItemNumber != HolyWaterItem)
            {
                Burst = ItemNumber - FirstGemItem;
            }

            int Motion = ArrayBurstMotion[Burst];
            if (Motion >= ListBurstKey.Count)
            {
                return;
            }

            DarkCloudMotionKey BurstKey = ListBurstKey[Motion];
            NewItem.ThrowModelPath = EffectFolder + BurstModelName;
            NewItem.ThrowMotionIndex = Motion;
            NewItem.ThrowMotion = new MonsterMotion(BurstKey.Start, BurstKey.End, BurstKey.Speed);
        }

        /// <summary>
        /// The items CMenuItemStep::CheckItemVolume wears: the fish 226 becomes 227, each of the ices 245 to 247 the next, and nothing is left of the last.
        /// </summary>
        private void SetAging(int ItemNumber, Item NewItem)
        {
            if (ItemNumber == FlappingFishItem)
            {
                NewItem.AgingRule = Item.AgingRules.Rots;
                NewItem.AgedItemPath = GetImportedItemName(ItemNumber + 1);
            }
            else if (ItemNumber >= FirstIceItem && ItemNumber <= LastIceItem)
            {
                NewItem.AgingRule = Item.AgingRules.Melts;
                if (ItemNumber < LastIceItem)
                {
                    NewItem.AgedItemPath = GetImportedItemName(ItemNumber + 1);
                }
            }
        }

        private string GetImportedItemName(int ItemNumber)
        {
            int InfoAddress = ItemInfoAddress + (ItemNumber - FirstAttachmentItem) * ItemInfoSize;
            return GetItemName(MenuMessages.GetMessage(Executable.ReadInt16(InfoAddress + 6) + ItemNameMessageOffset));
        }

        private static void SetThrowEffect(int ItemNumber, Item NewItem)
        {
            if (NewItem.QuickUse != Item.QuickUses.Throw)
            {
                return;
            }

            switch (ItemNumber)
            {
                case 160:
                    NewItem.ThrowEffect = Item.ThrowEffects.Blow;
                    NewItem.ThrowDamage = StoneDamage;
                    break;

                case 166:
                case 169:
                    NewItem.ThrowEffect = Item.ThrowEffects.Blow;
                    NewItem.ThrowDamage = FruitDamage;
                    break;

                case 167:
                    NewItem.ThrowEffect = Item.ThrowEffects.Blow;
                    NewItem.ThrowDamage = StoneDamage;
                    break;

                case 152:
                    NewItem.ThrowEffect = Item.ThrowEffects.Burst;
                    NewItem.ThrowDamage = FirstDungeonThrowDamage;
                    NewItem.ThrowTicks = HolyWaterTicks;
                    NewItem.ThrowWait = HolyWaterWait;
                    NewItem.HurtsOnlyUndead = true;
                    break;

                case 161:
                case 162:
                case 163:
                case 164:
                case 165:
                    NewItem.ThrowEffect = Item.ThrowEffects.Burst;
                    NewItem.ThrowDamage = FirstDungeonThrowDamage;
                    NewItem.ThrowTicks = GemTicks;
                    NewItem.ThrowWait = GemWait;
                    break;

                default:
                    NewItem.ThrowEffect = Item.ThrowEffects.Blast;
                    NewItem.ThrowDamage = FirstDungeonThrowDamage;
                    break;
            }
        }

        private void WriteFile(string FilePath, Item ActiveItem)
        {
            if (!Files.CanWrite(FilePath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            FileStream FS = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveItem.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void WriteFile(string FilePath, Weapon ActiveWeapon)
        {
            if (!Files.CanWrite(FilePath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            FileStream FS = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveWeapon.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void WriteFile(string FilePath, Attachment ActiveAttachment)
        {
            if (!Files.CanWrite(FilePath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            FileStream FS = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveAttachment.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void WriteFile(string FilePath, PlayerCharacter ActiveCharacter)
        {
            if (!Files.CanWrite(FilePath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            FileStream FS = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveCharacter.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void WriteFile(string FilePath, DungeonDefinition ActiveDungeon)
        {
            if (!Files.CanWrite(FilePath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            FileStream FS = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveDungeon.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void WriteFile(string FilePath, Monster ActiveMonster)
        {
            if (!Files.CanWrite(FilePath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            FileStream FS = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveMonster.Save(BW);

            BW.Close();
            FS.Close();
        }
    }
}
