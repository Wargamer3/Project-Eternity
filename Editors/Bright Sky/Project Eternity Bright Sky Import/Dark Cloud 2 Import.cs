using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// Imports what Dark Cloud 2's dungeons need from the player's disc into Content/Bright Sky 2, apart from Dark Cloud's files.
    /// The disc must first be extracted and unpacked with the Dark Cloud 2 Explorer, and its models exported to glTF.
    /// Copied as they are: the dungeon floors' library maps (map/d/*/*/*.map), the room scripts CAutoMapGen reads (dungeon/cfg_file),
    /// and from each floor's .mpk the info.cfg of its .pcp packs with their collision meshes (TYPE 1 and 2), which the export does not draw.
    /// The models come from the glTF export: the floors' pieces and the dungeon characters.
    /// Max and Monica are written as character files (.bsc) from the KEY lines of their dungeon packs, with their action scripts
    /// (mainchr/c01.stb, mainchr/c02.stb), and their weapons (.bsw) from the item tables of menu/cfg7; the sword trail's picture (sweff) is
    /// saved from dungeon/image/beffect_00.img.
    /// Each monster of the executable's monster table whose pack and script are on the disc is written as a monster file (.bsm) with its
    /// script (dungeon/monster/*.stb) and the effects its script starts (dungeon/eff_script, from the executable's effect table); the attacks
    /// the party's, the monsters' and the effects' scripts name come from the executable's damage table.
    /// </summary>
    public class DarkCloud2Import
    {
        public const string ExecutableName = "SCUS_972.13";
        public const string DungeonMapFolder = "map/d";
        /// <summary>
        /// Max's and Monica's dungeon base packs (Max c01_base2 to 4, Monica c02_base0 to 3, following their melee weapon's model number) give
        /// their frames and motions, dressed as SetupMainUnit dresses them with their starting equipment (weptbl, English row): the clothes and
        /// the feet worn with LoadSkin, the head item hung under their "hat" or "ac" frame. The Explorer exports each model under the base's
        /// name followed by each pack's name. charasetup.cpp loads mainchr/c01.stb and mainchr/c02.stb as their action scripts.
        /// </summary>
        public const string MaxCharacterName = "Max";
        public const string MonicaCharacterName = "Monica";
        public const string MaxActionScriptPath = "mainchr/c01.stb";
        public const string MonicaActionScriptPath = "mainchr/c02.stb";

        /// <summary>
        /// The ridepod (USER_CHARA_ROBO) as Max takes it out: SetupMainUnit loads its legs, arm, body, the Max inside, its back pack and
        /// Max's cap from dungeon/robo (mainchr for the cap) and runs dungeon/act_script/robo.stb; its parts are the ones a new game fits
        /// (InitializeRobo: Drum Can Body 135, Cannonball Arm 145, Iron Leg 155, Energy Pack 165), whose numbers RB_PARTS lines of
        /// robodat.cfg give.
        /// </summary>
        public const string RidepodCharacterName = "Ridepod";
        public const int RidepodNumber = 2;
        public const string RidepodActionScriptPath = "dungeon/act_script/robo.stb";
        public const string RidepodFolder = "dungeon/robo/";
        public const string RidepodPartTablePath = "menu/cfg7/robodat.cfg";
        private const int RidepodBodyItem = 135;
        private const int RidepodArmItem = 145;
        private const int RidepodLegItem = 155;
        private const int RidepodPackItem = 165;

        /// <summary>
        /// RB_PARTS kinds (CDataRoboPart): 0 body, 1 arm, 2 legs, 3 energy pack.
        /// </summary>
        private const int RidepodBodyKind = 0;
        private const int RidepodArmKind = 1;
        private const int RidepodLegKind = 2;
        private const int RidepodPackKind = 3;

        /// <summary>
        /// The effects and hits the engine gives the ridepod by name: _SHOT's muzzle flash, the foot effects, GuardEffectSet; the hits of
        /// _SHOT (ロボキャノン, ロボマシンガン, ロボランチャ, ロボレーザー).
        /// </summary>
        private static readonly string[] ArrayRidepodEffect = new string[] { "マズルフラッシュ", "ガードエフェクトＡ", "足砂煙", "足芝生", "足水パシャ", "ワイン樽弾" };
        private const string StoneHitName = "\u58F7";
        private static readonly string[] ArrayRidepodHit = new string[] { "ロボキャノン", "ロボマシンガン", "ロボランチャ", "ロボレーザー" };

        /// <summary>
        /// CRoboVoiceSystem's lines: SOUND.DAT's 8520xxx.wav (voice xxx), written as the sound bank RoboVoice (se&lt;xxx&gt;.wav).
        /// </summary>
        public const string RidepodVoiceBank = "RoboVoice";
        private const string RidepodVoiceStart = "8520";

        /// <summary>
        /// What Max and Monica say once a floor is cleared, in the order of their numbers.
        /// </summary>
        private static readonly string[] ArrayFloorClearVoice = { "8500160.wav", "8510170.wav" };

        /// <summary>
        /// GetRoboSoundFileName: the arm's bank, CH_0 followed by its offset plus 0x27 (0x28 to 0x32).
        /// </summary>
        private const int RidepodSoundOffset = 0x27;

        /// <summary>
        /// The item tables: COM lines (comdat), weapon lines (wepdat, one weapon to each WEP_BUILD) and English names (comdatmes1).
        /// </summary>
        public const string ItemTablePath = "menu/cfg7/comdat.cfg";
        public const string WeaponTablePath = "menu/cfg7/wepdat.cfg";
        public const string ItemNamePath = "menu/cfg7/comdatmes1.cfg";
        public const string ItemUseTablePath = "menu/cfg7/itemdat.cfg";
        public const string AttachmentTablePath = "menu/cfg7/atdat.cfg";

        /// <summary>
        /// The English system messages (meswin/usa/system.mes): the item command names (5000 + command) of the command window.
        /// </summary>
        public const string SystemMessagePath = "meswin/usa/system.mes";

        /// <summary>
        /// The party (GetCharaDefaultWeapon's English row: Max the Battle Wrench, item 1, and the Classic Gun, item 22; Monica the Long Sword,
        /// item 41, and the Magic Brassard, item 91), Max then Monica.
        /// </summary>
        private static readonly DarkCloud2PartyMember[] ArrayPartyMember;

        /// <summary>
        /// The bank of the sword trail's picture (SetSwordBlurEffect's "sweff").
        /// </summary>
        public const string SwordTrailBankPath = "dungeon/image/beffect_00.img";

        /// <summary>
        /// The second picture sets of the bosses whose scripts name them (_LOAD_RESERV_IMG): the Dark Element's two colours and the ones of b13a.
        /// </summary>
        private static readonly string[] ArraySparePicturePath = { "dungeon/monster/b11a_g.img", "dungeon/monster/b11a_r.img",
            "dungeon/monster/b13a01.img", "dungeon/monster/b13a02.img" };
        public const string SwordTrailPictureName = "sweff";

        /// <summary>
        /// Where the party's weapon models are, relative to Models.
        /// </summary>
        private const string PartyWeaponFolder = "mainchr/";

        /// <summary>
        /// The exports of Max and Monica in every clothes, and the frames of the ridepod's Max and of his cap.
        /// </summary>
        private static readonly string[] ArrayCostumeModelStart = { "mainchr/c01_base2.chr__c01b.mds", "mainchr/c02_base0.chr__c02a.mds" };
        private const string RidepodDriverFrame = "joint2";
        private const int LateDriverOffset = 10;
        private const string RidepodCapFrame = "hat";

        /// <summary>
        /// The motion packs of the forest: the walk on its fallen tree and the cobweb of its locked doors.
        /// </summary>
        private const string MonicaModelStart = "c02";
        private const string MaxEntryPackName = "mints_01in.chr";
        private const string MonicaEntryPackName = "monica_01in.chr";
        private const string MaxDoorPackName = "c01d02gkey.chr";
        private const string MonicaDoorPackName = "c02d02gkey.chr";

        /// <summary>
        /// The COM types of the party's weapons (ConvertUsedItemType): Max's wrenches (1) and guns (2), Monica's swords (3) and armlets (4).
        /// Their models start with wm, wg, ws and wr; the fishing rods (f_rod) are also of the wrench type and are left out, as is the plain
        /// Wrench (item 387) that reuses the Battle Wrench's model.
        /// </summary>
        private const int BuildUpCount = 3;

        /// <summary>
        /// Dark Cloud 2 counts motion frames and moves at 30 ticks a second (NTSC); Bright Sky's characters at 60.
        /// </summary>
        public const float TickRateRatio = 0.5f;

        /// <summary>
        /// _SET_MOVE_SPEED's default, 3 a tick at 30 ticks a second.
        /// </summary>
        public const float DefaultMoveSpeed = 3f;

        /// <summary>
        /// DrawShadow (dng_main.cpp): the shadows drop to 20 under the ground a character stands on.
        /// </summary>
        private const float ShadowPlaneDrop = 20f;

        /// <summary>
        /// BODY_SIZE of Max's dungeon pack.
        /// </summary>
        private const float DefaultBodyHeight = 16f;

        /// <summary>
        /// base_monster_define in SCUS_972.13: 343 rows of 0xB8 bytes (BASE_MONSTER_TBL), the last with an empty name.
        /// </summary>
        public const int MonsterTableOffset = 0x23DA60;

        /// <summary>
        /// mos_henge_param in SCUS_972.13: 57 rows of 0x1C bytes (MOS_HENGE_PARAM: monster_id, attack and defence as s16, two pad bytes, the
        /// pointer to the action script's name, four pointers to effect names), one for each monster Monica can become.
        /// </summary>
        public const int HengeTableOffset = 0x235C10;
        public const int HengeTableRowCount = 57;
        private const int HengeRowSize = 0x1C;
        private const int HengeEffectCount = 4;

        /// <summary>
        /// The executable's one loaded segment starts at file offset 0x80 and address 0x100000.
        /// </summary>
        private const int ExecutableAddressShift = 0x100000 - 0x80;

        /// <summary>
        /// GetBaseMonsterData's folder of the monster forms' action scripts, and ACTION_MOVE_MONSTER.
        /// </summary>
        public const string MonsterFormScriptFolder = "dungeon/act_script/";
        public const int MonsterFormMoveType = 3;
        public const int MonsterFormNumber = 3;
        public const int MonsterTableRowCount = 343;
        private const int MonsterRowSize = 0xB8;

        /// <summary>
        /// The scripts that shoot rockets (_SHOT_ROCKET_LAUNCHER), whose hit they do not name themselves.
        /// </summary>
        private static readonly string[] ArrayRocketScript = { "e40a", "b40a" };

        /// <summary>
        /// The row's drop_item (three s16 item numbers), after next_id.
        /// </summary>
        private const int MonsterDropItemOffset = 0xA0;

        /// <summary>
        /// BASE_MONSTER_TBL user_mons_id (s8): the transformation badge the monster leaves, -1 for none.
        /// </summary>
        private const int MonsterBadgeOffset = 0x54;
        private const int MonsterGiftTypeOffset = 0x44;
        private const int MonsterAreaOffset = 0xB0;
        private const int MonsterBookOffset = 0xB2;

        /// <summary>
        /// The row's resist_attr, status_chance and ratio_damage_rate: the conditions that never take hold of the monster, the chance of the others, and how
        /// much of a hit counted from its highest life it takes.
        /// </summary>
        private const int MonsterResistOffset = 0xA8;
        private const int MonsterStatusChanceOffset = 0xAC;
        private const int MonsterLifeShareOffset = 0xAE;

        /// <summary>
        /// MONSTER_LIFT_FORBIDDEN of the row's lift_flags (at 0x98).
        /// </summary>
        private const uint LiftForbiddenFlag = 0x1;

        /// <summary>
        /// Damage_Param_Table in SCUS_972.13: 115 rows of 0x48 bytes (DAMAGE_PARAM), ended by an empty name.
        /// </summary>
        public const int DamageTableOffset = 0x236BD0;
        public const int DamageTableRowCount = 115;
        private const int DamageRowSize = 0x48;

        public const string MonsterFolder = "dungeon/monster/";

        /// <summary>
        /// eff_spt_base_def in SCUS_972.13: 219 rows of 0x64 bytes (EFF_SPT_BASE_DEF: name, type, file, script), the last with an empty name.
        /// Type 0 effects move a model (file.chr), type 1 effects draw pictures (file.img).
        /// </summary>
        public const int EffectTableOffset = 0x257260;
        public const int EffectTableRowCount = 219;
        private const int EffectRowSize = 0x64;
        private const int EffectTypeModel = 0;
        public const string EffectFolder = "dungeon/eff_script/";

        /// <summary>
        /// _SET_SHOT's laser looks by the gun's item: the Question Shooter's beam is blue, the Supernova's purple, the others' green.
        /// </summary>
        private const int BlueLaserItem = 0x20;
        private const int PurpleLaserItem = 0x22;
        private const int LaserShotType = 20;

        /// <summary>
        /// The pack of the grenade model (ワイン樽弾), whose picture file holds the smoke its trail is drawn with.
        /// </summary>
        public const string GrenadePackPath = "dungeon/eff_script/Shell.chr";
        public const string GrenadePictureMemberName = "Shell.img";

        /// <summary>
        /// The system texture block the dungeon's effects draw with when their picture file is one of its pictures (TEX_SystemEffect1 to 3,
        /// effect00 to effect02, the effect00.img of dungeon/articles/tex01_0.chr).
        /// </summary>
        public const string SystemTexturePackPath = "dungeon/articles/tex01_0.chr";

        /// <summary>
        /// The HUD's pictures: frame_basic.img of the English system pack (LanguageCode 1: tex01_1.chr), the item and weapon icon sheets
        /// (img/allitem.img) and each floor's mini map tiles (dungeon/minimap/<floor>.img).
        /// </summary>
        public const string InterfacePackPath = "dungeon/articles/tex01_1.chr";
        public const string InterfacePictureMemberName = "frame_basic.img";
        public const string ItemIconBankPath = "img/allitem.img";
        public const string FontTexturePath = "meswin/FontTex_1_0.tm2";
        public const string MiniMapFolder = "dungeon/minimap";

        /// <summary>
        /// The item menu (MenuItemInit): its pack for the English text (menu/1/itemmn0.pac: item.cfg and item.img), the common menu pack
        /// (menu/1/men0.pac: menu0.cfg and frametex.img) and the pack of the menu boards (menu/1/mb2.pac: edmenu.img).
        /// </summary>
        public const string ItemMenuPackPath = "menu/1/itemmn0.pac";
        public const string CommonMenuPackPath = "menu/1/men0.pac";
        public const string MenuBoardPackPath = "menu/1/mb2.pac";

        /// <summary>
        /// The partner menu's pack for the English text (menu/1/chrchg0.pac: chrchg.cfg and chr_bg.img), the quick change's strip
        /// (InitMainCharaBG: change_logo of img/esystem1.img) and the message windows' pictures (LoadGaijiImg: meswin/usa/gaiji.img).
        /// </summary>
        public const string PartnerMenuPackPath = "menu/1/chrchg0.pac";
        public const string ChangeLogoBankPath = "img/esystem1.img";
        public const string WindowBankPath = "meswin/usa/gaiji.img";
        public const string SystemTextureMemberName = "effect00.img";

        /// <summary>
        /// The picture of the same pack the laser beams' trails are drawn with (potbeam).
        /// </summary>
        public const string LaserPictureMemberName = "potbeam.img";
        private static readonly string[] ArraySystemTextureName;

        /// <summary>
        /// The sound banks: the base bank of each place and the battle bank (snd2/MAP_index.txt), Max's bank with his Classic
        /// Gun and Monica's (GetCharacterSnd: CH_000, CH_020) and each monster's bank (snd2/mon/EN_nnn.snd, the table's sound_no at 0x48, none below 1).
        /// </summary>
        public const string SoundFolder = "snd2/";
        private const string BaseSoundBankFolder = "snd2/bs/";
        private const string SoundBankExtension = ".snd";
        public const string BattleSoundBankPath = "snd2/fg/FG_000.snd";

        /// <summary>
        /// The system bank the menus and the lock on sound from (SystemSND_ID, snd2/SY_000.snd).
        /// </summary>
        public const string SystemSoundBankPath = "snd2/SY_000.snd";

        /// <summary>
        /// The gate's sounds (d01.stb's func_40750 loads snd2/sp/sp_030.snd: the key set, the bar rising).
        /// </summary>
        public const string GateSoundBankPath = "snd2/sp/sp_030.snd";

        /// <summary>
        /// The monster box (MenuMonsterBoxInit: menu/1/mosbox.pac with mosbox.cfg, menumos.mes and mosbox.img), its class change's effect
        /// (menu/eff/mos_chn.chr) and sound (snd2/sp/SP_045.snd), the sound of the random circle's coin (event 1120: snd2/sp/sp_011.snd),
        /// the event system messages (meswin/sysmes_1.mes: "Your party was defeated.") and the monsters' talk (dungeon/msg/mostalk0_1.txt).
        /// </summary>
        public const string MonsterBoxPackPath = "menu/1/mosbox.pac";

        /// <summary>
        /// The village's building menu, and the pack of what the party builds with, whose cone the export numbers.
        /// </summary>
        public const string VillageMenuPackPath = "menu/1/georama0.pac";
        public const string BuildPackPath = "etc/gsys.pak";
        private const string BuildConeExport = "cone.mds__0";

        /// <summary>
        /// The save menu's pack for the English text, whose img.img is its picture, and the pictures of the title.
        /// </summary>
        private const string SaveMenuPackPath = "menu/1/save.pac";
        private const string SaveMenuPictureMember = "img.img";

        /// <summary>
        /// The shops' menu: its forms, the shops' names and, in its img.img, its picture; the goods and prices of each chapter; the sound of a sale.
        /// </summary>
        private const string ShopMenuPackPath = "menu/1/shop.pac";
        private const string ShopMenuPictureMember = "img.img";
        private const string ShopListFolder = "menu/";
        public const string ShopSoundBankPath = "snd2/sp/SP_042.snd";

        /// <summary>
        /// The invention menu: its pack with its forms and pictures, the recipes, the ideas' names, the scoops' notes and the pack of the notes' picture,
        /// and its sounds (thinking, both outcomes and something made). The camera's view is in the pictures of the quick change.
        /// </summary>
        private const string InventionMenuPackPath = "menu/1/inv2_bg.pac";
        private const string InventionMenuPictureMember = "inv_bg.img";
        private const string MapDataFolder = "map/";
        private const string InventionDataFolder = "menu/1/";
        private const string ScoopMenuPackPath = "menu/1/scoop.pac";
        private const string ScoopMenuPictureMember = "out.img";
        private const string QuestMenuPackPath = "menu/1/quest.pac";
        private const string HelpMenuPackPath = "menu/1/manual1.pac";
        private const string OptionMenuPackPath = "menu/1/op1.pac";
        private const string OptionMenuPictureMember = "option.img";
        private const string ClothesMenuPicturePath = "menu/1/fukusel.img";
        private const string WorldMapScriptPath = "menu/1/" + BrightSky2Content.WorldMapScriptName;
        private const string WorldMapPackStart = "menu/1/wmap";
        private const string WorldMapPackEnd = ".pac";
        private const string WorldMapPictureMember = "map.img";
        private const int WorldMapCount = 4;
        private const int FloorMapCount = 7;
        private const string FloorMapPackStart = "menu/1/dmap";
        private const string FloorMapPackEnd = ".pac";
        private const string FloorMapPictureEnd = ".img";
        private const string MonsterBookPackPath = "menu/1/memomos.pac";
        private const string MonsterBookPictureMember = "out.img";
        private const string HelpMenuPictureMember = "op_bg.img";
        private const string IconPagePackPath = "menu/1/mntx.pac";
        private const string PowerUpPagePackPath = "menu/1/mntx2.pac";
        private const string PagePictureMember = "mntx.img";
        private const string PagePictureStart = "mntx";
        private static readonly string[] ArrayMovieFolder = { "MOVIE/TUTO/", "MOVIE/TUTO2/" };
        private const string StoryMovieFolder = "MOVIE/";
        private const string MovieExtension = ".PSS";
        private const string MenuCharacterModelFolder = "menu/chara4";
        private const string MenuModelFolder = "menu";
        private static readonly string[] ArrayInventionSoundBankPath = { "snd2/sp/SP_003.snd", "snd2/sp/SP_008.snd", "snd2/sp/SP_009.snd", "snd2/sp/SP_001.snd" };
        private static readonly string[] ArrayFishingSoundBankPath = { "snd2/mon/EN_901.snd", "snd2/sp/SP_006.snd" };
        private const string TitlePictureBankPath = "title/title1.img";

        /// <summary>
        /// The title's own ambience, the sound of its first key (row 500 of MAP_index.txt), and the music of the menus it opens.
        /// </summary>
        private static readonly string[] ArrayTitleSoundBankPath = { "snd2/env/SR_600.snd", "snd2/event/EV_600_000.snd", "snd2/bgm/BG_048.snd" };
        public const string ClassChangeEffectPackPath = "menu/eff/mos_chn.chr";
        public const string ClassChangeSoundBankPath = "snd2/sp/sp_045.snd";
        private const string BuildUpEffectPackPath = "menu/eff/buildup.chr";
        private const string SwirlPictureMember = "spectre.img";
        private static readonly string[] ArraySynthesisSoundBankPath = { "snd2/sp/sp_002.snd", "snd2/sp/sp_005.snd" };
        public const string RandomCircleSoundBankPath = "snd2/sp/sp_011.snd";
        public const string EventSystemMessagePath = "meswin/sysmes_1.mes";

        /// <summary>
        /// The sounds of a treasure box's clown (func_16b8c loads snd2/sp/sp_010.snd).
        /// </summary>
        public const string ClownSoundBankPath = "snd2/sp/sp_010.snd";

        /// <summary>
        /// The dungeons' music and ambience (rows 1600 and 1603 of snd2/MAP_index.txt for the Underground Channel, 2600 and 2603 for Rainbow Butterfly
        /// Wood): the floors' music and the calm floor's, the music once a floor is cleared and its jingle, the battle music, the ambiences, and the
        /// things that sound on the map (OB_ banks: a drain, a torch, a small waterfall, a healing spring).
        /// </summary>
        private static readonly string[] ArrayFloorSoundBankPath = { "snd2/bgm/BG_015.snd", "snd2/bgm/BG_037.snd", "snd2/bgm/BG_193.snd",
            "snd2/sp/SP_000.snd", "snd2/event/EV_200_000.snd", "snd2/env/SR_110.snd", "snd2/ob/OB_000.snd", "snd2/ob/OB_002.snd", "snd2/ob/OB_005.snd",
            "snd2/bgm/BG_016.snd", "snd2/env/SR_120.snd", "snd2/ob/OB_006.snd", "snd2/bgm/BG_017.snd", "snd2/env/SR_130.snd", "snd2/env/SR_138.snd",
            "snd2/ob/OB_008.snd", "snd2/bgm/BG_018.snd", "snd2/env/SR_140.snd", "snd2/bgm/BG_019.snd", "snd2/env/SR_150.snd", "snd2/ob/OB_004.snd",
            "snd2/ob/OB_013.snd", "snd2/ob/OB_014.snd", "snd2/bgm/BG_021.snd", "snd2/env/SR_170.snd", "snd2/event/EV_200_010.snd" };

        /// <summary>
        /// The dungeons' maps, their floors and the floors' English titles.
        /// </summary>
        private const string FloorTaskFolder = "menu/dngmap/";
        private const string FloorTitleFolder = "menu/1/";
        public const string MonsterSoundFolder = "snd2/mon/";
        private const int MonsterSoundOffset = 0x48;

        private static readonly string[] ArrayModelFolder;

        /// <summary>
        /// The story events' sounds: the lift's, the forest's way in, locked doors and gates (28, 31, 14 and 50), the scenes' own (GetDefEventSeFile of rows 1810 to 1831), the rooms' ambiences and things that
        /// sound (rows 1683 and 1684), the scenes' music and the bosses' (107, 195, 193 and 105, 190, 30) and the defeat's (60). The town's scenes have
        /// theirs (rows 1222 to 1246, 1804, 1807 and 1837), the station's and the reservoir's ambiences and things that sound, and their music. The
        /// forest's fixed floors have their ambiences (SR_121 to SR_123), their music and their scenes' sounds (rows 2800 to 2841), and so have the canyon's
        /// (SR_131 to SR_139, rows 3800 to 3850) with Balance Valley and its future (SR_230 to SR_235, rows 3200 to 3514), then the cave's (rows 4682 to
        /// 4831) with Veniccio and its future (rows 4000 to 4520), then the volcano's (rows 5682 to 5826) with Heim Rada and its future (rows 5000 to 5527), and those of
        /// the Moon Flower Palace and of the stonehenge (rows 6000 to 7841).
        /// </summary>
        private static readonly string[] ArrayStorySoundBankPath = { "snd2/sp/sp_030.snd", "snd2/sp/sp_040.snd", "snd2/sp/sp_012.snd",
            "snd2/sp/sp_014.snd", "snd2/sp/sp_028.snd", "snd2/sp/sp_031.snd", "snd2/sp/sp_050.snd", "snd2/event/EV_100_120.snd",
            "snd2/event/EV_100_125.snd", "snd2/event/EV_100_130.snd", "snd2/event/EV_100_135.snd", "snd2/event/EV_100_136.snd", "snd2/event/EV_100_137.snd",
            "snd2/event/EV_100_140.snd", "snd2/event/EV_100_145.snd", "snd2/env/SR_111.snd", "snd2/env/SR_112.snd", "snd2/ob/OB_002.snd",
            "snd2/ob/OB_010.snd", "snd2/bgm/BG_030.snd", "snd2/bgm/BG_060.snd", "snd2/bgm/BG_105.snd", "snd2/bgm/BG_107.snd", "snd2/bgm/BG_190.snd", "snd2/bgm/BG_195.snd",
            "snd2/sp/sp_006.snd", "snd2/chara/CH_040.snd", "snd2/event/EV_000_135.snd", "snd2/event/EV_000_140.snd", "snd2/event/EV_000_145.snd",
            "snd2/event/EV_000_150.snd", "snd2/event/EV_000_155.snd", "snd2/event/EV_000_160.snd", "snd2/event/EV_100_110.snd", "snd2/event/EV_100_115.snd",
            "snd2/event/EV_100_155.snd", "snd2/env/SR_009.snd", "snd2/env/SR_113.snd", "snd2/ob/OB_015.snd", "snd2/ob/OB_020.snd", "snd2/bgm/BG_046.snd",
            "snd2/bgm/BG_056.snd", "snd2/bgm/BG_058.snd", "snd2/bgm/BG_101.snd", "snd2/bgm/BG_111.snd",
            "snd2/env/SR_121.snd", "snd2/env/SR_122.snd", "snd2/env/SR_123.snd", "snd2/bgm/BG_031.snd", "snd2/bgm/BG_053.snd", "snd2/bgm/BG_057.snd",
            "snd2/bgm/BG_108.snd", "snd2/sp/sp_044.snd", "snd2/mon/EN_281.snd", "snd2/event/EV_110_100.snd", "snd2/event/EV_110_105.snd",
            "snd2/event/EV_110_110.snd", "snd2/event/EV_110_115.snd", "snd2/event/EV_110_120.snd", "snd2/event/EV_110_125.snd", "snd2/event/EV_010_130.snd",
            "snd2/event/EV_010_140.snd", "snd2/event/EV_110_130.snd", "snd2/event/EV_110_135.snd", "snd2/event/EV_110_140.snd", "snd2/event/EV_110_145.snd",
            "snd2/event/EV_110_150.snd", "snd2/event/EV_110_160.snd", "snd2/event/EV_300_100.snd", "snd2/event/EV_010_100.snd", "snd2/event/EV_010_105.snd",
            "snd2/event/EV_010_110.snd", "snd2/event/EV_010_115.snd", "snd2/event/EV_010_125.snd", "snd2/env/SR_300.snd", "snd2/env/SR_220.snd",
            "snd2/env/SR_222.snd", "snd2/bgm/BG_055.snd", "snd2/bgm/BG_191.snd", "snd2/bgm/BG_059.snd", "snd2/bgm/BG_050.snd", "snd2/bgm/BG_001.snd",
            "snd2/sp/sp_007.snd", "snd2/event/EV_010_120.snd", "snd2/event/EV_010_135.snd", "snd2/event/EV_010_141.snd", "snd2/event/EV_010_145.snd",
            "snd2/event/EV_010_150.snd", "snd2/event/EV_010_155.snd", "snd2/event/EV_010_160.snd", "snd2/event/EV_010_165.snd", "snd2/event/EV_010_180.snd",
            "snd2/env/SR_225.snd", "snd2/bgm/BG_022.snd", "snd2/bgm/BG_049.snd", "snd2/bgm/BG_112.snd", "snd2/bgm/BG_151.snd", "snd2/bgm/BG_192.snd",
            "snd2/sp/sp_013.snd", "snd2/sp/sp_018.snd", "snd2/sp/sp_019.snd", "snd2/sp/sp_043.snd", "snd2/ob/OB_012.snd", "snd2/bgm/BG_054.snd",
            "snd2/event/EV_015_100.snd", "snd2/event/EV_015_105.snd", "snd2/event/EV_015_110.snd", "snd2/event/EV_015_115.snd", "snd2/event/EV_015_130.snd",
            "snd2/event/EV_015_135.snd", "snd2/event/EV_015_155.snd", "snd2/event/EV_015_140.snd", "snd2/event/EV_015_120.snd", "snd2/event/EV_015_125.snd",
            "snd2/event/EV_015_145.snd", "snd2/event/EV_015_150.snd", "snd2/event/EV_015_160.snd", "snd2/event/EV_115_100.snd", "snd2/event/EV_115_105.snd",
            "snd2/event/EV_115_110.snd", "snd2/event/EV_115_115.snd", "snd2/event/EV_115_120.snd", "snd2/event/EV_115_125.snd", "snd2/event/EV_115_130.snd",
            "snd2/event/EV_115_135.snd", "snd2/event/EV_115_140.snd", "snd2/event/EV_115_145.snd", "snd2/event/EV_115_150.snd", "snd2/event/EV_115_155.snd",
            "snd2/event/EV_115_156.snd", "snd2/event/EV_115_157.snd", "snd2/event/EV_115_158.snd", "snd2/event/EV_115_160.snd", "snd2/event/EV_115_165.snd",
            "snd2/event/EV_120_100.snd", "snd2/event/EV_000_170.snd", "snd2/event/EV_000_175.snd", "snd2/event/EV_030_100.snd", "snd2/env/SR_131.snd",
            "snd2/env/SR_132.snd", "snd2/env/SR_133.snd", "snd2/env/SR_135.snd", "snd2/env/SR_136.snd", "snd2/env/SR_139.snd", "snd2/env/SR_230.snd",
            "snd2/env/SR_231.snd", "snd2/env/SR_235.snd", "snd2/env/SR_271.snd", "snd2/env/SR_000.snd", "snd2/ob/OB_007.snd", "snd2/ob/OB_009.snd",
            "snd2/ob/OB_011.snd", "snd2/ob/OB_022.snd", "snd2/sp/SP_032.snd", "snd2/sp/SP_000.snd", "snd2/sp/SP_010.snd", "snd2/sp/SP_011.snd",
            "snd2/mon/EN_283.snd", "snd2/mon/EN_900.snd", "snd2/bgm/BG_000.snd", "snd2/bgm/BG_002.snd", "snd2/bgm/BG_021.snd", "snd2/bgm/BG_032.snd",
            "snd2/bgm/BG_033.snd", "snd2/bgm/BG_051.snd", "snd2/bgm/BG_052.snd", "snd2/bgm/BG_152.snd",
            "snd2/env/SR_142.snd", "snd2/env/SR_144.snd", "snd2/env/SR_240.snd", "snd2/env/SR_241.snd", "snd2/env/SR_242.snd", "snd2/env/SR_245.snd",
            "snd2/env/SR_246.snd", "snd2/env/SR_247.snd", "snd2/bgm/BG_003.snd", "snd2/bgm/BG_005.snd", "snd2/bgm/BG_034.snd", "snd2/bgm/BG_153.snd",
            "snd2/bgm/BG_167.snd", "snd2/sp/sp_033.snd", "snd2/sp/sp_034.snd", "snd2/sp/sp_041.snd", "snd2/mon/EN_284.snd", "snd2/mon/EN_360.snd",
            "snd2/event/EV_020_100.snd", "snd2/event/EV_020_105.snd", "snd2/event/EV_020_110.snd", "snd2/event/EV_020_115.snd",
            "snd2/event/EV_020_120.snd", "snd2/event/EV_020_125.snd", "snd2/event/EV_020_130.snd", "snd2/event/EV_020_135.snd",
            "snd2/event/EV_020_140.snd", "snd2/event/EV_020_145.snd", "snd2/event/EV_020_150.snd", "snd2/event/EV_020_155.snd",
            "snd2/event/EV_120_100.snd", "snd2/event/EV_120_105.snd", "snd2/event/EV_120_110.snd", "snd2/event/EV_120_115.snd",
            "snd2/event/EV_120_120.snd", "snd2/event/EV_120_125.snd", "snd2/event/EV_120_130.snd", "snd2/event/EV_120_135.snd",
            "snd2/event/EV_120_140.snd", "snd2/event/EV_120_145.snd", "snd2/event/EV_120_150.snd", "snd2/event/EV_120_155.snd",
            "snd2/env/SR_151.snd", "snd2/env/SR_152.snd", "snd2/env/SR_153.snd", "snd2/env/SR_154.snd", "snd2/env/SR_250.snd", "snd2/env/SR_255.snd",
            "snd2/env/SR_256.snd", "snd2/env/SR_257.snd", "snd2/env/SR_258.snd", "snd2/env/SR_260.snd", "snd2/env/SR_052.snd", "snd2/bgm/BG_004.snd",
            "snd2/bgm/BG_154.snd", "snd2/bgm/BG_035.snd", "snd2/bgm/BG_113.snd", "snd2/bgm/BG_116.snd", "snd2/ob/OB_003.snd", "snd2/ob/OB_018.snd",
            "snd2/ob/OB_019.snd", "snd2/event/EV_025_100.snd", "snd2/event/EV_025_105.snd", "snd2/event/EV_025_110.snd", "snd2/event/EV_025_115.snd",
            "snd2/event/EV_025_120.snd", "snd2/event/EV_025_125.snd", "snd2/event/EV_025_130.snd", "snd2/event/EV_025_135.snd",
            "snd2/event/EV_025_140.snd", "snd2/event/EV_125_100.snd", "snd2/event/EV_125_105.snd", "snd2/event/EV_125_110.snd",
            "snd2/event/EV_125_115.snd", "snd2/event/EV_125_120.snd", "snd2/event/EV_125_125.snd", "snd2/event/EV_125_130.snd",
            "snd2/event/EV_125_135.snd", "snd2/event/EV_125_140.snd", "snd2/event/EV_125_145.snd",
            "snd2/env/SR_160.snd", "snd2/env/SR_171.snd", "snd2/env/SR_172.snd", "snd2/env/SR_173.snd", "snd2/env/SR_174.snd", "snd2/env/SR_175.snd",
            "snd2/env/SR_176.snd", "snd2/env/SR_177.snd", "snd2/env/SR_178.snd", "snd2/env/SR_179.snd", "snd2/env/SR_223.snd", "snd2/env/SR_259.snd",
            "snd2/env/SR_270.snd", "snd2/env/SR_272.snd", "snd2/env/SR_273.snd", "snd2/env/SR_274.snd", "snd2/env/SR_310.snd", "snd2/env/SR_051.snd",
            "snd2/bgm/BG_006.snd", "snd2/bgm/BG_036.snd", "snd2/bgm/BG_038.snd", "snd2/bgm/BG_039.snd", "snd2/bgm/BG_041.snd", "snd2/bgm/BG_115.snd",
            "snd2/bgm/BG_117.snd", "snd2/bgm/BG_118.snd", "snd2/bgm/BG_166.snd", "snd2/bgm/BG_194.snd", "snd2/bgm/BG_109.snd",
            "snd2/event/EV_020_160.snd", "snd2/event/EV_020_161.snd", "snd2/event/EV_020_162.snd", "snd2/event/EV_040_102.snd",
            "snd2/event/EV_040_105.snd", "snd2/event/EV_040_106.snd", "snd2/event/EV_040_107.snd", "snd2/event/EV_040_108.snd",
            "snd2/event/EV_040_109.snd", "snd2/event/EV_040_200.snd", "snd2/event/EV_040_110.snd", "snd2/event/EV_130_160.snd",
            "snd2/event/EV_040_100.snd", "snd2/event/EV_040_101.snd", "snd2/event/EV_030_105.snd", "snd2/event/EV_030_110.snd",
            "snd2/event/EV_030_115.snd", "snd2/event/EV_030_120.snd", "snd2/event/EV_130_170.snd", "snd2/event/EV_020_163.snd",
            "snd2/event/EV_130_100.snd", "snd2/event/EV_130_105.snd", "snd2/event/EV_130_110.snd", "snd2/event/EV_130_111.snd",
            "snd2/event/EV_130_112.snd", "snd2/event/EV_130_113.snd", "snd2/event/EV_130_114.snd", "snd2/event/EV_040_111.snd",
            "snd2/event/EV_130_115.snd", "snd2/event/EV_130_120.snd", "snd2/event/EV_130_130.snd", "snd2/event/EV_130_135.snd",
            "snd2/event/EV_130_140.snd", "snd2/event/EV_130_145.snd", "snd2/event/EV_130_146.snd", "snd2/event/EV_130_147.snd",
            "snd2/event/EV_130_148.snd", "snd2/event/EV_130_150.snd", "snd2/event/EV_000_125.snd",
            "snd2/event/EV_100_100.snd", "snd2/env/SR_005.snd", "snd2/bgm/BG_110.snd", "snd2/event/EV_130_125.snd", "snd2/sp/SP_052.snd", "snd2/sp/sp_000.snd",
            "snd2/sp/sp_037.snd", "snd2/sp/sp_038.snd", "snd2/sp/sp_049.snd", "snd2/sp/sp_051.snd",
            "snd2/env/SR_180.snd", "snd2/env/SR_181.snd", "snd2/env/SR_050.snd", "snd2/bgm/BG_040.snd", "snd2/bgm/BG_047.snd", "snd2/event/EV_000_195.snd",
            "snd2/event/EV_050_100.snd", "snd2/event/EV_150_100.snd", "snd2/event/EV_150_105.snd", "snd2/event/EV_150_110.snd",
            "snd2/event/EV_150_115.snd",
            "snd2/env/SR_001.snd", "snd2/env/SR_002.snd", "snd2/env/SR_003.snd", "snd2/bs/BS_001.snd", "snd2/bs/BS_051.snd", "snd2/bgm/BG_100.snd",
            "snd2/bgm/BG_102.snd", "snd2/bgm/BG_103.snd", "snd2/bgm/BG_104.snd", "snd2/bgm/BG_106.snd", "snd2/event/EV_000_100.snd",
            "snd2/event/EV_000_105.snd", "snd2/event/EV_000_106.snd", "snd2/event/EV_000_110.snd", "snd2/event/EV_000_115.snd",
            "snd2/event/EV_000_120.snd", "snd2/event/EV_000_130.snd" };

        /// <summary>
        /// The scenes' lines in SOUND.DAT: 101xxxx to 111xxxx.wav, the reservoir's 202xxxx and the forest's.
        /// </summary>
        private static readonly string[] ArrayStoryVoiceStart = { "001", "002", "003", "004", "005", "006", "050",
            "101", "102", "103", "104", "105", "106", "107", "108", "109", "110", "111", "202", "203", "204", "205", "206", "207", "209", "215",
            "220", "230", "235", "240", "245", "247", "253", "255", "256", "257", "260", "290", "624", "208", "250", "254", "270", "272", "275", "277", "280",
            "285", "300", "302", "304", "306", "307", "308", "312", "314", "315", "316", "317", "320", "324", "328", "330", "332", "336", "340", "344", "348", "352",
            "356", "360", "364", "368", "372", "376", "424", "628", "800", "853",
            "400", "402", "404", "406", "408", "410", "412", "414", "416", "420", "428", "432", "434", "436", "438", "440", "444", "448", "452",
            "456", "460", "464", "468", "632", "850", "851", "861", "862",
            "500", "504", "508", "512", "516", "520", "522", "524", "526", "528", "532", "536", "540", "548", "552", "556", "560", "636", "854",
            "855", "856", "857", "858", "859", "860", "863", "864",
            "600", "604", "608", "610", "612", "616", "640", "648", "700", "702", "704", "708", "712", "716", "720", "724", "728", "732", "736",
            "744", "748", "804", "808", "812", "816", "820", "824" };

        /// <summary>
        /// The packs of the people who stand in the finished maps.
        /// </summary>
        private static readonly string[] ArrayPersonPackPath = { TownRoom.CedricPackPath, "chara/b04a.chr", "event/nanahige/p02_07a.chr", "chara/p00_31a.chr",
            "chara/p01_06a.chr", "chara/p01_07a.chr", "effect/giostone.chr" };
        private const string FirstModelEnd = "__0";
        private const string TextureAnimationMember = "#texanime";
        private const string PicturePackExtension = ".ipk";

        /// <summary>
        /// The screen captures the makers left in the event folders, which no script loads.
        /// </summary>
        private const string CapturePictureStart = "cap_";

        /// <summary>
        /// What the floor's event shows when the party enters a sealed floor.
        /// </summary>
        private static readonly string[] ArraySealPicturePath = { "dungeon/image/seal/aka_fuuin_1.img", "dungeon/image/seal/ao_fuuin_1.img",
            "dungeon/image/seal/shiro_fuuin_1.img" };

        /// <summary>
        /// The drawings the Firbits' boss tells his story with.
        /// </summary>
        private const string FirbitsPicturePath = "event/e200/e209/cap_e209.img";

        /// <summary>
        /// The pictures that open the chapters from the second on, as the party arrives beside the Rainbow Butterfly Wood, leaves for the canyon and
        /// sees the sea of Veniccio, then the volcano of Heim Rada, and comes back to Palm Brinks.
        /// </summary>
        private const string ChapterPictureStart = "menu/1/chap";
        private const string ChapterPictureEnd = ".img";
        private const int FirstPictureChapter = 0;
        private const int LastPictureChapter = 7;

        private readonly string ExtractedFolder;
        private readonly string UnpackedFolder;
        private readonly string GltfFolder;
        private readonly Encoding ShiftJis;

        /// <summary>
        /// The files the editors change, which the import can leave as they are.
        /// </summary>
        public readonly EditedFiles Files;

        /// <summary>
        /// The tables of the dungeon, item, shop and village editors, which, as the texts, come with the other files of the game.
        /// </summary>
        private readonly List<string> ListEditedTablePath;
        private const string MessageExtension = ".mes";

        private readonly List<string> ListEffectName;
        private readonly List<int> ListEffectType;
        private readonly List<string> ListEffectFile;
        private readonly List<string> ListEffectScript;
        private readonly Dictionary<int, MonsterEffect> DicEffectByRow;
        private readonly Dictionary<int, byte[]> DicEffectScriptByRow;
        private readonly List<string> ListEffectTextureFile;
        private readonly List<string> ListSoundBankPath;

        /// <summary>
        /// The model number (WEP_SPE model_no) of each melee weapon the import wrote for the last member, by item.
        /// </summary>
        private readonly Dictionary<int, int> DicActionCodeByItem;

        static DarkCloud2Import()
        {
            ArrayModelFolder = new string[] { DungeonMapFolder, "dungeon/chara", "dungeon/monster", "dungeon/eff_script", "dungeon/articles", "mainchr",
                "dungeon/robo", "dungeon/sphida", "menu/eff", "event/dng", "event/dng_inout", "event/tbox", "effect", "item", "event/e100/e103",
                "event/e100/e104", "event/e100/e107", "event/e100/e108", "event/e100/e110", "event/e100/e111", "event/helpreceiver", "event/e100/e101",
                "event/e100/e102", "event/e100/e105", "event/e100/e106", "event/e100/e109", "event/e200/e201", "event/e200/e202", BrightSky2Content.TrainPersonFolder,
                "event/itemget_ev", "event/basic_evmot", "event/e200/e215", "event/e200/e220", "event/e200/e230", "event/e200/e235",
                "event/e200/e240", "event/e200/e245", "event/e200/e247", "event/e200/e253", "event/e200/e255", "event/e200/e256", "event/e200/e257",
                "event/e200/e260", "event/e600/e624", "event/e200/e203", "event/e200/e204", "event/e200/e205", "event/e200/e206",
                "event/e200/e207", "event/e200/e209", "event/e200/e212", "event/e500/e500", "event/e00/e70", "event/e00/e80", "event/LM/e250r",
                "event/opening/p1", "event/opening/p2", "event/opening/p3", "event/opening/p4", "event/opening/p5", "event/opening/p6", "event/e00/e50",
                "event/e200/e208",
                "event/e200/e250", "event/e200/e254", "event/e200/e270", "event/e200/e272", "event/e200/e275", "event/e200/e277", "event/e200/e280",
                "event/e200/e285", "event/e500/e522", "event/e500/e523", "event/time_gate/blue", "event/time_gate/red",
                "event/e300/e300", "event/e300/e302", "event/e300/e304", "event/e300/e305", "event/e300/e306", "event/e300/e307", "event/e300/e308",
                "event/e300/e312", "event/e300/e314", "event/e300/e315", "event/e300/e316", "event/e300/e317", "event/e300/e320", "event/e300/e324",
                "event/e300/e328", "event/e300/e330", "event/e300/e332", "event/e300/e336", "event/e300/e340", "event/e300/e344", "event/e300/e348",
                "event/e300/e352", "event/e300/e356", "event/e300/e360", "event/e300/e364", "event/e300/e368", "event/e300/e372", "event/e300/e376",
                "event/e400/e424", "event/d03", "event/LM/mo_vs_gil2",
                "event/e400/e400", "event/e400/e402", "event/e400/e404", "event/e400/e406", "event/e400/e408", "event/e400/e410", "event/e400/e412",
                "event/e400/e414", "event/e400/e416", "event/e400/e420", "event/e400/e428", "event/e400/e432", "event/e400/e434", "event/e400/e436",
                "event/e400/e438", "event/e400/e440", "event/e400/e444", "event/e400/e448", "event/e400/e452", "event/e400/e456", "event/e400/e460",
                "event/e400/e464", "event/e400/e468", "event/e400/boss", "event/e400/d04b01", "event/e400/s27", "event/e600/e632", "event/e200/e283",
                "event/e500/e504", "event/e500/e508", "event/e500/e512", "event/e500/e516", "event/e500/e520", "event/e500/e524", "event/e500/e526",
                "event/e500/e528", "event/e500/e532", "event/e500/e536", "event/e500/e540", "event/e500/e548", "event/e500/e552", "event/e500/e556",
                "event/e500/e560", "event/e600/e636",
                "event/e600/e600", "event/e600/e604", "event/e600/e608", "event/e600/e610", "event/e600/e612", "event/e600/e616", "event/e600/e640",
                "event/e600/e648", "event/e700/e700", "event/e700/e702", "event/e700/e704", "event/e700/e708", "event/e700/e712", "event/e700/e716",
                "event/e700/e720", "event/e700/e724", "event/e700/e728", "event/e700/e732", "event/e700/e736", "event/e700/e744", "event/e700/e748",
                "event/e800/e800", "event/e800/e804", "event/e800/e808", "event/e800/e812", "event/e800/e816", "event/e800/e820", "event/e800/e824" };
            ArraySystemTextureName = new string[] { "effect00", "effect01", "effect02" };
            // Max: ShotNormalGun's bullet and flash, GuardEffectSet, the foot effects of CheckFootEffect, the grenade's burst and model, the
            // laser's flash, the hits of his guns (ShotNormalGun, the machine gun of _SET_SHOT, ShotGrenadGun, ShotLaserGun), and the glow of
            // an item eaten or drunk (UsedItemAction's 通常回復), a thrown item (EntryThrowItem's 手投げ爆弾) and the effects the story scenes
            // start (_ESM_LOAD_BASE), then the ripples around his fishing float (DrawHamon).
            string[] ArrayMaxEffect = new string[] { "銃弾", "マズルフラッシュ", "ガードエフェクトＡ", "足砂煙", "足芝生", "足水パシャ", "ＹグレＨ", "ワイン樽弾",
                "ＹビームＨ", "通常回復", "手投げ爆弾", "砂煙e107", "ロボ故障", "e110ポル回転キラ", "列車煙", "EVモニカ魔法－火", "EVモニカ魔法－火ヒット",
                "モニカ魔法－溜め", "バギー砂煙", "e209魔法", "Ｅ３５６火の粉", "サンワープ２", "砂煙2", "足波紋" };
            string[] ArrayMaxHit = new string[] { "ユリス銃攻撃", "Ｙマシンガン", "グレネードG", "レーザーG" };

            // Monica: GuardEffectSet, the foot effects, the magic of her armlet by its element (GetEffectReadType) and its hit (ShotMonicaMagic,
            // _SET_SPECIAL_SHOT), the dust of a monster she threw landing (CMonsterMan::MoveUnit's 砂煙), the glow of an item eaten or drunk and
            // a thrown item (EntryThrowItem's 手投げ爆弾, bakudan.stb, with the explosions and hits it starts).
            string[] ArrayMonicaEffect = new string[] { "ガードエフェクトＡ", "足砂煙", "足芝生", "足水パシャ", "モニカ魔法－火", "モニカ魔法－氷", "モニカ魔法－雷",
                "モニカ魔法－風", "砂煙", "通常回復", "手投げ爆弾" };
            string[] ArrayMonicaHit = new string[] { "モニカ魔法" };

            ArrayPartyMember = new DarkCloud2PartyMember[]
            {
                new DarkCloud2PartyMember(MaxCharacterName, 0, "mainchr/c01_base", 2, "c01fuku3.chr", "sh001.chr", "ha001.chr", MaxActionScriptPath,
                    "snd2/chara/CH_000.snd", 32, 4, 1, 22, 1, 2, "wm", "wg", "ef00", "gun_hand", "5連続攻撃1", "銃狙う", ArrayMaxEffect, ArrayMaxHit),
                new DarkCloud2PartyMember(MonicaCharacterName, 1, "mainchr/c02_base", 0, "c02fuku1.chr", "bo001.chr", "ac000.chr", MonicaActionScriptPath,
                    "snd2/chara/CH_020.snd", 48, 8, 41, 91, 3, 4, "ws", "wr", "sword_hand", "wr", "5剣1", "魔法狙う", ArrayMonicaEffect, ArrayMonicaHit),
            };
        }

        /// <summary>
        /// GltfFolder is the folder the Explorer's "Export Dark Cloud 2 Assets to GLB" writes (glTF beside DATA_unpacked).
        /// </summary>
        public DarkCloud2Import(string ExtractedFolder, string UnpackedFolder, string GltfFolder)
        {
            this.ExtractedFolder = ExtractedFolder;
            this.UnpackedFolder = UnpackedFolder;
            this.GltfFolder = GltfFolder;
            Files = new EditedFiles();
            ListEditedTablePath = new List<string>();
            AddEditedTables();
            ShiftJis = System.Text.CodePagesEncodingProvider.Instance.GetEncoding(932);
            ListEffectName = new List<string>();
            ListEffectType = new List<int>();
            ListEffectFile = new List<string>();
            ListEffectScript = new List<string>();
            DicEffectByRow = new Dictionary<int, MonsterEffect>();
            DicEffectScriptByRow = new Dictionary<int, byte[]>();
            ListEffectTextureFile = new List<string>();
            ListSoundBankPath = new List<string>();
            DicActionCodeByItem = new Dictionary<int, int>();
        }

        /// <summary>
        /// The first file the import needs that is missing, or empty.
        /// </summary>
        public string GetMissingFilePath()
        {
            string ExecutablePath = Path.Combine(ExtractedFolder, ExecutableName);
            if (!File.Exists(ExecutablePath))
            {
                return ExecutablePath;
            }

            string MaxPath = Path.Combine(UnpackedFolder, MaxActionScriptPath);
            if (!File.Exists(MaxPath))
            {
                return MaxPath;
            }

            string MapFolder = Path.Combine(UnpackedFolder, DungeonMapFolder);
            if (!Directory.Exists(MapFolder))
            {
                return MapFolder;
            }

            return string.Empty;
        }

        /// <summary>
        /// Imports everything and returns one report line per kind of file.
        /// </summary>
        public List<string> Import()
        {
            List<string> ListReport = new List<string>();

            int MapCount = 0;
            int PackCount = 0;
            int MeshCount = 0;
            foreach (string MapPath in Directory.GetFiles(Path.Combine(UnpackedFolder, DungeonMapFolder), "*" + BrightSky2Content.MapExtension, SearchOption.AllDirectories))
            {
                string RelativeMapPath = GetRelativePath(MapPath);
                CopyFile(MapPath, BrightSky2Content.DataPath + RelativeMapPath);
                ImportMapTextures(RelativeMapPath);
                ImportSkyScript(Path.ChangeExtension(RelativeMapPath, BrightSky2Content.SkyExtension));
                ++MapCount;

                string ModelPackPath = Path.ChangeExtension(MapPath, BrightSky2Content.ModelPackExtension);
                if (File.Exists(ModelPackPath))
                {
                    MeshCount += CopyModelPack(ModelPackPath, ref PackCount);
                }
            }

            ListReport.Add("Copied " + MapCount + " dungeon maps into " + BrightSky2Content.DataPath + DungeonMapFolder + ".");
            ListReport.Add("Copied the info.cfg of " + PackCount + " model packs and " + MeshCount + " collision and camera meshes beside them.");
            ListReport.Add(ImportTreasureBoxes());
            ListReport.Add(ImportStoryEvents());

            int RoomScriptCount = 0;
            string RoomScriptFolder = Path.Combine(UnpackedFolder, BrightSky2Content.RoomScriptFolder);
            if (Directory.Exists(RoomScriptFolder))
            {
                foreach (string RoomScriptPath in Directory.GetFiles(RoomScriptFolder, "*" + BrightSky2Content.RoomScriptExtension))
                {
                    // The search also finds longer extensions that start the same, such as the .cfg_ leftovers.
                    if (Path.GetExtension(RoomScriptPath) == BrightSky2Content.RoomScriptExtension)
                    {
                        CopyFile(RoomScriptPath, BrightSky2Content.DataPath + GetRelativePath(RoomScriptPath));
                        ++RoomScriptCount;
                    }
                }
            }

            ListReport.Add("Copied " + RoomScriptCount + " room scripts into " + BrightSky2Content.DataPath + BrightSky2Content.RoomScriptFolder + ".");

            byte[] ArrayExecutable = File.ReadAllBytes(Path.Combine(ExtractedFolder, ExecutableName));
            List<ActionHit> ListDamageHit = ReadDamageTable(ArrayExecutable);
            ListEffectName.Clear();
            ListEffectType.Clear();
            ListEffectFile.Clear();
            ListEffectScript.Clear();
            DicEffectByRow.Clear();
            DicEffectScriptByRow.Clear();
            ListEffectTextureFile.Clear();
            ListSoundBankPath.Clear();
            foreach (string BaseSoundBank in BrightSky2Content.ArrayBaseSoundBank)
            {
                ListSoundBankPath.Add(BaseSoundBankFolder + BaseSoundBank + SoundBankExtension);
            }

            ListSoundBankPath.Add(BattleSoundBankPath);
            ListSoundBankPath.Add(SystemSoundBankPath);
            ListSoundBankPath.Add(GateSoundBankPath);
            ListSoundBankPath.Add(ClassChangeSoundBankPath);
            ListSoundBankPath.Add(RandomCircleSoundBankPath);
            ListSoundBankPath.Add(ShopSoundBankPath);
            ListSoundBankPath.AddRange(ArrayInventionSoundBankPath);
            ListSoundBankPath.AddRange(ArraySynthesisSoundBankPath);
            ListSoundBankPath.Add(ClownSoundBankPath);
            ListSoundBankPath.AddRange(ArrayTitleSoundBankPath);
            ListSoundBankPath.AddRange(ArrayFloorSoundBankPath);
            ListSoundBankPath.AddRange(ArrayStorySoundBankPath);
            ReadEffectTable(ArrayExecutable);

            foreach (DarkCloud2PartyMember ActiveMember in ArrayPartyMember)
            {
                ListReport.Add(ImportPartyWeapons(ActiveMember));
                ListReport.Add(ImportPartyMember(ActiveMember, ListDamageHit));
                ListReport.Add(ImportWeaponMoves(ActiveMember, ListDamageHit));
            }

            ListReport.Add(ImportCostumes());
            ListReport.Add(ImportRidepod(ListDamageHit));
            ListReport.Add(ImportVoices());

            ListReport.Add(ImportMonsters(ArrayExecutable, ListDamageHit));
            ListReport.Add(ImportMonsterForms(ArrayExecutable, ListDamageHit));
            ListReport.Add(ImportSparePictures());
            ListReport.Add(ImportMovingPictures());
            ListReport.Add(ImportSwordTrail());
            ListReport.Add(ImportEffectTextures());
            ListReport.Add(ImportInterfacePictures());
            ListReport.Add(ImportHelp());
            ListReport.Add(ImportMainMenu());
            ListReport.Add(ImportFloorMaps());
            ListReport.Add(ImportMonsterBook());
            ListReport.Add(ImportMovies());
            ListReport.Add(ImportFishing());
            ListReport.Add(ImportAquarium());
            ListReport.Add(ImportFishRaces());
            ListReport.Add(ImportTrainBattle());
            ListReport.Add(ImportSphedaTour());
            ListReport.Add(ImportSoundBanks());
            ListReport.Add(CopyModels());
            return ListReport;
        }

        /// <summary>
        /// The info.cfg of each .pcp of a floor's .mpk, and the members it gives TYPE 1 (collision) or TYPE 2 (camera collision), each written to
        /// Data/map/.../floor.mpk__pack.pcp/member.
        /// </summary>
        private int CopyModelPack(string ModelPackPath, ref int PackCount)
        {
            int MeshCount = 0;
            byte[] ArrayModelPack = File.ReadAllBytes(ModelPackPath);
            string RelativePackPath = GetRelativePath(ModelPackPath);

            foreach (string InnerPackName in DarkCloudPack.GetMemberNames(ArrayModelPack))
            {
                byte[] ArrayInnerPack = DarkCloudPack.GetMember(ArrayModelPack, InnerPackName);
                if (ArrayInnerPack == null)
                {
                    continue;
                }

                byte[] ArrayPackInfo = DarkCloudPack.GetMember(ArrayInnerPack, BrightSky2Content.PackInfoName);
                if (ArrayPackInfo == null)
                {
                    continue;
                }

                WriteFile(BrightSky2Content.GetInnerPackMemberPath(RelativePackPath, InnerPackName, BrightSky2Content.PackInfoName), ArrayPackInfo);
                ++PackCount;
                CopyMovingPieceInfo(RelativePackPath, InnerPackName, ArrayInnerPack);

                GridModelPack PackInfo = GridModelPack.Parse(Encoding.Latin1.GetString(ArrayPackInfo));
                foreach (KeyValuePair<string, int> ActiveModel in PackInfo.DicTypeByModelName)
                {
                    if (ActiveModel.Value != GridModelPack.TypeCollision && ActiveModel.Value != GridModelPack.TypeCamera
                        && !ActiveModel.Key.EndsWith(BrightSky2Content.GroundMaskEnd, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    byte[] ArrayMesh = DarkCloudPack.GetMember(ArrayInnerPack, ActiveModel.Key);
                    if (ArrayMesh != null)
                    {
                        WriteFile(BrightSky2Content.GetInnerPackMemberPath(RelativePackPath, InnerPackName, ActiveModel.Key), ArrayMesh);
                        ++MeshCount;
                    }
                }
            }

            return MeshCount;
        }

        /// <summary>
        /// A character of the party from the dungeon pack of its starting melee weapon.
        /// </summary>
        private string ImportPartyMember(DarkCloud2PartyMember Member, List<ActionHit> ListDamageHit)
        {
            int ActionCode;
            if (!DicActionCodeByItem.TryGetValue(Member.MainWeaponItem, out ActionCode))
            {
                ActionCode = 0;
            }

            return ImportPartyMemberPack(Member, ActionCode, BrightSky2Content.CharactersPath + Member.Name, ListDamageHit);
        }

        /// <summary>
        /// The same character from the pack of every other kind of melee weapon the import wrote for it, each with its own chain of blows.
        /// </summary>
        private string ImportWeaponMoves(DarkCloud2PartyMember Member, List<ActionHit> ListDamageHit)
        {
            List<int> ListActionCode = new List<int>();
            foreach (int ActionCode in DicActionCodeByItem.Values)
            {
                if (ActionCode > 0 && !ListActionCode.Contains(ActionCode))
                {
                    ListActionCode.Add(ActionCode);
                }
            }

            List<string> ListReport = new List<string>();
            foreach (int ActionCode in ListActionCode)
            {
                ListReport.Add(ImportPartyMemberPack(Member, ActionCode, BrightSky2Content.CharactersPath + BrightSky2Content.GetWeaponMovesPath(Member.Name, ActionCode), ListDamageHit));
            }

            return string.Join(Environment.NewLine, ListReport);
        }

        /// <summary>
        /// A character of the party from the dungeon pack of a melee weapon's model number: its model (its MODEL line, wearing its starting
        /// equipment), its height (BODY_SIZE) and every KEY line as a motion, at Bright Sky's 60 ticks a second. The motions the dungeon plays
        /// are found by their names. It moves at _SET_MOVE_SPEED's default and has no water.
        /// </summary>
        private string ImportPartyMemberPack(DarkCloud2PartyMember Member, int ActionCode, string OutputPath, List<ActionHit> ListDamageHit)
        {
            string PackPath = Member.GetBasePackPath(ActionCode);
            string PackFilePath = Path.Combine(UnpackedFolder, PackPath);
            if (!File.Exists(PackFilePath))
            {
                return Member.Name + " not imported: " + PackPath + " is missing.";
            }

            byte[] ArrayPack = File.ReadAllBytes(PackFilePath);
            byte[] ArrayConfig = DarkCloudPack.GetMember(ArrayPack, BrightSky2Content.PackInfoName);
            if (ArrayConfig == null)
            {
                return Member.Name + " not imported: " + PackPath + " has no " + BrightSky2Content.PackInfoName + ".";
            }

            string ModelName = string.Empty;
            float BodyHeight = DefaultBodyHeight;
            float BodyWidth = 0f;
            List<string> ListKeyName = new List<string>();
            PlayerCharacter NewCharacter = new PlayerCharacter();

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(ArrayConfig)))
            {
                if (ActiveStatement.Tag == "MODEL")
                {
                    ModelName = ActiveStatement.GetText(0);
                }
                else if (ActiveStatement.Tag == "SHADOW_MODEL")
                {
                    NewCharacter.ShadowModelName = ActiveStatement.GetText(0);
                }
                else if (ActiveStatement.Tag == "BODY_SIZE")
                {
                    BodyHeight = ActiveStatement.GetNumber(0);
                    BodyWidth = ActiveStatement.GetNumber(1);
                }
                else if (ActiveStatement.Tag == "KEY")
                {
                    ListKeyName.Add(ActiveStatement.GetText(0));
                    NewCharacter.ListMotion.Add(new MonsterMotion(ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2), ActiveStatement.GetNumber(3) * TickRateRatio));
                }
                else if (ActiveStatement.Tag == "OBJECT_NAME2")
                {
                    AddEntryObjects(ActiveStatement, NewCharacter.ListEntryObject);
                }
                else if (ActiveStatement.Tag == "SE" || ActiveStatement.Tag == "SELP")
                {
                    AddSoundCue(ActiveStatement, ListKeyName, NewCharacter.ListMotion, NewCharacter.ListSoundCue);
                }
            }

            AddExtraMotions(ModelName, ListKeyName, NewCharacter);
            NewCharacter.ShadowDrop = ShadowPlaneDrop;
            NewCharacter.Name = Member.Name;
            NewCharacter.SoundBank = Path.GetFileNameWithoutExtension(Member.SoundBankPath);
            if (!ListSoundBankPath.Contains(Member.SoundBankPath))
            {
                ListSoundBankPath.Add(Member.SoundBankPath);
            }

            NewCharacter.Number = Member.Number;
            NewCharacter.PartName = "body";
            NewCharacter.ModelPath = PackPath + "__" + ModelName + "__" + Member.ClothesPackName + "__" + Member.FeetPackName + "__" + Member.HeadPackName;
            NewCharacter.Height = BodyHeight;
            NewCharacter.MaximumHP = Member.StartingLife;
            NewCharacter.Defense = Member.Defence;
            NewCharacter.MaximumWater = 0f;
            NewCharacter.RunSpeed = DefaultMoveSpeed * TickRateRatio;
            NewCharacter.HasEyeCamera = false;
            NewCharacter.BodyWidth = BodyWidth;
            NewCharacter.ListMotionName = ListKeyName;
            NewCharacter.StartingWeaponPath = Member.Name + "/" + GetWeaponFileName(Member.MainWeaponItem);
            NewCharacter.StartingSubWeaponPath = Member.Name + "/" + GetWeaponFileName(Member.SubWeaponItem);
            NewCharacter.MainWeaponFrame = Member.MainWeaponFrame;
            NewCharacter.SubWeaponFrame = Member.SubWeaponFrame;

            string ActionScriptPath = Path.Combine(UnpackedFolder, Member.ActionScriptPath);
            if (File.Exists(ActionScriptPath))
            {
                CopyFile(ActionScriptPath, BrightSky2Content.DataPath + Member.ActionScriptPath);
                NewCharacter.ActionScriptPath = Member.ActionScriptPath;
                byte[] ArrayActionScript = File.ReadAllBytes(ActionScriptPath);
                AddNamedHits(ListDamageHit, ArrayActionScript, NewCharacter.ListHit);
                AddEffects(GetScriptTexts(ArrayActionScript), NewCharacter.ListEffect, NewCharacter.ListHit, ListDamageHit);
            }

            Dictionary<string, bool> DicEngineEffectName = new Dictionary<string, bool>();
            foreach (string EngineEffectName in Member.ArrayEngineEffectName)
            {
                DicEngineEffectName[EngineEffectName] = true;
            }

            AddEffects(DicEngineEffectName, NewCharacter.ListEffect, NewCharacter.ListHit, ListDamageHit);

            foreach (string EngineHitName in Member.ArrayEngineHitName)
            {
                ActionHit GunHit = FindHit(ListDamageHit, EngineHitName);
                if (GunHit != null && FindHit(NewCharacter.ListHit, EngineHitName) == null)
                {
                    NewCharacter.ListHit.Add(GunHit);
                }
            }

            AddStoneHit(ListDamageHit, NewCharacter.ListHit);

            List<string> ListMissingMotion = new List<string>();
            NewCharacter.IdleMotion = FindMotion(ListKeyName, "立ち", ListMissingMotion);
            NewCharacter.RunMotion = FindMotion(ListKeyName, "走り", ListMissingMotion);
            NewCharacter.LockedStanceMotion = FindMotion(ListKeyName, "バトル立ち", ListMissingMotion);
            NewCharacter.StrafeRightMotion = FindMotion(ListKeyName, "バトル歩き（右）", ListMissingMotion);
            NewCharacter.StrafeLeftMotion = FindMotion(ListKeyName, "バトル歩き（左）", ListMissingMotion);
            NewCharacter.StrafeFrontMotion = FindMotion(ListKeyName, "バトル歩き（前）", ListMissingMotion);
            NewCharacter.StrafeBackMotion = FindMotion(ListKeyName, "バトル歩き（後）", ListMissingMotion);
            NewCharacter.GuardRaiseMotion = FindMotion(ListKeyName, "ガード入り", ListMissingMotion);
            NewCharacter.GuardHoldMotion = FindMotion(ListKeyName, "ガードループ", ListMissingMotion);
            NewCharacter.GuardLowerMotion = FindMotion(ListKeyName, "ガード戻り", ListMissingMotion);
            NewCharacter.GuardWalkMotion = NewCharacter.GuardHoldMotion;
            NewCharacter.HurtMotion = FindMotion(ListKeyName, "ダメージ", ListMissingMotion);
            NewCharacter.DownMotion = FindMotion(ListKeyName, "吹っ飛び", ListMissingMotion);
            NewCharacter.DeathMotion = FindMotion(ListKeyName, "死に", ListMissingMotion);
            NewCharacter.ThrowMotion = FindMotion(ListKeyName, "アイテム投げ", ListMissingMotion);
            NewCharacter.AimMotion = FindMotion(ListKeyName, Member.AimMotionName, ListMissingMotion);
            NewCharacter.AttackMotion = FindMotion(ListKeyName, Member.AttackMotionName, ListMissingMotion);
            NewCharacter.ChargeHoldMotion = FindMotion(ListKeyName, "ためループ", ListMissingMotion);
            NewCharacter.ChargeReleaseMotion = FindMotion(ListKeyName, "ため攻撃", ListMissingMotion);
            NewCharacter.ChargeWalkMotion = FindMotion(ListKeyName, "ため移動", ListMissingMotion);
            NewCharacter.DrinkMotion = NewCharacter.IdleMotion;
            NewCharacter.JumpRiseMotion = NewCharacter.IdleMotion;
            NewCharacter.JumpHangMotion = NewCharacter.IdleMotion;
            NewCharacter.JumpFallMotion = NewCharacter.IdleMotion;
            NewCharacter.JumpLandMotion = NewCharacter.IdleMotion;
            NewCharacter.AttackHoldMotion = NewCharacter.AttackMotion;
            NewCharacter.AttackReleaseMotion = NewCharacter.AttackMotion;
            NewCharacter.ChargeEndMotion = NewCharacter.ChargeReleaseMotion;
            SetKeyRange(NewCharacter, NewCharacter.GuardRaiseMotion, NewCharacter.GuardLowerMotion, NewCharacter.DeathMotion);

            string CharacterPath = OutputPath + PlayerCharacter.FileExtension;
            SaveCharacter(NewCharacter, CharacterPath);

            string Report = "Wrote " + CharacterPath + " with " + NewCharacter.ListMotion.Count + " motions, " + NewCharacter.ListHit.Count + " hits, " + NewCharacter.ListEffect.Count
                + " effects, " + NewCharacter.ListSoundCue.Count + " sound cues and the action script " + NewCharacter.ActionScriptPath + ".";
            if (ListMissingMotion.Count > 0)
            {
                Report += " Motions not found: " + string.Join(", ", ListMissingMotion) + ".";
            }

            return Report;
        }

        /// <summary>
        /// The motions of the packs the dungeon scripts load onto the character (_LOAD_MOTION), after its own: the packs named after its model, the
        /// one of the forest's way in and the one of its locked doors, in the order the Explorer's export gives their animations.
        /// </summary>
        private void AddExtraMotions(string ModelName, List<string> ListKeyName, PlayerCharacter NewCharacter)
        {
            string MotionFolder = Path.Combine(UnpackedFolder, BrightSky2Content.ExtraMotionFolder);
            if (!Directory.Exists(MotionFolder))
            {
                return;
            }

            List<string> ListMotionPackPath = new List<string>(Directory.GetFiles(MotionFolder, Path.GetFileNameWithoutExtension(ModelName) + "_*.chr"));
            ListMotionPackPath.Sort(StringComparer.OrdinalIgnoreCase);
            string EntryPackName = MaxEntryPackName;
            string DoorPackName = MaxDoorPackName;
            if (ModelName.StartsWith(MonicaModelStart, StringComparison.OrdinalIgnoreCase))
            {
                EntryPackName = MonicaEntryPackName;
                DoorPackName = MonicaDoorPackName;
            }

            ListMotionPackPath.Add(Path.Combine(MotionFolder, EntryPackName));
            ListMotionPackPath.Add(Path.Combine(UnpackedFolder, BrightSky2Content.DoorMotionFolder, DoorPackName));
            foreach (string MotionPackPath in ListMotionPackPath)
            {
                byte[] ArrayConfig = DarkCloudPack.GetMember(File.ReadAllBytes(MotionPackPath), BrightSky2Content.PackInfoName);
                if (ArrayConfig == null)
                {
                    continue;
                }

                foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(ArrayConfig)))
                {
                    if (ActiveStatement.Tag == "KEY")
                    {
                        ListKeyName.Add(ActiveStatement.GetText(0));
                        NewCharacter.ListMotion.Add(new MonsterMotion(ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2),
                            ActiveStatement.GetNumber(3) * TickRateRatio));
                    }
                    else if (ActiveStatement.Tag == "SE" || ActiveStatement.Tag == "SELP")
                    {
                        AddSoundCue(ActiveStatement, ListKeyName, NewCharacter.ListMotion, NewCharacter.ListSoundCue);
                    }
                }
            }
        }

        /// <summary>
        /// The model a pack's info.cfg casts its shadow with (SHADOW_MODEL), or empty.
        /// </summary>
        private string GetShadowModelName(byte[] ArrayConfig)
        {
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(ArrayConfig)))
            {
                if (ActiveStatement.Tag == "SHADOW_MODEL")
                {
                    return ActiveStatement.GetText(0);
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// The ridepod as Characters/Ridepod.bsc (SetupMainUnit's USER_CHARA_ROBO and SetupRobo): its legs are the character (their pack's
        /// motions, size, entry objects and sounds), and the arm, the body, the Max inside, the back pack and Max's cap are its parts, hung
        /// from frames of the chain (the arm from the legs' "body" frame of the arm's offset, the body from the arm's "spine", Max from the
        /// body's "joint2", the pack from its "joint1", the cap from Max's "hat"; the arm's "ude" takes the place of its "arm" frame of the
        /// body's offset). From the RB_PARTS lines: its life is the pack's energy, its defence the body's, its move type the legs' and its
        /// attack type the arm's; the arm is its weapon (Weapons/Ridepod), with the arm's attack, durability and elements, and the energy pack
        /// its second weapon, for its icon. GetRoboPartsInfo
        /// picks the Max inside by the body's offset and Max's clothes (mints0 body offset, then a to f by the clothes' number).
        /// </summary>
        private string ImportRidepod(List<ActionHit> ListDamageHit)
        {
            string ItemTableFilePath = Path.Combine(UnpackedFolder, ItemTablePath);
            string PartTableFilePath = Path.Combine(UnpackedFolder, RidepodPartTablePath);
            if (!File.Exists(ItemTableFilePath) || !File.Exists(PartTableFilePath))
            {
                return RidepodCharacterName + " not imported: " + ItemTablePath + " or " + RidepodPartTablePath + " is missing.";
            }

            Dictionary<int, GridMapStatement> DicItemByNumber = new Dictionary<int, GridMapStatement>();
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(ItemTableFilePath))))
            {
                if (ActiveStatement.Tag == "COM" && !DicItemByNumber.ContainsKey(ActiveStatement.GetInteger(0)))
                {
                    DicItemByNumber.Add(ActiveStatement.GetInteger(0), ActiveStatement);
                }
            }

            Dictionary<int, GridMapStatement> DicPartByItem = new Dictionary<int, GridMapStatement>();
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(PartTableFilePath))))
            {
                if (ActiveStatement.Tag == "RB_PARTS" && !DicPartByItem.ContainsKey(ActiveStatement.GetInteger(0)))
                {
                    DicPartByItem.Add(ActiveStatement.GetInteger(0), ActiveStatement);
                }
            }

            int[] ArrayPartItem = new int[] { RidepodBodyItem, RidepodArmItem, RidepodLegItem, RidepodPackItem };
            foreach (int PartItem in ArrayPartItem)
            {
                if (!DicItemByNumber.ContainsKey(PartItem) || !DicPartByItem.ContainsKey(PartItem))
                {
                    return RidepodCharacterName + " not imported: item " + PartItem + " has no COM or RB_PARTS line.";
                }
            }

            // RB_PARTS item, kind, capacity, offset, then by kind: body defence; arm WHP, attack, unused, 8 elements, attack type; legs
            // unused, move type; pack energy.
            GridMapStatement BodyPart = DicPartByItem[RidepodBodyItem];
            GridMapStatement ArmPart = DicPartByItem[RidepodArmItem];
            GridMapStatement LegPart = DicPartByItem[RidepodLegItem];
            GridMapStatement PackPart = DicPartByItem[RidepodPackItem];
            int BodyOffset = BodyPart.GetInteger(3);
            int ArmOffset = ArmPart.GetInteger(3);
            string LegFileName = DicItemByNumber[RidepodLegItem].GetText(9);
            string ArmFileName = DicItemByNumber[RidepodArmItem].GetText(9);
            string BodyFileName = DicItemByNumber[RidepodBodyItem].GetText(9);
            string PackFileName = DicItemByNumber[RidepodPackItem].GetText(9);

            string LegPackPath = RidepodFolder + LegFileName + BrightSky2Content.CharacterPackExtension;
            byte[] ArrayLegConfig = ReadPackConfig(LegPackPath);
            byte[] ArrayArmConfig = ReadPackConfig(RidepodFolder + ArmFileName + BrightSky2Content.CharacterPackExtension);
            if (ArrayLegConfig == null || ArrayArmConfig == null)
            {
                return RidepodCharacterName + " not imported: the packs of " + LegFileName + " or " + ArmFileName + " are missing or have no "
                    + BrightSky2Content.PackInfoName + ".";
            }

            PlayerCharacter NewCharacter = new PlayerCharacter();
            List<string> ListKeyName = new List<string>();
            float BodyHeight = DefaultBodyHeight;
            float BodyWidth = 0f;
            string LegModelName = ReadPartConfig(ArrayLegConfig, ListKeyName, NewCharacter.ListMotion, NewCharacter.ListSoundCue, NewCharacter.ListEntryObject,
                ref BodyHeight, ref BodyWidth);

            NewCharacter.ShadowModelName = GetShadowModelName(ArrayLegConfig);
            NewCharacter.ShadowDrop = ShadowPlaneDrop;
            NewCharacter.Name = RidepodCharacterName;
            NewCharacter.Number = RidepodNumber;
            NewCharacter.PartName = "leg";
            NewCharacter.ModelPath = LegPackPath + "__" + LegModelName;
            NewCharacter.Height = BodyHeight;
            NewCharacter.BodyWidth = BodyWidth;
            NewCharacter.ListMotionName = ListKeyName;
            NewCharacter.MaximumHP = PackPart.GetInteger(4);
            NewCharacter.Defense = BodyPart.GetInteger(4);
            NewCharacter.MaximumWater = 0f;
            NewCharacter.RunSpeed = DefaultMoveSpeed * TickRateRatio;
            NewCharacter.HasEyeCamera = false;
            NewCharacter.MoveType = LegPart.GetInteger(5);
            NewCharacter.AttackType = ArmPart.GetInteger(15);
            NewCharacter.StartingWeaponPath = RidepodCharacterName + "/" + ArmFileName;
            NewCharacter.StartingSubWeaponPath = RidepodCharacterName + "/" + PackFileName;
            NewCharacter.MainWeaponFrame = string.Empty;
            NewCharacter.SubWeaponFrame = string.Empty;

            string SoundBankPath = "snd2/chara/" + GetRidepodSoundBank(ArmOffset) + ".snd";
            NewCharacter.SoundBank = Path.GetFileNameWithoutExtension(SoundBankPath);
            if (!ListSoundBankPath.Contains(SoundBankPath))
            {
                ListSoundBankPath.Add(SoundBankPath);
            }

            PlayerCharacterPart ArmPartModel = new PlayerCharacterPart();
            string ArmModelName = ReadPartConfig(ArrayArmConfig, ArmPartModel.ListMotionName, ArmPartModel.ListMotion, ArmPartModel.ListSoundCue, null,
                ref BodyHeight, ref BodyWidth);
            ArmPartModel.Name = "arm";
            ArmPartModel.Offset = ArmOffset;
            ArmPartModel.ModelPath = RidepodFolder + ArmFileName + BrightSky2Content.CharacterPackExtension + "__" + ArmModelName;
            ArmPartModel.ParentFrame = "body" + ArmOffset;
            ArmPartModel.MovedFrame = "ude";
            ArmPartModel.PlaceFrame = "arm" + BodyOffset;
            NewCharacter.ListPart.Add(ArmPartModel);

            NewCharacter.ListPart.Add(CreateStillPart("body", RidepodFolder + BodyFileName + BrightSky2Content.CharacterPackExtension, "spine"));
            string StartingClothes = Path.GetFileNameWithoutExtension(ArrayPartyMember[0].ClothesPackName);
            NewCharacter.ListPart.Add(CreateStillPart(BrightSky2Content.RidepodDriverPartName, RidepodFolder + GetRidepodDriverFileName(StartingClothes, BodyOffset),
                RidepodDriverFrame));
            NewCharacter.ListPart.Add(CreateStillPart("bpack", RidepodFolder + PackFileName + BrightSky2Content.CharacterPackExtension, "joint1"));
            NewCharacter.ListPart.Add(CreateStillPart(BrightSky2Content.RidepodCapPartName, PartyWeaponFolder + ArrayPartyMember[0].HeadPackName, RidepodCapFrame));
            foreach (KeyValuePair<int, GridMapStatement> ActiveItem in DicItemByNumber)
            {
                if (ActiveItem.Value.GetInteger(1) == DarkCloud2ItemInfo.TypeMaxHat)
                {
                    NewCharacter.ListPartChoice.Add(CreateStillPart(BrightSky2Content.RidepodCapPartName + ActiveItem.Key,
                        PartyWeaponFolder + ActiveItem.Value.GetText(9) + BrightSky2Content.CharacterPackExtension, RidepodCapFrame));
                }
            }

            List<string> ListMissingModel = new List<string>();
            if (!File.Exists(Path.Combine(GltfFolder, NewCharacter.ModelPath + BrightSky2Content.ModelExtension)))
            {
                ListMissingModel.Add(NewCharacter.ModelPath);
            }

            foreach (PlayerCharacterPart ActivePart in NewCharacter.ListPart)
            {
                if (!File.Exists(Path.Combine(GltfFolder, ActivePart.ModelPath + BrightSky2Content.ModelExtension)))
                {
                    ListMissingModel.Add(ActivePart.ModelPath);
                }
            }

            string ActionScriptPath = Path.Combine(UnpackedFolder, RidepodActionScriptPath);
            if (File.Exists(ActionScriptPath))
            {
                CopyFile(ActionScriptPath, BrightSky2Content.DataPath + RidepodActionScriptPath);
                NewCharacter.ActionScriptPath = RidepodActionScriptPath;
                byte[] ArrayActionScript = File.ReadAllBytes(ActionScriptPath);
                AddNamedHits(ListDamageHit, ArrayActionScript, NewCharacter.ListHit);
                AddEffects(GetScriptTexts(ArrayActionScript), NewCharacter.ListEffect, NewCharacter.ListHit, ListDamageHit);
            }

            // _SHOT's muzzle flash and the hits of the ridepod's guns (cannon, machine gun, missiles, lasers), the foot effects of CheckFootEffect
            // and GuardEffectSet, which the engine names.
            Dictionary<string, bool> DicEngineEffectName = new Dictionary<string, bool>();
            foreach (string EngineEffectName in ArrayRidepodEffect)
            {
                DicEngineEffectName[EngineEffectName] = true;
            }

            AddEffects(DicEngineEffectName, NewCharacter.ListEffect, NewCharacter.ListHit, ListDamageHit);
            foreach (string EngineHitName in ArrayRidepodHit)
            {
                ActionHit GunHit = FindHit(ListDamageHit, EngineHitName);
                if (GunHit != null && FindHit(NewCharacter.ListHit, EngineHitName) == null)
                {
                    NewCharacter.ListHit.Add(GunHit);
                }
            }

            AddStoneHit(ListDamageHit, NewCharacter.ListHit);

            List<string> ListMissingMotion = new List<string>();
            NewCharacter.IdleMotion = FindMotion(ListKeyName, "立ち-足", ListMissingMotion);
            NewCharacter.RunMotion = FindMotion(ListKeyName, "走り-足", ListMissingMotion);
            NewCharacter.GuardHoldMotion = FindMotion(ListKeyName, "ガード", ListMissingMotion);
            NewCharacter.AttackMotion = FindMotion(ListKeyName, "右手攻撃", ListMissingMotion);

            string WeaponPath = BrightSky2Content.WeaponsPath + NewCharacter.StartingWeaponPath + Weapon.FileExtension;
            int PieceCount = ImportRidepodPieces(DicItemByNumber, DicPartByItem, NewCharacter.ListPartChoice);

            string CharacterPath = BrightSky2Content.CharactersPath + RidepodCharacterName + PlayerCharacter.FileExtension;
            SaveCharacter(NewCharacter, CharacterPath);

            string Report = "Wrote " + CharacterPath + " with " + NewCharacter.ListMotion.Count + " motions, " + NewCharacter.ListPart.Count + " parts, "
                + NewCharacter.ListHit.Count + " hits, " + NewCharacter.ListPartChoice.Count + " part choices and " + PieceCount + " pieces (" + WeaponPath
                + " fitted).";
            if (ListMissingMotion.Count > 0)
            {
                Report += " Motions not found: " + string.Join(", ", ListMissingMotion) + ".";
            }

            if (ListMissingModel.Count > 0)
            {
                Report += " Models not in the glTF export: " + string.Join(", ", ListMissingModel) + ".";
            }

            return Report;
        }

        /// <summary>
        /// Every piece of RB_PARTS as a weapon file of the ridepod (Weapons/Ridepod/ by its COM file name), the player fitting one of each kind:
        /// an arm with its durability (WHP), attack, wear resistance (durable), elements and attack type; legs with their move type; a body
        /// with its defence; an energy pack with its energy; each with the capacity it takes. The arms' and legs' models get a part choice with their pack's motions and sounds
        /// (and the legs their size and entry objects), and each body number the Max inside it seats; the arms' sound banks are imported.
        /// Returns how many pieces were written.
        /// </summary>
        private int ImportRidepodPieces(Dictionary<int, GridMapStatement> DicItemByNumber, Dictionary<int, GridMapStatement> DicPartByItem,
            List<PlayerCharacterPart> ListPartChoice)
        {
            Dictionary<int, string> DicNameByMessage = ReadItemNames();
            List<int> ListBodyOffset = new List<int>();
            int PieceCount = 0;
            foreach (KeyValuePair<int, GridMapStatement> ActivePiece in DicPartByItem)
            {
                GridMapStatement ItemStatement;
                if (!DicItemByNumber.TryGetValue(ActivePiece.Key, out ItemStatement))
                {
                    continue;
                }

                GridMapStatement PartStatement = ActivePiece.Value;
                string PieceFileName = ItemStatement.GetText(9);
                string PiecePackPath = RidepodFolder + PieceFileName + BrightSky2Content.CharacterPackExtension;
                int Kind = PartStatement.GetInteger(1);
                int Offset = PartStatement.GetInteger(3);
                Weapon PieceWeapon = CreatePartWeapon(ItemStatement, DicNameByMessage, string.Empty);
                PieceWeapon.Owner = RidepodNumber;
                PieceWeapon.PartOffset = Offset;
                PieceWeapon.CapacityUse = PartStatement.GetInteger(2);

                if (Kind == RidepodArmKind || Kind == RidepodLegKind)
                {
                    byte[] ArrayConfig = ReadPackConfig(PiecePackPath);
                    if (ArrayConfig == null)
                    {
                        continue;
                    }

                    PlayerCharacterPart NewChoice = new PlayerCharacterPart();
                    float Height = DefaultBodyHeight;
                    float Width = 0f;
                    string ModelName = ReadPartConfig(ArrayConfig, NewChoice.ListMotionName, NewChoice.ListMotion, NewChoice.ListSoundCue, NewChoice.ListEntryObject,
                        ref Height, ref Width);
                    NewChoice.ModelPath = PiecePackPath + "__" + ModelName;
                    NewChoice.Offset = Offset;
                    PieceWeapon.ModelPath = NewChoice.ModelPath;
                    if (Kind == RidepodArmKind)
                    {
                        NewChoice.Name = "arm";
                        NewChoice.ParentFrame = "body" + Offset;
                        NewChoice.MovedFrame = "ude";
                        NewChoice.ListEntryObject.Clear();
                        PieceWeapon.RidepodPart = Weapon.RidepodParts.Arm;
                        PieceWeapon.WHP = PartStatement.GetInteger(4);
                        PieceWeapon.Attack = PartStatement.GetInteger(5);
                        PieceWeapon.AttackMaximum = PieceWeapon.Attack;
                        PieceWeapon.Endurance = PartStatement.GetInteger(6);
                        for (int E = 0; E < ActionHit.ElementCount; ++E)
                        {
                            PieceWeapon.ArrayElement[E] = PartStatement.GetInteger(7 + E);
                        }

                        PieceWeapon.PartType = PartStatement.GetInteger(15);
                        string SoundBankPath = "snd2/chara/" + GetRidepodSoundBank(Offset) + ".snd";
                        if (!ListSoundBankPath.Contains(SoundBankPath))
                        {
                            ListSoundBankPath.Add(SoundBankPath);
                        }
                    }
                    else
                    {
                        NewChoice.Name = "leg";
                        NewChoice.Height = Height;
                        NewChoice.BodyWidth = Width;
                        PieceWeapon.RidepodPart = Weapon.RidepodParts.Legs;
                        PieceWeapon.PartType = PartStatement.GetInteger(5);
                    }

                    ListPartChoice.Add(NewChoice);
                }
                else if (Kind == RidepodBodyKind)
                {
                    PieceWeapon.RidepodPart = Weapon.RidepodParts.Body;
                    PieceWeapon.ModelPath = CreateStillPart("body", PiecePackPath, "spine").ModelPath;
                    PieceWeapon.Defense = PartStatement.GetInteger(4);
                    if (!ListBodyOffset.Contains(Offset))
                    {
                        ListBodyOffset.Add(Offset);
                        AddRidepodDrivers(DicItemByNumber, Offset, ListPartChoice);
                    }
                }
                else if (Kind == RidepodPackKind)
                {
                    PieceWeapon.RidepodPart = Weapon.RidepodParts.Pack;
                    PieceWeapon.ModelPath = CreateStillPart("bpack", PiecePackPath, "joint1").ModelPath;
                    PieceWeapon.Energy = PartStatement.GetInteger(4);
                }
                else
                {
                    continue;
                }

                SaveWeapon(PieceWeapon, BrightSky2Content.WeaponsPath + RidepodCharacterName + "/" + PieceFileName + Weapon.FileExtension);
                ++PieceCount;
            }

            return PieceCount;
        }

        /// <summary>
        /// The streamed voices the dungeon plays, from SOUND.DAT (SOUND.HD3: 16-byte records of name offset, size, sector, sector count, then
        /// the names): CRoboVoiceSystem's lines, each 8520xxx.wav as Sounds/RoboVoice/se&lt;xxx&gt;.wav, the cleared floor's and the story events'
        /// (1030010.wav as Sounds/StoryVoice/se1030010.wav).
        /// </summary>
        private string ImportVoices()
        {
            string IndexPath = Path.Combine(ExtractedFolder, "SOUND.HD3");
            string DataPath = Path.Combine(ExtractedFolder, "SOUND.DAT");
            if (!File.Exists(IndexPath) || !File.Exists(DataPath))
            {
                return "Voices not imported: SOUND.HD3 or SOUND.DAT is missing.";
            }

            byte[] ArrayIndex = File.ReadAllBytes(IndexPath);
            int RecordCount = BitConverter.ToInt32(ArrayIndex, 0) / 16;
            int VoiceCount = 0;
            FileStream DataStream = new FileStream(DataPath, FileMode.Open, FileAccess.Read);
            BinaryReader DataReader = new BinaryReader(DataStream);
            for (int R = 0; R < RecordCount; ++R)
            {
                int NameOffset = BitConverter.ToInt32(ArrayIndex, R * 16);
                int Size = BitConverter.ToInt32(ArrayIndex, R * 16 + 4);
                long Sector = BitConverter.ToUInt32(ArrayIndex, R * 16 + 8);
                string Name = ReadText(ArrayIndex, NameOffset, ArrayIndex.Length - NameOffset);
                string VoiceBank = BrightSky2Content.FloorClearVoiceBank;
                int VoiceNumber = Array.IndexOf(ArrayFloorClearVoice, Name);
                if (VoiceNumber < 0 && IsStoryVoice(Name))
                {
                    VoiceBank = BrightSky2Content.StoryVoiceBank;
                    VoiceNumber = int.Parse(Name.Substring(0, 7));
                }

                if (VoiceNumber < 0)
                {
                    VoiceBank = RidepodVoiceBank;
                    if (!Name.StartsWith(RidepodVoiceStart, StringComparison.Ordinal) || Name.Length != 11
                        || !int.TryParse(Name.Substring(4, 3), out VoiceNumber))
                    {
                        continue;
                    }
                }

                DataStream.Seek(Sector * 2048, SeekOrigin.Begin);
                byte[] ArrayVoice = DataReader.ReadBytes(Size);
                string VoicePath = BrightSky2Content.SoundsPath + VoiceBank + "/se" + VoiceNumber + ".wav";
                Directory.CreateDirectory(Path.GetDirectoryName(VoicePath));
                File.WriteAllBytes(VoicePath, ArrayVoice);
                ++VoiceCount;
            }

            DataReader.Close();
            DataStream.Close();
            return "Wrote " + VoiceCount + " voices to " + BrightSky2Content.SoundsPath + RidepodVoiceBank + ", " + BrightSky2Content.FloorClearVoiceBank + " and "
                + BrightSky2Content.StoryVoiceBank + ".";
        }

        private static bool IsStoryVoice(string Name)
        {
            int VoiceNumber;
            return Name.Length == 11 && Array.IndexOf(ArrayStoryVoiceStart, Name.Substring(0, 3)) >= 0 && int.TryParse(Name.Substring(0, 7), out VoiceNumber);
        }

        /// <summary>
        /// GetRoboSoundFileName: the sound bank of an arm of that RB_PARTS number, CH_0 followed by the number plus 0x27, kept within 0x28 to 0x32.
        /// </summary>
        public static string GetRidepodSoundBank(int ArmOffset)
        {
            int SoundNumber = ArmOffset + RidepodSoundOffset;
            if (SoundNumber < 0x28 || SoundNumber > 0x32)
            {
                SoundNumber = 0x28;
            }

            return "CH_0" + SoundNumber;
        }

        /// <summary>
        /// A ridepod part as a weapon file of the ridepod (its arm, the weapon its hits deal, and its energy pack, whose icon the board shows as
        /// CopyActiveIconTexture copies both icons): from its COM line its name's message and its icon cell.
        /// </summary>
        private static Weapon CreatePartWeapon(GridMapStatement ItemStatement, Dictionary<int, string> DicNameByMessage, string ModelPath)
        {
            Weapon NewWeapon = new Weapon();
            NewWeapon.Name = ItemStatement.GetText(9);
            string ItemName;
            if (DicNameByMessage.TryGetValue(ItemStatement.GetInteger(8), out ItemName))
            {
                NewWeapon.Name = ItemName;
            }

            NewWeapon.ModelPath = ModelPath;
            NewWeapon.IconIndex = ItemStatement.GetInteger(7);
            return NewWeapon;
        }

        private void SaveWeapon(Weapon SavedWeapon, string WeaponPath)
        {
            if (!Files.CanWrite(WeaponPath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(WeaponPath));
            FileStream WeaponStream = new FileStream(WeaponPath, FileMode.Create, FileAccess.Write);
            BinaryWriter WeaponWriter = new BinaryWriter(WeaponStream, Encoding.UTF8);
            SavedWeapon.Save(WeaponWriter);
            WeaponWriter.Close();
            WeaponStream.Close();
        }

        private void SaveCharacter(PlayerCharacter SavedCharacter, string CharacterPath)
        {
            if (!Files.CanWrite(CharacterPath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(CharacterPath));
            FileStream CharacterStream = new FileStream(CharacterPath, FileMode.Create, FileAccess.Write);
            BinaryWriter CharacterWriter = new BinaryWriter(CharacterStream, Encoding.UTF8);
            SavedCharacter.Save(CharacterWriter);
            CharacterWriter.Close();
            CharacterStream.Close();
        }

        private void SaveMonster(Monster SavedMonster, string MonsterPath)
        {
            if (!Files.CanWrite(MonsterPath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(MonsterPath));
            FileStream MonsterStream = new FileStream(MonsterPath, FileMode.Create, FileAccess.Write);
            BinaryWriter MonsterWriter = new BinaryWriter(MonsterStream, Encoding.UTF8);
            SavedMonster.Save(MonsterWriter);
            MonsterWriter.Close();
            MonsterStream.Close();
        }

        /// <summary>
        /// The Max inside a body in each of his clothes, named by the clothes' item, with the ones he wears after the seventh chapter
        /// (GetRoboPartsInfo adds 10 to the body's offset).
        /// </summary>
        private void AddRidepodDrivers(Dictionary<int, GridMapStatement> DicItemByNumber, int BodyOffset, List<PlayerCharacterPart> ListPartChoice)
        {
            foreach (KeyValuePair<int, GridMapStatement> ActiveItem in DicItemByNumber)
            {
                if (ActiveItem.Value.GetInteger(1) == DarkCloud2ItemInfo.TypeMaxClothes)
                {
                    string ClothesFileName = ActiveItem.Value.GetText(9);
                    string DriverName = BrightSky2Content.RidepodDriverPartName + ActiveItem.Key;
                    ListPartChoice.Add(CreateRidepodDriver(DriverName, GetRidepodDriverFileName(ClothesFileName, BodyOffset), BodyOffset));
                    ListPartChoice.Add(CreateRidepodDriver(DriverName + BrightSky2Content.LateClothesEnd,
                        GetRidepodDriverFileName(ClothesFileName, BodyOffset + LateDriverOffset), BodyOffset));
                }
            }
        }

        private PlayerCharacterPart CreateRidepodDriver(string DriverName, string DriverFileName, int BodyOffset)
        {
            PlayerCharacterPart NewDriver = CreateStillPart(DriverName, RidepodFolder + DriverFileName, RidepodDriverFrame);
            NewDriver.Offset = BodyOffset;
            return NewDriver;
        }

        /// <summary>
        /// GetRoboPartsInfo's pack of the Max inside the ridepod: mints0 (mints past offset 9) with the body's offset, then a to f by the number
        /// of Max's clothes (c01fuku1 is a).
        /// </summary>
        private static string GetRidepodDriverFileName(string ClothesFileName, int BodyOffset)
        {
            string FilePrefix = "mints0";
            if (BodyOffset >= 10)
            {
                FilePrefix = "mints";
            }

            char ClothesLetter = (char)('a' + ClothesFileName[ClothesFileName.Length - 1] - '1');
            return FilePrefix + BodyOffset + ClothesLetter + BrightSky2Content.CharacterPackExtension;
        }

        /// <summary>
        /// Each head item, pair of shoes and clothes of Max and Monica (the item table's types 5 to 10) cut from an export of them wearing it, and
        /// the faces of the clothes, which have a second version for the end of the story. The export of a head item or of shoes has the ones of the same
        /// number together. The picture is the one of the menu where a new game's clothes are chosen.
        /// </summary>
        private string ImportCostumes()
        {
            SavePictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, ClothesMenuPicturePath)), BrightSky2Content.MenuTextureFolder);
            int PieceCount = 0;
            List<string> ListMissingModel = new List<string>();
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(Path.Combine(UnpackedFolder, ItemTablePath)))))
            {
                int ItemType = 0;
                if (ActiveStatement.Tag == "COM")
                {
                    ItemType = ActiveStatement.GetInteger(1);
                }

                if (ItemType < DarkCloud2ItemInfo.TypeMaxClothes || ItemType > DarkCloud2ItemInfo.TypeMonicaBoots)
                {
                    continue;
                }

                string FileName = ActiveStatement.GetText(9);
                PieceCount += ImportCostumePiece(ItemType, FileName, ListMissingModel);
                if (CostumePiece.GetKind(ItemType) == CostumePiece.Kinds.Clothes)
                {
                    PieceCount += ImportCostumePiece(ItemType, FileName + BrightSky2Content.LateClothesEnd, ListMissingModel);
                }
            }

            string Report = "Wrote " + PieceCount + " pieces of clothing.";
            if (ListMissingModel.Count > 0)
            {
                Report += " Models not in the glTF export: " + string.Join(", ", ListMissingModel) + ".";
            }

            return Report;
        }

        /// <summary>
        /// One piece of clothing, by the name of its pack; returns how many were written.
        /// </summary>
        private int ImportCostumePiece(int ItemType, string FileName, List<string> ListMissingModel)
        {
            string PackName = FileName + BrightSky2Content.CharacterPackExtension;
            CostumePiece Piece = new CostumePiece(CostumePiece.GetKind(ItemType), CostumePiece.GetOwner(ItemType), BrightSky2Content.GetCostumePiecePath(FileName));
            DarkCloud2PartyMember Member = ArrayPartyMember[Piece.CharacterNumber];
            string ClothesPackName = Member.ClothesPackName;
            string FeetPackName = Member.FeetPackName;
            string HeadPackName = Member.HeadPackName;
            if (Piece.Kind == CostumePiece.Kinds.Clothes)
            {
                ClothesPackName = PackName;
                ImportEventFaces(PartyWeaponFolder + PackName);
            }
            else if (PackName != FeetPackName && PackName != HeadPackName)
            {
                string NumberEnd = FileName.Substring(FileName.Length - 1) + BrightSky2Content.CharacterPackExtension;
                FeetPackName = FeetPackName.Substring(0, FeetPackName.Length - NumberEnd.Length) + NumberEnd;
                HeadPackName = HeadPackName.Substring(0, HeadPackName.Length - NumberEnd.Length) + NumberEnd;
            }

            string ModelPath = Path.Combine(GltfFolder, ArrayCostumeModelStart[Piece.CharacterNumber] + "__" + ClothesPackName + "__" + FeetPackName + "__"
                + HeadPackName + BrightSky2Content.ModelExtension);
            if (!File.Exists(ModelPath))
            {
                ListMissingModel.Add(ModelPath);
                return 0;
            }

            DressedModel.SavePiece(ModelPath, Piece);
            return 1;
        }

        /// <summary>
        /// A part of the ridepod's chain without motions, its model named by its pack's MODEL line.
        /// </summary>
        private PlayerCharacterPart CreateStillPart(string Name, string PackPath, string ParentFrame)
        {
            PlayerCharacterPart NewPart = new PlayerCharacterPart();
            NewPart.Name = Name;
            NewPart.ParentFrame = ParentFrame;
            NewPart.ModelPath = PackPath + "__" + Path.GetFileNameWithoutExtension(PackPath) + ".mds";
            byte[] ArrayConfig = ReadPackConfig(PackPath);
            if (ArrayConfig != null)
            {
                float Height = 0f;
                float Width = 0f;
                List<string> ListKeyName = new List<string>();
                string ModelName = ReadPartConfig(ArrayConfig, ListKeyName, NewPart.ListMotion, NewPart.ListSoundCue, null, ref Height, ref Width);
                if (ModelName != string.Empty)
                {
                    NewPart.ModelPath = PackPath + "__" + ModelName;
                }
            }

            return NewPart;
        }

        /// <summary>
        /// The info.cfg of a pack of the disc, or null.
        /// </summary>
        private byte[] ReadPackConfig(string PackPath)
        {
            string PackFilePath = Path.Combine(UnpackedFolder, PackPath);
            if (!File.Exists(PackFilePath))
            {
                return null;
            }

            return DarkCloudPack.GetMember(File.ReadAllBytes(PackFilePath), BrightSky2Content.PackInfoName);
        }

        /// <summary>
        /// A pack's info.cfg: its motions (KEY lines, at Bright Sky's 60 ticks a second), their sounds (SE and SELP), its entry objects
        /// (OBJECT_NAME2, when a list is given) and size (BODY_SIZE, when it has one). Returns the name of its model (MODEL).
        /// </summary>
        private string ReadPartConfig(byte[] ArrayConfig, List<string> ListKeyName, List<MonsterMotion> ListMotion, List<ActionSoundCue> ListSoundCue,
            List<ActionEntryObject> ListEntryObject, ref float BodyHeight, ref float BodyWidth)
        {
            string ModelName = string.Empty;
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(ArrayConfig)))
            {
                if (ActiveStatement.Tag == "MODEL")
                {
                    ModelName = ActiveStatement.GetText(0);
                }
                else if (ActiveStatement.Tag == "BODY_SIZE")
                {
                    BodyHeight = ActiveStatement.GetNumber(0);
                    BodyWidth = ActiveStatement.GetNumber(1);
                }
                else if (ActiveStatement.Tag == "KEY")
                {
                    ListKeyName.Add(ActiveStatement.GetText(0));
                    ListMotion.Add(new MonsterMotion(ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2), ActiveStatement.GetNumber(3) * TickRateRatio));
                }
                else if (ActiveStatement.Tag == "OBJECT_NAME2" && ListEntryObject != null)
                {
                    AddEntryObjects(ActiveStatement, ListEntryObject);
                }
                else if (ActiveStatement.Tag == "SE" || ActiveStatement.Tag == "SELP")
                {
                    AddSoundCue(ActiveStatement, ListKeyName, ListMotion, ListSoundCue);
                }
            }

            return ModelName;
        }

        /// <summary>
        /// The English item names (comdatmes1's MES_SYS lines) by message number.
        /// </summary>
        private Dictionary<int, string> ReadItemNames()
        {
            Dictionary<int, string> DicNameByMessage = new Dictionary<int, string>();
            string ItemNameFilePath = Path.Combine(UnpackedFolder, ItemNamePath);
            if (File.Exists(ItemNameFilePath))
            {
                foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(ItemNameFilePath))))
                {
                    if (ActiveStatement.Tag == "MES_SYS" && !DicNameByMessage.ContainsKey(ActiveStatement.GetInteger(0)))
                    {
                        DicNameByMessage.Add(ActiveStatement.GetInteger(0), ActiveStatement.GetText(1));
                    }
                }
            }

            return DicNameByMessage;
        }

        private static bool IsFishingRod(string FileName)
        {
            return FileName == DarkCloud2FishingContent.RodName || FileName == DarkCloud2FishingContent.LureRodName;
        }

        /// <summary>
        /// A party member's weapons (Max's wrenches and guns, Monica's swords and armlets), as weapon files named after their models
        /// (Weapons/Max/wm001.bsw, Weapons/Monica/ws001.bsw...), the
        /// first item of each model only: from their COM line the model, the icon cell and the name of its message; from their weapon block WEP
        /// (WHP, ABS for the first level), WEP_ST (attack, durability), WEP_ST_L (their highest), WEP_ST2 and WEP_ST2_L (the 8 elements), WEP_SPE
        /// (palette = the trail's cell, attack_type = what _GET_SHOT_TYPE reads, model_no = _GET_ACTION_CODE) and WEP_BUILD (the items it builds
        /// up into, kept when they are the member's weapons too, and the monsters to beat before anything is built up into this one). Max's two fishing rods are weapons too: the first five values of their WEP_ST2 are
        /// their fishing abilities, which their points raise.
        /// </summary>
        private string ImportPartyWeapons(DarkCloud2PartyMember Member)
        {
            string ItemTableFilePath = Path.Combine(UnpackedFolder, ItemTablePath);
            string WeaponTableFilePath = Path.Combine(UnpackedFolder, WeaponTablePath);
            if (!File.Exists(ItemTableFilePath) || !File.Exists(WeaponTableFilePath))
            {
                return Member.Name + "'s weapons not imported: " + ItemTablePath + " or " + WeaponTablePath + " is missing.";
            }

            Dictionary<int, GridMapStatement> DicItemByNumber = new Dictionary<int, GridMapStatement>();
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(ItemTableFilePath))))
            {
                if (ActiveStatement.Tag == "COM" && !DicItemByNumber.ContainsKey(ActiveStatement.GetInteger(0)))
                {
                    DicItemByNumber.Add(ActiveStatement.GetInteger(0), ActiveStatement);
                }
            }

            // One weapon to each WEP_BUILD line: WEP (durability), WEP_ST (attack), WEP_ST2 (the 8 element values) and WEP_SPE come before it.
            List<GridMapStatement> ListWeaponSpecial = new List<GridMapStatement>();
            List<GridMapStatement> ListWeaponBase = new List<GridMapStatement>();
            List<GridMapStatement> ListWeaponStatus = new List<GridMapStatement>();
            List<GridMapStatement> ListWeaponLimit = new List<GridMapStatement>();
            List<GridMapStatement> ListWeaponElement = new List<GridMapStatement>();
            List<GridMapStatement> ListWeaponElementLimit = new List<GridMapStatement>();
            List<GridMapStatement> ListWeaponBuild = new List<GridMapStatement>();
            GridMapStatement WeaponSpecial = null;
            GridMapStatement WeaponBase = null;
            GridMapStatement WeaponStatus = null;
            GridMapStatement WeaponLimit = null;
            GridMapStatement WeaponElement = null;
            GridMapStatement WeaponElementLimit = null;
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(WeaponTableFilePath))))
            {
                if (ActiveStatement.Tag == "WEP_SPE")
                {
                    WeaponSpecial = ActiveStatement;
                }
                else if (ActiveStatement.Tag == "WEP")
                {
                    WeaponBase = ActiveStatement;
                }
                else if (ActiveStatement.Tag == "WEP_ST")
                {
                    WeaponStatus = ActiveStatement;
                }
                else if (ActiveStatement.Tag == "WEP_ST_L")
                {
                    WeaponLimit = ActiveStatement;
                }
                else if (ActiveStatement.Tag == "WEP_ST2")
                {
                    WeaponElement = ActiveStatement;
                }
                else if (ActiveStatement.Tag == "WEP_ST2_L")
                {
                    WeaponElementLimit = ActiveStatement;
                }
                else if (ActiveStatement.Tag == "WEP_BUILD")
                {
                    ListWeaponSpecial.Add(WeaponSpecial);
                    ListWeaponBase.Add(WeaponBase);
                    ListWeaponStatus.Add(WeaponStatus);
                    ListWeaponLimit.Add(WeaponLimit);
                    ListWeaponElement.Add(WeaponElement);
                    ListWeaponElementLimit.Add(WeaponElementLimit);
                    ListWeaponBuild.Add(ActiveStatement);
                    WeaponSpecial = null;
                    WeaponBase = null;
                    WeaponStatus = null;
                    WeaponLimit = null;
                    WeaponElement = null;
                    WeaponElementLimit = null;
                }
            }

            Dictionary<int, string> DicNameByMessage = ReadItemNames();
            DicActionCodeByItem.Clear();

            // The items are taken in the order of their numbers, so the first item of a model names its file.
            List<int> ListItem = new List<int>(DicItemByNumber.Keys);
            ListItem.Sort();
            Dictionary<int, string> DicFileNameByItem = new Dictionary<int, string>();
            foreach (int ActiveItem in ListItem)
            {
                GridMapStatement ItemStatement = DicItemByNumber[ActiveItem];
                int ItemType = ItemStatement.GetInteger(1);
                string FileName = ItemStatement.GetText(9);
                bool IsMainWeapon = ItemType == Member.MainWeaponType && (FileName.StartsWith(Member.MainWeaponModelStart) || IsFishingRod(FileName));
                bool IsSubWeapon = ItemType == Member.SubWeaponType && FileName.StartsWith(Member.SubWeaponModelStart);
                if ((IsMainWeapon || IsSubWeapon) && (ActiveItem == BrightSky2Content.CircusWrenchItem || !DicFileNameByItem.ContainsValue(FileName)))
                {
                    DicFileNameByItem.Add(ActiveItem, FileName);
                }
            }

            int MainWeaponCount = 0;
            int SubWeaponCount = 0;

            // The scenes put whatever weapon is held in the hand of their own model of the character.
            string[] ArrayWeaponPackPath = new string[DicFileNameByItem.Count];
            int PackIndex = 0;
            foreach (string FileName in DicFileNameByItem.Values)
            {
                ArrayWeaponPackPath[PackIndex] = PartyWeaponFolder + FileName + BrightSky2Content.CharacterPackExtension;
                ++PackIndex;
            }

            CopyPackConfigs(ArrayWeaponPackPath);
            List<string> ListMissingModel = new List<string>();
            foreach (int ActiveItem in ListItem)
            {
                string FileName;
                if (!DicFileNameByItem.TryGetValue(ActiveItem, out FileName))
                {
                    continue;
                }

                GridMapStatement ItemStatement = DicItemByNumber[ActiveItem];
                Weapon NewWeapon = new Weapon();
                NewWeapon.Name = FileName;
                string ItemName;
                if (DicNameByMessage.TryGetValue(ItemStatement.GetInteger(8), out ItemName))
                {
                    NewWeapon.Name = ItemName;
                }

                NewWeapon.ModelPath = PartyWeaponFolder + FileName + ".chr__" + FileName + ".mds";
                if (!File.Exists(Path.Combine(GltfFolder, NewWeapon.ModelPath + BrightSky2Content.ModelExtension)))
                {
                    ListMissingModel.Add(FileName);
                }

                NewWeapon.IconIndex = ItemStatement.GetInteger(7);
                int ListNumber = ItemStatement.GetInteger(2);
                if (ListNumber >= 0 && ListNumber < ListWeaponSpecial.Count && ListWeaponSpecial[ListNumber] != null)
                {
                    GridMapStatement SpecialStatement = ListWeaponSpecial[ListNumber];
                    NewWeapon.TrailPalette = SpecialStatement.GetInteger(1);
                    NewWeapon.SynthPoints = (int)SpecialStatement.GetNumber(0);
                    NewWeapon.SynthPointsPerLevel = SpecialStatement.GetInteger(3);
                    NewWeapon.ListEffectName = DarkCloud2WeaponPowers.GetNames(SpecialStatement.GetInteger(4));
                    if (SpecialStatement.ListArgument.Count >= 6)
                    {
                        NewWeapon.ShotType = SpecialStatement.GetInteger(5);
                        NewWeapon.LaserLook = GetLaserLook(NewWeapon.ShotType, ActiveItem);
                    }

                    if (SpecialStatement.ListArgument.Count >= 7)
                    {
                        NewWeapon.ActionCode = SpecialStatement.GetInteger(6);
                        if (ItemStatement.GetInteger(1) == Member.MainWeaponType)
                        {
                            DicActionCodeByItem[ActiveItem] = NewWeapon.ActionCode;
                        }
                    }
                }

                if (ListNumber >= 0 && ListNumber < ListWeaponBase.Count && ListWeaponBase[ListNumber] != null)
                {
                    NewWeapon.WHP = ListWeaponBase[ListNumber].GetInteger(0);
                    NewWeapon.AbsBase = ListWeaponBase[ListNumber].GetInteger(1);
                }

                if (ListNumber >= 0 && ListNumber < ListWeaponStatus.Count && ListWeaponStatus[ListNumber] != null)
                {
                    NewWeapon.Attack = ListWeaponStatus[ListNumber].GetInteger(0);
                    NewWeapon.Endurance = ListWeaponStatus[ListNumber].GetInteger(1);
                }

                if (ListNumber >= 0 && ListNumber < ListWeaponLimit.Count && ListWeaponLimit[ListNumber] != null)
                {
                    NewWeapon.AttackMaximum = ListWeaponLimit[ListNumber].GetInteger(0);
                    NewWeapon.EnduranceMaximum = ListWeaponLimit[ListNumber].GetInteger(1);
                }

                if (ListNumber >= 0 && ListNumber < ListWeaponElementLimit.Count && ListWeaponElementLimit[ListNumber] != null)
                {
                    for (int E = 0; E < ActionHit.ElementCount; ++E)
                    {
                        NewWeapon.ArrayElementMaximum[E] = ListWeaponElementLimit[ListNumber].GetInteger(E);
                    }
                }

                if (ListNumber >= 0 && ListNumber < ListWeaponBuild.Count)
                {
                    for (int B = 0; B < BuildUpCount; ++B)
                    {
                        string BuildUpFileName;
                        if (DicFileNameByItem.TryGetValue(ListWeaponBuild[ListNumber].GetInteger(B), out BuildUpFileName))
                        {
                            NewWeapon.ListBuildUpWeaponPath.Add(Member.Name + "/" + BuildUpFileName);
                        }
                    }

                    for (int B = 0; B < Weapon.BuildUpMonsterCount; ++B)
                    {
                        NewWeapon.ArrayBuildUpMonster[B] = ListWeaponBuild[ListNumber].GetInteger(BuildUpCount + B);
                    }
                }

                if (ListNumber >= 0 && ListNumber < ListWeaponElement.Count && ListWeaponElement[ListNumber] != null)
                {
                    for (int E = 0; E < ActionHit.ElementCount; ++E)
                    {
                        NewWeapon.ArrayElement[E] = ListWeaponElement[ListNumber].GetInteger(E);
                    }

                    if (IsFishingRod(FileName))
                    {
                        for (int A = 0; A < WeaponAttributes.ElementCount; ++A)
                        {
                            NewWeapon.Attributes.SetValue(A, NewWeapon.ArrayElement[A]);
                        }
                    }
                }

                string WeaponFileName = FileName;
                if (ActiveItem == BrightSky2Content.CircusWrenchItem)
                {
                    WeaponFileName = BrightSky2Content.CircusWrenchFileName;
                }

                SaveWeapon(NewWeapon, BrightSky2Content.WeaponsPath + Member.Name + "/" + WeaponFileName + Weapon.FileExtension);
                if (ItemStatement.GetInteger(1) == Member.MainWeaponType)
                {
                    ++MainWeaponCount;
                }
                else
                {
                    ++SubWeaponCount;
                }
            }

            string Report = "Wrote " + MainWeaponCount + " melee and " + SubWeaponCount + " second weapons of " + Member.Name + " into " + BrightSky2Content.WeaponsPath
                + Member.Name + ".";
            if (ListMissingModel.Count > 0)
            {
                Report += " Models not in the glTF export: " + string.Join(", ", ListMissingModel) + ".";
            }

            return Report;
        }

        /// <summary>
        /// Each row of base_monster_define whose pack (dungeon/monster/model.chr) and script (dungeon/monster/script.stb) are on the disc, as
        /// Monsters/number.bsm: from the row its name, life, attack, defence, rewards, guard and escape rates, stagger, rage, element resistances
        /// and damage rates; from the pack's model.cfg its model (MODEL), size (BODY_SIZE), entry objects (OBJECT_NAME2) and motions (KEY, at
        /// Bright Sky's 60 ticks a second); the hits its script names. The script is copied to Data.
        /// </summary>
        private string ImportMonsters(byte[] ArrayExecutable, List<ActionHit> ListDamageHit)
        {
            int MonsterCount = 0;
            int MissingCount = 0;

            for (int R = 0; R < MonsterTableRowCount; ++R)
            {
                int Offset = MonsterTableOffset + R * MonsterRowSize;
                if (Offset + MonsterRowSize > ArrayExecutable.Length)
                {
                    break;
                }

                string Name = ReadText(ArrayExecutable, Offset + 0x04, 32);
                if (Name == string.Empty)
                {
                    break;
                }

                string ModelName = ReadText(ArrayExecutable, Offset + 0x24, 16);
                string ScriptName = ReadText(ArrayExecutable, Offset + 0x34, 16);
                string PackPath = MonsterFolder + ModelName + ".chr";
                string ScriptPath = MonsterFolder + ScriptName + ".stb";
                string PackFilePath = Path.Combine(UnpackedFolder, PackPath);
                string ScriptFilePath = Path.Combine(UnpackedFolder, ScriptPath);
                if (ModelName == string.Empty || !File.Exists(PackFilePath) || !File.Exists(ScriptFilePath))
                {
                    ++MissingCount;
                    continue;
                }

                // CMonsterMan::LoadReferMonsterFile loads the pack with the settings of model.cfg.
                byte[] ArrayConfig = DarkCloudPack.GetMember(File.ReadAllBytes(PackFilePath), ModelName + ".cfg");
                if (ArrayConfig == null)
                {
                    ++MissingCount;
                    continue;
                }

                Monster NewMonster = new Monster();
                NewMonster.Number = BitConverter.ToInt16(ArrayExecutable, Offset);
                NewMonster.Name = Name;
                NewMonster.MaximumHP = BitConverter.ToInt32(ArrayExecutable, Offset + 0x50);
                NewMonster.Abs = BitConverter.ToUInt16(ArrayExecutable, Offset + 0x56);
                NewMonster.Money = BitConverter.ToUInt16(ArrayExecutable, Offset + 0x58);
                NewMonster.RageHits = BitConverter.ToUInt16(ArrayExecutable, Offset + 0x60);
                NewMonster.GuardRate = (sbyte)ArrayExecutable[Offset + 0x62];
                NewMonster.EscapeRate = (sbyte)ArrayExecutable[Offset + 0x63];
                NewMonster.MurderousEscapeRate = (sbyte)ArrayExecutable[Offset + 0x64];
                NewMonster.Attack = BitConverter.ToUInt16(ArrayExecutable, Offset + 0x66);
                NewMonster.Hardness = (int)BitConverter.ToSingle(ArrayExecutable, Offset + 0x5C);
                NewMonster.Defense = ArrayExecutable[Offset + 0x68];
                NewMonster.StaggerLimit = (sbyte)ArrayExecutable[Offset + 0x69];
                NewMonster.IsBoss = ArrayExecutable[Offset + 0x6A] != 0;
                NewMonster.SwordEffectCount = ArrayExecutable[Offset + 0x6B];
                NewMonster.Grade = BitConverter.ToInt16(ArrayExecutable, Offset + 0x02);
                for (int E = 0; E < ActionHit.ElementCount; ++E)
                {
                    NewMonster.ArrayElementResist[E] = BitConverter.ToInt16(ArrayExecutable, Offset + 0x6C + E * 2);
                }

                for (int K = 0; K < Monster.AttackKindRateCount; ++K)
                {
                    NewMonster.ArrayAttackKindRate[K] = BitConverter.ToInt16(ArrayExecutable, Offset + 0x7C + K * 2);
                }

                NewMonster.ReactionFlags = BitConverter.ToInt32(ArrayExecutable, Offset + 0x94);
                NewMonster.CannotBeLifted = (BitConverter.ToUInt32(ArrayExecutable, Offset + 0x98) & LiftForbiddenFlag) != 0;
                for (int D = 0; D < Monster.DropItemCount; ++D)
                {
                    NewMonster.ArrayDropItem[D] = BitConverter.ToInt16(ArrayExecutable, Offset + MonsterDropItemOffset + D * 2);
                }

                NewMonster.ConditionResists = BitConverter.ToInt32(ArrayExecutable, Offset + MonsterResistOffset);
                NewMonster.StatusChance = BitConverter.ToInt16(ArrayExecutable, Offset + MonsterStatusChanceOffset);
                NewMonster.LifeShareRate = BitConverter.ToInt16(ArrayExecutable, Offset + MonsterLifeShareOffset);
                NewMonster.BadgeNumber = (sbyte)ArrayExecutable[Offset + MonsterBadgeOffset];
                NewMonster.GiftType = BitConverter.ToInt16(ArrayExecutable, Offset + MonsterGiftTypeOffset);
                NewMonster.BookArea = (sbyte)ArrayExecutable[Offset + MonsterAreaOffset];
                NewMonster.BookNumber = BitConverter.ToInt16(ArrayExecutable, Offset + MonsterBookOffset);
                NewMonster.ShadowModelName = GetShadowModelName(ArrayConfig);

                int SoundNumber = BitConverter.ToInt32(ArrayExecutable, Offset + MonsterSoundOffset);
                string SoundBankPath = MonsterSoundFolder + "EN_" + SoundNumber.ToString("000") + ".snd";
                if (SoundNumber > 0 && File.Exists(Path.Combine(UnpackedFolder, SoundBankPath)))
                {
                    NewMonster.SoundBank = Path.GetFileNameWithoutExtension(SoundBankPath);
                    if (!ListSoundBankPath.Contains(SoundBankPath))
                    {
                        ListSoundBankPath.Add(SoundBankPath);
                    }
                }

                string MeshName = ModelName + ".mds";
                NewMonster.BodyHeight = Monster.DefaultBodyHeight;
                foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(ArrayConfig)))
                {
                    if (ActiveStatement.Tag == "MODEL")
                    {
                        MeshName = ActiveStatement.GetText(0);
                    }
                    else if (ActiveStatement.Tag == "BODY_SIZE")
                    {
                        NewMonster.BodyHeight = ActiveStatement.GetNumber(0);
                        NewMonster.BodyWidth = ActiveStatement.GetNumber(1);
                    }
                    else if (ActiveStatement.Tag == "OBJECT_NAME2")
                    {
                        AddEntryObjects(ActiveStatement, NewMonster.ListEntryObject);
                    }
                    else if (ActiveStatement.Tag == "KEY")
                    {
                        NewMonster.ListMotionName.Add(ActiveStatement.GetText(0));
                        NewMonster.ListMotion.Add(new MonsterMotion(ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2),
                            ActiveStatement.GetNumber(3) * TickRateRatio));
                    }
                    else if (ActiveStatement.Tag == "SE" || ActiveStatement.Tag == "SELP")
                    {
                        AddSoundCue(ActiveStatement, NewMonster.ListMotionName, NewMonster.ListMotion, NewMonster.ListSoundCue);
                    }
                }

                NewMonster.ModelPath = PackPath + "__" + MeshName;
                byte[] ArrayScript = File.ReadAllBytes(ScriptFilePath);
                CopyFile(ScriptFilePath, BrightSky2Content.DataPath + ScriptPath);
                NewMonster.ScriptPath = ScriptPath;
                AddNamedHits(ListDamageHit, ArrayScript, NewMonster.ListHit);
                AddEffects(GetScriptTexts(ArrayScript), NewMonster.ListEffect, NewMonster.ListHit, ListDamageHit);
                if (Array.IndexOf(ArrayRocketScript, ScriptName) >= 0)
                {
                    NewMonster.ListHit.Add(FindHit(ListDamageHit, ActionMonster.RocketHitName));
                }

                SaveMonster(NewMonster, BrightSky2Content.GetMonsterPath(NewMonster.Number));
                ++MonsterCount;
            }

            return "Wrote " + MonsterCount + " monsters into " + BrightSky2Content.MonstersPath + " (" + MissingCount + " rows of the monster table have no pack "
                + "or script on the disc), with " + DicEffectByRow.Count + " effects their scripts and the party start.";
        }

        /// <summary>
        /// Monica's monster forms (USER_CHARA_MONSTER), one for each row of mos_henge_param, as Characters/Monster/000.bsc: the monster's pack
        /// and model.cfg (SetupMainUnit loads dungeon/monster/model.chr with the cfg of its name), its EN_ sound bank, the form's action script
        /// (dungeon/act_script/script.stb) with its hits and effects, the row's effects (MonsterEffectRead), the row's defence and move type
        /// ACTION_MOVE_MONSTER. Its weapon (Weapons/Monster/000.bsw) holds the row's attack: RefreshParamater puts the form's attack in the
        /// first weapon slot.
        /// </summary>
        private string ImportMonsterForms(byte[] ArrayExecutable, List<ActionHit> ListDamageHit)
        {
            int FormCount = 0;
            List<string> ListMissingForm = new List<string>();
            for (int R = 0; R < HengeTableRowCount; ++R)
            {
                int Offset = HengeTableOffset + R * HengeRowSize;
                int MonsterNumber = BitConverter.ToInt16(ArrayExecutable, Offset);
                int Attack = BitConverter.ToInt16(ArrayExecutable, Offset + 2);
                int Defence = BitConverter.ToInt16(ArrayExecutable, Offset + 4);
                string ScriptName = ReadPointedText(ArrayExecutable, BitConverter.ToInt32(ArrayExecutable, Offset + 8));
                int MonsterOffset = FindMonsterRow(ArrayExecutable, MonsterNumber);
                if (MonsterOffset < 0)
                {
                    ListMissingForm.Add(MonsterNumber.ToString());
                    continue;
                }

                string ModelName = ReadText(ArrayExecutable, MonsterOffset + 0x24, 16);
                string PackPath = MonsterFolder + ModelName + ".chr";
                string ScriptPath = MonsterFormScriptFolder + ScriptName + ".stb";
                string PackFilePath = Path.Combine(UnpackedFolder, PackPath);
                string ScriptFilePath = Path.Combine(UnpackedFolder, ScriptPath);
                if (ModelName == string.Empty || ScriptName == string.Empty || !File.Exists(PackFilePath) || !File.Exists(ScriptFilePath))
                {
                    ListMissingForm.Add(MonsterNumber.ToString());
                    continue;
                }

                byte[] ArrayConfig = DarkCloudPack.GetMember(File.ReadAllBytes(PackFilePath), ModelName + ".cfg");
                if (ArrayConfig == null)
                {
                    ListMissingForm.Add(MonsterNumber.ToString());
                    continue;
                }

                PlayerCharacter NewCharacter = new PlayerCharacter();
                List<string> ListKeyName = new List<string>();
                string MeshName = ModelName + ".mds";
                float BodyHeight = Monster.DefaultBodyHeight;
                float BodyWidth = 0f;
                foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(ArrayConfig)))
                {
                    if (ActiveStatement.Tag == "MODEL")
                    {
                        MeshName = ActiveStatement.GetText(0);
                    }
                    else if (ActiveStatement.Tag == "BODY_SIZE")
                    {
                        BodyHeight = ActiveStatement.GetNumber(0);
                        BodyWidth = ActiveStatement.GetNumber(1);
                    }
                    else if (ActiveStatement.Tag == "KEY")
                    {
                        ListKeyName.Add(ActiveStatement.GetText(0));
                        NewCharacter.ListMotion.Add(new MonsterMotion(ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2),
                            ActiveStatement.GetNumber(3) * TickRateRatio));
                    }
                    else if (ActiveStatement.Tag == "OBJECT_NAME2")
                    {
                        AddEntryObjects(ActiveStatement, NewCharacter.ListEntryObject);
                    }
                    else if (ActiveStatement.Tag == "SE" || ActiveStatement.Tag == "SELP")
                    {
                        AddSoundCue(ActiveStatement, ListKeyName, NewCharacter.ListMotion, NewCharacter.ListSoundCue);
                    }
                }

                string FormPath = BrightSky2Content.GetMonsterFormPath(MonsterNumber);
                NewCharacter.ShadowModelName = GetShadowModelName(ArrayConfig);
                NewCharacter.ShadowDrop = ShadowPlaneDrop;
                NewCharacter.Name = ReadText(ArrayExecutable, MonsterOffset + 0x04, 32);
                NewCharacter.Number = MonsterFormNumber;
                NewCharacter.PartName = "body";
                NewCharacter.ModelPath = PackPath + "__" + MeshName;
                NewCharacter.Height = BodyHeight;
                NewCharacter.BodyWidth = BodyWidth;
                NewCharacter.MaximumHP = 0;
                NewCharacter.Defense = Defence;
                NewCharacter.MaximumWater = 0f;
                NewCharacter.RunSpeed = DefaultMoveSpeed * TickRateRatio;
                NewCharacter.HasEyeCamera = false;
                NewCharacter.MoveType = MonsterFormMoveType;
                NewCharacter.ListMotionName = ListKeyName;
                NewCharacter.StartingWeaponPath = FormPath;
                NewCharacter.StartingSubWeaponPath = string.Empty;
                NewCharacter.MainWeaponFrame = string.Empty;
                NewCharacter.SubWeaponFrame = string.Empty;

                int SoundNumber = BitConverter.ToInt32(ArrayExecutable, MonsterOffset + MonsterSoundOffset);
                string SoundBankPath = MonsterSoundFolder + "EN_" + SoundNumber.ToString("000") + ".snd";
                if (SoundNumber > 0 && File.Exists(Path.Combine(UnpackedFolder, SoundBankPath)))
                {
                    NewCharacter.SoundBank = Path.GetFileNameWithoutExtension(SoundBankPath);
                    if (!ListSoundBankPath.Contains(SoundBankPath))
                    {
                        ListSoundBankPath.Add(SoundBankPath);
                    }
                }

                byte[] ArrayScript = File.ReadAllBytes(ScriptFilePath);
                CopyFile(ScriptFilePath, BrightSky2Content.DataPath + ScriptPath);
                NewCharacter.ActionScriptPath = ScriptPath;
                AddNamedHits(ListDamageHit, ArrayScript, NewCharacter.ListHit);
                AddEffects(GetScriptTexts(ArrayScript), NewCharacter.ListEffect, NewCharacter.ListHit, ListDamageHit);
                Dictionary<string, bool> DicFormEffectName = new Dictionary<string, bool>();
                for (int E = 0; E < HengeEffectCount; ++E)
                {
                    string EffectName = ReadPointedText(ArrayExecutable, BitConverter.ToInt32(ArrayExecutable, Offset + 12 + E * 4));
                    if (EffectName != string.Empty)
                    {
                        DicFormEffectName[EffectName] = true;
                    }
                }

                AddEffects(DicFormEffectName, NewCharacter.ListEffect, NewCharacter.ListHit, ListDamageHit);

                List<string> ListMissingMotion = new List<string>();
                NewCharacter.IdleMotion = FindMotion(ListKeyName, "立ち", ListMissingMotion);
                NewCharacter.RunMotion = FindMotion(ListKeyName, "走り", ListMissingMotion);
                NewCharacter.HurtMotion = FindMotion(ListKeyName, "ダメージ", ListMissingMotion);
                NewCharacter.DownMotion = FindMotion(ListKeyName, "吹っ飛び", ListMissingMotion);
                NewCharacter.DeathMotion = FindMotion(ListKeyName, "死に", ListMissingMotion);
                NewCharacter.LockedStanceMotion = NewCharacter.IdleMotion;
                NewCharacter.DrinkMotion = NewCharacter.IdleMotion;
                NewCharacter.JumpRiseMotion = NewCharacter.IdleMotion;
                NewCharacter.JumpHangMotion = NewCharacter.IdleMotion;
                NewCharacter.JumpFallMotion = NewCharacter.IdleMotion;
                NewCharacter.JumpLandMotion = NewCharacter.IdleMotion;
                SetKeyRange(NewCharacter, PlayerCharacter.NoMotion, PlayerCharacter.NoMotion, NewCharacter.DeathMotion);

                SaveCharacter(NewCharacter, BrightSky2Content.CharactersPath + FormPath + PlayerCharacter.FileExtension);

                Weapon FormWeapon = new Weapon();
                FormWeapon.Name = NewCharacter.Name;
                FormWeapon.Attack = Attack;
                FormWeapon.Endurance = Attack;
                SaveWeapon(FormWeapon, BrightSky2Content.WeaponsPath + FormPath + Weapon.FileExtension);
                ++FormCount;
            }

            string Report = "Wrote " + FormCount + " monster forms of Monica into " + BrightSky2Content.CharactersPath + BrightSky2Content.MonsterFormFolder
                + " with their attack in " + BrightSky2Content.WeaponsPath + BrightSky2Content.MonsterFormFolder + ".";
            if (ListMissingForm.Count > 0)
            {
                Report += " Forms without a monster row, pack or script: " + string.Join(", ", ListMissingForm) + ".";
            }

            return Report;
        }

        /// <summary>
        /// The offset of the base monster table's row of that monster number, or -1.
        /// </summary>
        private static int FindMonsterRow(byte[] ArrayExecutable, int MonsterNumber)
        {
            for (int R = 0; R < MonsterTableRowCount; ++R)
            {
                int Offset = MonsterTableOffset + R * MonsterRowSize;
                if (Offset + MonsterRowSize > ArrayExecutable.Length)
                {
                    break;
                }

                if (BitConverter.ToInt16(ArrayExecutable, Offset) == MonsterNumber)
                {
                    return Offset;
                }
            }

            return -1;
        }

        /// <summary>
        /// The Shift-JIS text an address of the executable points at, empty for a null pointer.
        /// </summary>
        private string ReadPointedText(byte[] ArrayExecutable, int Address)
        {
            int Offset = Address - ExecutableAddressShift;
            if (Address == 0 || Offset < 0 || Offset >= ArrayExecutable.Length)
            {
                return string.Empty;
            }

            int End = Offset;
            while (End < ArrayExecutable.Length && ArrayExecutable[End] != 0)
            {
                ++End;
            }

            return ShiftJis.GetString(ArrayExecutable, Offset, End - Offset);
        }

        /// <summary>
        /// Every row of eff_spt_base_def: the name effects are started by, the type, the model or picture file and the script file.
        /// </summary>
        private void ReadEffectTable(byte[] ArrayExecutable)
        {
            for (int R = 0; R < EffectTableRowCount; ++R)
            {
                int Offset = EffectTableOffset + R * EffectRowSize;
                if (Offset + EffectRowSize > ArrayExecutable.Length)
                {
                    break;
                }

                string Name = ReadText(ArrayExecutable, Offset, 32);
                if (Name == string.Empty)
                {
                    break;
                }

                ListEffectName.Add(Name);
                ListEffectType.Add(BitConverter.ToInt32(ArrayExecutable, Offset + 0x20));
                ListEffectFile.Add(ReadText(ArrayExecutable, Offset + 0x24, 32));
                ListEffectScript.Add(ReadText(ArrayExecutable, Offset + 0x44, 32));
            }
        }

        /// <summary>
        /// The effects of the table named among a script's strings (_LOAD_EFFECT_SCRIPT, _ESM_CREATE, _ES_CREATE), then the ones their own scripts
        /// start, each with the attacks its script names (_COLPRIM_CREATE). An effect drawn with pictures gets the folder its texture block's
        /// pictures are saved in: Textures/system for the system block's pictures (CEffectScriptMan::BuildBase finds them loaded already),
        /// Textures/eff_script/file for its own file.
        /// </summary>
        private void AddEffects(Dictionary<string, bool> DicScriptText, List<MonsterEffect> ListEffect, List<ActionHit> ListHit, List<ActionHit> ListDamageHit)
        {
            for (int R = 0; R < ListEffectName.Count; ++R)
            {
                if (FindEffect(ListEffect, ListEffectName[R]) != null || !DicScriptText.ContainsKey(ListEffectName[R]))
                {
                    continue;
                }

                MonsterEffect ActiveEffect;
                if (!DicEffectByRow.TryGetValue(R, out ActiveEffect))
                {
                    string ScriptPath = EffectFolder + ListEffectScript[R] + ".stb";
                    string ScriptFilePath = Path.Combine(UnpackedFolder, ScriptPath);
                    if (!File.Exists(ScriptFilePath))
                    {
                        continue;
                    }

                    ActiveEffect = new MonsterEffect();
                    ActiveEffect.Name = ListEffectName[R];
                    ActiveEffect.ScriptPath = ScriptPath;
                    CopyFile(ScriptFilePath, BrightSky2Content.DataPath + ScriptPath);
                    if (ListEffectType[R] == EffectTypeModel)
                    {
                        ReadEffectModel(EffectFolder + ListEffectFile[R] + ".chr", ActiveEffect);
                    }
                    else if (Array.IndexOf(ArraySystemTextureName, ListEffectFile[R]) >= 0)
                    {
                        ActiveEffect.TextureFolder = BrightSky2Content.SystemTextureFolder;
                    }
                    else
                    {
                        ActiveEffect.TextureFolder = BrightSky2Content.EffectTextureFolder + ListEffectFile[R];
                        if (!ListEffectTextureFile.Contains(ListEffectFile[R]))
                        {
                            ListEffectTextureFile.Add(ListEffectFile[R]);
                        }
                    }

                    DicEffectByRow.Add(R, ActiveEffect);
                    DicEffectScriptByRow.Add(R, File.ReadAllBytes(ScriptFilePath));
                }

                ListEffect.Add(ActiveEffect);
                AddNamedHits(ListDamageHit, DicEffectScriptByRow[R], ListHit);
                AddEffects(GetScriptTexts(DicEffectScriptByRow[R]), ListEffect, ListHit, ListDamageHit);
            }
        }

        private static MonsterEffect FindEffect(List<MonsterEffect> ListEffect, string EffectName)
        {
            foreach (MonsterEffect ActiveEffect in ListEffect)
            {
                if (ActiveEffect.Name == EffectName)
                {
                    return ActiveEffect;
                }
            }

            return null;
        }

        /// <summary>
        /// An SE or SELP line of a pack's info.cfg (_SE, _SELP) as a sound cue: a key frame given as a ratio up to 1 is that share of the named
        /// motion's key range (GetWaitToFrame), a larger one is the frame itself; a cue whose frame comes to 0 or less is left out, as the game
        /// refuses it. A loop's last value is the ticks it is kept after it was last asked for.
        /// </summary>
        private static void AddSoundCue(GridMapStatement ActiveStatement, List<string> ListKeyName, List<MonsterMotion> ListMotion, List<ActionSoundCue> ListSoundCue)
        {
            bool IsLoop = ActiveStatement.Tag == "SELP";
            if ((!IsLoop && ActiveStatement.ListArgument.Count != 4) || (IsLoop && ActiveStatement.ListArgument.Count != 6))
            {
                return;
            }

            string MotionName = ActiveStatement.GetText(0);
            ActionSoundCue.SoundKinds Kind = (ActionSoundCue.SoundKinds)ActiveStatement.GetInteger(1);
            int SoundNumber = ActiveStatement.GetInteger(2);
            float Frame = GetCueFrame(ListKeyName, ListMotion, MotionName, ActiveStatement.GetNumber(3));
            if (Frame <= 0f)
            {
                return;
            }

            if (!IsLoop)
            {
                ListSoundCue.Add(new ActionSoundCue(MotionName, Kind, SoundNumber, Frame, 0f, 0));
                return;
            }

            float EndFrame = GetCueFrame(ListKeyName, ListMotion, MotionName, ActiveStatement.GetNumber(4));
            if (EndFrame > 0f)
            {
                ListSoundCue.Add(new ActionSoundCue(MotionName, Kind, SoundNumber, Frame, EndFrame, ActiveStatement.GetInteger(5)));
            }
        }

        private static float GetCueFrame(List<string> ListKeyName, List<MonsterMotion> ListMotion, string MotionName, float Value)
        {
            if (Value > 1f)
            {
                return Value;
            }

            int Motion = ListKeyName.IndexOf(MotionName);
            if (Motion < 0 || Motion >= ListMotion.Count)
            {
                return 0f;
            }

            return ListMotion[Motion].Start + Value * (ListMotion[Motion].End - ListMotion[Motion].Start);
        }

        /// <summary>
        /// The pictures of the system texture block (Textures/system) and of the picture files of the effects that were imported
        /// (Textures/eff_script/file), one PNG to each picture.
        /// </summary>
        private string ImportEffectTextures()
        {
            int PictureCount = 0;
            string SystemPackPath = Path.Combine(UnpackedFolder, SystemTexturePackPath);
            if (File.Exists(SystemPackPath))
            {
                byte[] ArraySystemPack = File.ReadAllBytes(SystemPackPath);
                PictureCount += SavePictures(DarkCloudPack.GetMember(ArraySystemPack, SystemTextureMemberName), BrightSky2Content.SystemTextureFolder);
                PictureCount += SavePictures(DarkCloudPack.GetMember(ArraySystemPack, LaserPictureMemberName), BrightSky2Content.SystemTextureFolder);
            }

            string GrenadePackFilePath = Path.Combine(UnpackedFolder, GrenadePackPath);
            if (File.Exists(GrenadePackFilePath))
            {
                byte[] ArrayGrenadeBank = DarkCloudPack.GetMember(File.ReadAllBytes(GrenadePackFilePath), GrenadePictureMemberName);
                PictureCount += SavePictures(ArrayGrenadeBank, BrightSky2Content.GrenadeTrailTextureFolder);
            }

            string FireBankPath = Path.Combine(UnpackedFolder, BrightSky2Content.FireEffectPath + ".img");
            if (File.Exists(FireBankPath))
            {
                byte[] ArrayFireBank = File.ReadAllBytes(FireBankPath);
                PictureCount += SavePictures(ArrayFireBank, BrightSky2Content.FireEffectPath);
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.FireEffectPath + BrightSky2Content.TextureAnimationEnd,
                    ShiftJis.GetBytes(ReadTextureAnimationText(ArrayFireBank)));
            }

            List<string> ListMissingFile = new List<string>();
            foreach (string TextureFile in ListEffectTextureFile)
            {
                string BankPath = Path.Combine(UnpackedFolder, EffectFolder + TextureFile + ".img");
                if (!File.Exists(BankPath))
                {
                    ListMissingFile.Add(TextureFile);
                    continue;
                }

                PictureCount += SavePictures(File.ReadAllBytes(BankPath), BrightSky2Content.EffectTextureFolder + TextureFile);
            }

            string Report = "Saved " + PictureCount + " effect pictures into " + BrightSky2Content.TexturesPath + ".";
            if (ListMissingFile.Count > 0)
            {
                Report += " Picture files not found: " + string.Join(", ", ListMissingFile) + ".";
            }

            return Report;
        }

        /// <summary>
        /// The HUD's and the message windows' pictures (Textures/interface), every floor's mini map tiles (Textures/minimap/<floor>) and the
        /// menus' pictures, scripts and texts (Textures/menu, Data/menu): the item menu's, the partner menu's and the quick change's strip.
        /// </summary>
        private string ImportInterfacePictures()
        {
            int PictureCount = 0;
            string InterfacePackFilePath = Path.Combine(UnpackedFolder, InterfacePackPath);
            if (File.Exists(InterfacePackFilePath))
            {
                byte[] ArrayFrameBank = DarkCloudPack.GetMember(File.ReadAllBytes(InterfacePackFilePath), InterfacePictureMemberName);
                PictureCount += SavePictures(ArrayFrameBank, BrightSky2Content.InterfaceTextureFolder);
            }

            string IconBankFilePath = Path.Combine(UnpackedFolder, ItemIconBankPath);
            if (File.Exists(IconBankFilePath))
            {
                PictureCount += SavePictures(File.ReadAllBytes(IconBankFilePath), BrightSky2Content.InterfaceTextureFolder);
            }

            // The pickups' picture of each dungeon (keyetc) and the item table with its English names, for the pickups' messages.
            string PickupBankFolder = Path.Combine(UnpackedFolder, BrightSky2Content.PickupBankFolder);
            if (Directory.Exists(PickupBankFolder))
            {
                foreach (string PickupBankPath in Directory.GetFiles(PickupBankFolder, "d0*etc.img"))
                {
                    PictureCount += SavePictures(File.ReadAllBytes(PickupBankPath),
                        BrightSky2Content.PickupTextureFolder + Path.GetFileNameWithoutExtension(PickupBankPath));
                }
            }

            string ItemTableFilePath = Path.Combine(UnpackedFolder, ItemTablePath);
            string ItemNameFilePath = Path.Combine(UnpackedFolder, ItemNamePath);
            if (File.Exists(ItemTableFilePath) && File.Exists(ItemNameFilePath))
            {
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + DarkCloud2ItemFiles.ItemTableFile, File.ReadAllBytes(ItemTableFilePath));
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + DarkCloud2ItemFiles.ItemNameFile, File.ReadAllBytes(ItemNameFilePath));
            }

            string ItemUseTableFilePath = Path.Combine(UnpackedFolder, ItemUseTablePath);
            if (File.Exists(ItemUseTableFilePath))
            {
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + DarkCloud2ItemFiles.ItemUseFile, File.ReadAllBytes(ItemUseTableFilePath));
            }

            WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + DarkCloud2ItemFiles.AttachmentFile,
                DarkCloud2WeaponPowers.ConvertAttachmentTable(Path.Combine(UnpackedFolder, AttachmentTablePath)));
            DarkCloud2WeaponPowers WeaponPowers = new DarkCloud2WeaponPowers();
            WeaponPowers.Save(Files);

            string TownspeopleFilePath = Path.Combine(UnpackedFolder, DarkCloud2Townspeople.FileName);
            if (File.Exists(TownspeopleFilePath))
            {
                WriteFile(BrightSky2Content.DataPath + DarkCloud2Townspeople.FileName, File.ReadAllBytes(TownspeopleFilePath));
                CopyFile(Path.Combine(UnpackedFolder, MapPeopleTable.PeopleFileName), BrightSky2Content.DataPath + MapPeopleTable.PeopleFileName);
                CopyFile(Path.Combine(UnpackedFolder, MapPeopleTable.PlaceFileName), BrightSky2Content.DataPath + MapPeopleTable.PlaceFileName);
            }

            string DungeonMessageFilePath = Path.Combine(UnpackedFolder, BrightSky2Content.DungeonMessagePath);
            if (File.Exists(DungeonMessageFilePath))
            {
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.DungeonMessagePath, File.ReadAllBytes(DungeonMessageFilePath));
            }

            string EventMessageFilePath = Path.Combine(UnpackedFolder, EventSystemMessagePath);
            if (File.Exists(EventMessageFilePath))
            {
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.EventMessageName, File.ReadAllBytes(EventMessageFilePath));
            }

            foreach (GridDungeon ActiveDungeon in GridDungeon.ArrayDungeon)
            {
                string MonsterTalkPath = BrightSky2Content.GetMonsterTalkPath(ActiveDungeon.Number);
                string MonsterTalkFilePath = Path.Combine(UnpackedFolder, MonsterTalkPath);
                if (File.Exists(MonsterTalkFilePath))
                {
                    WriteFile(BrightSky2Content.DataPath + MonsterTalkPath, File.ReadAllBytes(MonsterTalkFilePath));
                }
            }

            string ClassChangeFilePath = Path.Combine(UnpackedFolder, ClassChangeEffectPackPath);
            if (File.Exists(ClassChangeFilePath))
            {
                byte[] ArrayClassChangeConfig = DarkCloudPack.GetMember(File.ReadAllBytes(ClassChangeFilePath), "info.cfg");
                if (ArrayClassChangeConfig != null)
                {
                    WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.ClassChangeEffectScriptName, ArrayClassChangeConfig);
                }
            }

            string FloorCircleFilePath = Path.Combine(UnpackedFolder, BrightSky2Content.FloorCirclePackPath);
            if (File.Exists(FloorCircleFilePath))
            {
                byte[] ArrayRingPack = DarkCloudPack.GetMember(File.ReadAllBytes(FloorCircleFilePath), BrightSky2Content.FloorCircleMemberName);
                if (ArrayRingPack != null)
                {
                    byte[] ArrayRingConfig = DarkCloudPack.GetMember(ArrayRingPack, "info.cfg");
                    if (ArrayRingConfig != null)
                    {
                        WriteFile(BrightSky2Content.DataPath + BrightSky2Content.FloorCircleScriptPath, ArrayRingConfig);
                    }
                }
            }

            CopyPackConfigs(BrightSky2Content.ArrayRandomCirclePackPath);
            CopyPackConfigs(BrightSky2Content.ArrayTreasureEventPackPath);
            CopyMenuFiles(FloorTaskFolder, BrightSky2Content.FloorTaskFileStart + "*.cfg");
            CopyMenuFiles(FloorTaskFolder, GridDungeon.MapFileStart + "*.cfg");
            CopyMenuFiles(FloorTitleFolder, BrightSky2Content.FloorTitleFileStart + "*.txt");

            string FloorClearFilePath = Path.Combine(UnpackedFolder, BrightSky2Content.FloorClearBankPath);
            if (File.Exists(FloorClearFilePath))
            {
                PictureCount += SavePictures(File.ReadAllBytes(FloorClearFilePath), BrightSky2Content.EventTextureFolder);
            }

            string SystemMessageFilePath = Path.Combine(UnpackedFolder, SystemMessagePath);
            if (File.Exists(SystemMessageFilePath))
            {
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.SystemMessageName, File.ReadAllBytes(SystemMessageFilePath));
            }

            string FontFilePath = Path.Combine(UnpackedFolder, FontTexturePath);
            string FontTableFilePath = Path.Combine(UnpackedFolder, BrightSky2Content.FontTablePath);
            if (File.Exists(FontFilePath) && File.Exists(FontTableFilePath))
            {
                DarkCloudPicture FontPicture = DarkCloudTextureBank.ReadPicture(File.ReadAllBytes(FontFilePath), BrightSky2Content.FontPicture);
                if (FontPicture != null)
                {
                    FontPicture.SavePng(BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, FontPicture.Name));
                    WriteFile(BrightSky2Content.DataPath + BrightSky2Content.FontTablePath, File.ReadAllBytes(FontTableFilePath));
                    ++PictureCount;
                }
            }

            int MiniMapCount = 0;
            string MiniMapFolderPath = Path.Combine(UnpackedFolder, MiniMapFolder);
            if (Directory.Exists(MiniMapFolderPath))
            {
                foreach (string MiniMapPath in Directory.GetFiles(MiniMapFolderPath, "*.img"))
                {
                    MiniMapCount += SavePictures(File.ReadAllBytes(MiniMapPath), BrightSky2Content.MiniMapTextureFolder + Path.GetFileNameWithoutExtension(MiniMapPath));
                }
            }

            int MenuPictureCount = 0;
            int MenuScriptCount = 0;
            string[] ArrayMenuPack = { ItemMenuPackPath, CommonMenuPackPath, MenuBoardPackPath, PartnerMenuPackPath, MonsterBoxPackPath,
                VillageMenuPackPath, SaveMenuPackPath };
            foreach (string MenuPackPath in ArrayMenuPack)
            {
                string MenuPackFilePath = Path.Combine(UnpackedFolder, MenuPackPath);
                if (!File.Exists(MenuPackFilePath))
                {
                    continue;
                }

                byte[] ArrayMenuPackData = File.ReadAllBytes(MenuPackFilePath);
                foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayMenuPackData))
                {
                    byte[] ArrayMember = DarkCloudPack.GetMember(ArrayMenuPackData, MemberName);
                    if (MemberName == BrightSky2Content.ItemMenuScriptName || MemberName == BrightSky2Content.CommonMenuScriptName
                        || MemberName == BrightSky2Content.PartnerMenuScriptName || MemberName == BrightSky2Content.MenuMessageName
                        || MemberName == BrightSky2Content.MonsterBoxScriptName || MemberName == BrightSky2Content.MonsterBoxMessageName
                        || MemberName == BrightSky2Content.VillageMenuScriptName)
                    {
                        WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + MemberName, ArrayMember);
                        ++MenuScriptCount;
                    }
                    else if (MemberName == "item.img" || MemberName == "edmenu.img" || MemberName == "frametex.img" || MemberName == "chr_bg.img"
                        || MemberName == "mosbox.img" || MemberName == "g.img" || MemberName == SaveMenuPictureMember)
                    {
                        MenuPictureCount += SavePictures(ArrayMember, BrightSky2Content.MenuTextureFolder);
                    }
                }
            }

            ImportBuildPack();
            MenuPictureCount += ImportShopMenu();
            MenuPictureCount += ImportInventionMenu();
            string TitlePictureFilePath = Path.Combine(UnpackedFolder, TitlePictureBankPath);
            if (File.Exists(TitlePictureFilePath))
            {
                MenuPictureCount += SavePictures(File.ReadAllBytes(TitlePictureFilePath), BrightSky2Content.TitleTextureFolder);
            }

            string ChangeLogoFilePath = Path.Combine(UnpackedFolder, ChangeLogoBankPath);
            if (File.Exists(ChangeLogoFilePath))
            {
                foreach (DarkCloudPicture ChangeLogo in DarkCloudTextureBank.ReadBank(File.ReadAllBytes(ChangeLogoFilePath)))
                {
                    if (ChangeLogo.Name == BrightSky2Content.ChangeLogoPicture)
                    {
                        ChangeLogo.SavePng(BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, ChangeLogo.Name));
                        ++MenuPictureCount;
                    }
                    else if (ChangeLogo.Name == BrightSky2Content.CameraViewPicture)
                    {
                        ChangeLogo.SavePng(BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, ChangeLogo.Name));
                        ++PictureCount;
                    }
                }
            }

            string WindowFilePath = Path.Combine(UnpackedFolder, WindowBankPath);
            if (File.Exists(WindowFilePath))
            {
                PictureCount += SavePictures(File.ReadAllBytes(WindowFilePath), BrightSky2Content.InterfaceTextureFolder);
            }

            return "Saved " + MenuPictureCount + " menu pictures, " + MenuScriptCount + " menu scripts, " + PictureCount + " HUD pictures into "
                + BrightSky2Content.TexturesPath + BrightSky2Content.InterfaceTextureFolder + " and "
                + MiniMapCount + " mini map pictures into " + BrightSky2Content.TexturesPath + BrightSky2Content.MiniMapTextureFolder + ".";
        }

        /// <summary>
        /// The tools of the village's building: each pack inside gsys.pak gives its info.cfg and its model, g_edit.img its pictures.
        /// </summary>
        private void ImportBuildPack()
        {
            string BuildFilePath = Path.Combine(UnpackedFolder, BuildPackPath);
            if (!File.Exists(BuildFilePath))
            {
                return;
            }

            byte[] ArrayBuildPack = File.ReadAllBytes(BuildFilePath);
            string[] ArrayToolPath = { BrightSky2Content.ShovelPackPath, BrightSky2Content.ArmPackPath, BrightSky2Content.BrushPackPath };
            foreach (string ToolPath in ArrayToolPath)
            {
                string ToolName = Path.GetFileName(ToolPath);
                string ModelName = Path.ChangeExtension(ToolName, ".mds") + BrightSky2Content.ModelExtension;
                byte[] ArrayConfig = DarkCloudPack.GetMember(DarkCloudPack.GetMember(ArrayBuildPack, ToolName), BrightSky2Content.PackInfoName);
                WriteFile(BrightSky2Content.DataPath + Path.ChangeExtension(ToolPath, BrightSky2Content.RoomEventExtension), ArrayConfig);
                CopyFile(Path.Combine(GltfFolder, BuildPackPath + BrightSky2Content.PackSeparator + ToolName, ModelName),
                    BrightSky2Content.ModelsPath + ToolPath + BrightSky2Content.PackSeparator + ModelName);
            }

            CopyFile(Path.Combine(GltfFolder, BuildPackPath + BrightSky2Content.PackSeparator + BuildConeExport + BrightSky2Content.ModelExtension),
                BrightSky2Content.ModelsPath + BrightSky2Content.ConeModelPath + BrightSky2Content.ModelExtension);
            SavePictures(DarkCloudPack.GetMember(ArrayBuildPack, "g_edit.img"), BrightSky2Content.MenuTextureFolder);
        }

        /// <summary>
        /// The shops' menu: only the picture of its own is taken, the others are the item menu's.
        /// </summary>
        private int ImportShopMenu()
        {
            CopyMenuFiles(ShopListFolder, BrightSky2Content.ShopListFileStart + "*.cfg");
            string ShopPackFilePath = Path.Combine(UnpackedFolder, ShopMenuPackPath);
            if (!File.Exists(ShopPackFilePath))
            {
                return 0;
            }

            byte[] ArrayShopPack = File.ReadAllBytes(ShopPackFilePath);
            WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.ShopMenuScriptName,
                DarkCloudPack.GetMember(ArrayShopPack, BrightSky2Content.ShopMenuScriptName));
            WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.ShopNameFile,
                DarkCloudPack.GetMember(ArrayShopPack, BrightSky2Content.ShopNameFile));

            int PictureCount = 0;
            foreach (DarkCloudPicture ShopPicture in DarkCloudTextureBank.ReadBank(DarkCloudPack.GetMember(ArrayShopPack, ShopMenuPictureMember)))
            {
                if (ShopPicture.Name == BrightSky2Content.ShopMenuPictureName)
                {
                    ShopPicture.SavePng(BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, ShopPicture.Name));
                    ++PictureCount;
                }
            }

            return PictureCount;
        }

        /// <summary>
        /// The invention menu: its forms and lists, its pictures, and Max in it with his motions and his camera.
        /// </summary>
        private int ImportInventionMenu()
        {
            string InventionPackFilePath = Path.Combine(UnpackedFolder, InventionMenuPackPath);
            if (!File.Exists(InventionPackFilePath))
            {
                return 0;
            }

            byte[] ArrayInventionPack = File.ReadAllBytes(InventionPackFilePath);
            WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.InventionMenuScriptName,
                DarkCloudPack.GetMember(ArrayInventionPack, BrightSky2Content.InventionMenuScriptName));
            string[] ArrayListName = { BrightSky2Content.InventionRecipeName, BrightSky2Content.InventionIdeaName, BrightSky2Content.ScoopNoteName };
            foreach (string ListName in ArrayListName)
            {
                CopyFile(Path.Combine(UnpackedFolder, InventionDataFolder + ListName), BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + ListName);
            }

            CopyFile(Path.Combine(UnpackedFolder, MapDataFolder + BrightSky2Content.MapTitlesPath), BrightSky2Content.DataPath + BrightSky2Content.MapTitlesPath);
            CopyPackConfigs(BrightSky2Content.ArrayInventionPackPath);
            foreach (string PackPath in BrightSky2Content.ArrayInventionPackPath)
            {
                ImportEventFaces(PackPath);
            }

            List<string> ListMissingFolder = new List<string>();
            CopyModelFiles(MenuCharacterModelFolder, "*" + BrightSky2Content.MenuCostumeModelEnd + "*", ListMissingFolder);
            CopyModelFiles(MenuCharacterModelFolder, "*" + BrightSky2Content.MonicaMenuCostumeModelEnd + "*", ListMissingFolder);
            CopyModelFiles(MenuModelFolder, "*", ListMissingFolder);
            string CameraModelPath = BrightSky2Content.PhotoCameraModelPath + BrightSky2Content.ModelExtension;
            if (File.Exists(Path.Combine(GltfFolder, CameraModelPath)))
            {
                CopyFile(Path.Combine(GltfFolder, CameraModelPath), BrightSky2Content.ModelsPath + CameraModelPath);
            }

            ImportQuestMenu();
            return SavePictures(DarkCloudPack.GetMember(ArrayInventionPack, InventionMenuPictureMember), BrightSky2Content.MenuTextureFolder)
                + SavePictures(DarkCloudPack.GetMember(File.ReadAllBytes(Path.Combine(UnpackedFolder, ScoopMenuPackPath)), ScoopMenuPictureMember),
                BrightSky2Content.MenuTextureFolder);
        }

        /// <summary>
        /// The Notebook: what it tells about the townspeople's requests, and its board, which has the same name as the one of the Inside Scoop Memo.
        /// </summary>
        private void ImportQuestMenu()
        {
            byte[] ArrayQuestPack = File.ReadAllBytes(Path.Combine(UnpackedFolder, QuestMenuPackPath));
            WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.QuestNoteName,
                DarkCloudPack.GetMember(ArrayQuestPack, BrightSky2Content.QuestNoteName));
            foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(DarkCloudPack.GetMember(ArrayQuestPack, ScoopMenuPictureMember)))
            {
                ActivePicture.SavePng(BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, BrightSky2Content.QuestMemoPictureName));
            }
        }

        /// <summary>
        /// The dungeons' maps: the pictures of each one, and what they are told with.
        /// </summary>
        private string ImportFloorMaps()
        {
            int PictureCount = 0;
            for (int D = 0; D < FloorMapCount; ++D)
            {
                string MapPackFilePath = Path.Combine(UnpackedFolder, FloorMapPackStart + D + FloorMapPackEnd);
                if (!File.Exists(MapPackFilePath))
                {
                    continue;
                }

                byte[] ArrayMapPack = File.ReadAllBytes(MapPackFilePath);
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.FloorMapMessageName,
                    DarkCloudPack.GetMember(ArrayMapPack, BrightSky2Content.FloorMapMessageName));
                string PictureMember = BrightSky2Content.FloorMapPictureFolder + D + FloorMapPictureEnd;
                PictureCount += SavePictures(DarkCloudPack.GetMember(ArrayMapPack, PictureMember), BrightSky2Content.GetFloorMapTextureFolder(D));
            }

            return "Saved " + PictureCount + " pictures of the dungeons' maps.";
        }

        /// <summary>
        /// The pictures of the Monster Notes.
        /// </summary>
        private string ImportMonsterBook()
        {
            string BookPackFilePath = Path.Combine(UnpackedFolder, MonsterBookPackPath);
            if (!File.Exists(BookPackFilePath))
            {
                return "Missing " + BookPackFilePath;
            }

            int PictureCount = SavePictures(DarkCloudPack.GetMember(File.ReadAllBytes(BookPackFilePath), MonsterBookPictureMember),
                BrightSky2Content.MonsterBookTextureFolder);
            return "Saved " + PictureCount + " pictures of the Monster Notes.";
        }

        /// <summary>
        /// The main menu's Help: its board, the pages made of pictures, and the movies of the others.
        /// </summary>
        private string ImportHelp()
        {
            byte[] ArrayHelpPack = File.ReadAllBytes(Path.Combine(UnpackedFolder, HelpMenuPackPath));
            WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + DarkCloud2HelpContent.MenuScriptName,
                DarkCloudPack.GetMember(ArrayHelpPack, DarkCloud2HelpContent.MenuScriptName));
            int PictureCount = SavePictures(DarkCloudPack.GetMember(ArrayHelpPack, HelpMenuPictureMember), BrightSky2Content.MenuTextureFolder)
                + SavePagePictures(IconPagePackPath, DarkCloud2HelpContent.IconsEntry) + SavePagePictures(PowerUpPagePackPath, DarkCloud2HelpContent.PowerUpItemsEntry);

            string ConverterPath = DarkCloud2Movie.GetConverterPath();
            if (ConverterPath == null)
            {
                return "Saved " + PictureCount + " pictures of the Help. Its movies are not imported: ffmpeg.exe is in no folder of the PATH.";
            }

            int MovieCount = 0;
            for (int M = 1; M <= DarkCloud2HelpContent.MovieCount; ++M)
            {
                string MovieName = DarkCloud2HelpContent.MovieNameStart + M;
                foreach (string ActiveFolder in ArrayMovieFolder)
                {
                    string SourcePath = Path.Combine(ExtractedFolder, ActiveFolder + MovieName + MovieExtension);
                    if (File.Exists(SourcePath)
                        && new DarkCloud2Movie(File.ReadAllBytes(SourcePath)).Save(ConverterPath, "Content/" + DarkCloud2MoviePlayer.MovieFolder + MovieName))
                    {
                        ++MovieCount;
                    }
                }
            }

            return "Saved " + PictureCount + " pictures and " + MovieCount + " movies of the Help.";
        }

        /// <summary>
        /// The Options page and the world map of the main menu, whose worlds share the names' and the marks' picture.
        /// </summary>
        private string ImportMainMenu()
        {
            string MenuDataPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder;
            byte[] ArrayOptionPack = File.ReadAllBytes(Path.Combine(UnpackedFolder, OptionMenuPackPath));
            WriteFile(MenuDataPath + BrightSky2Content.OptionMenuScriptName, DarkCloudPack.GetMember(ArrayOptionPack, BrightSky2Content.OptionMenuScriptName));
            CopyFile(Path.Combine(UnpackedFolder, WorldMapScriptPath), MenuDataPath + BrightSky2Content.WorldMapScriptName);
            int PictureCount = SavePictures(DarkCloudPack.GetMember(ArrayOptionPack, OptionMenuPictureMember), BrightSky2Content.MenuTextureFolder);
            for (int M = 1; M <= WorldMapCount; ++M)
            {
                byte[] ArrayWorldPack = File.ReadAllBytes(Path.Combine(UnpackedFolder, WorldMapPackStart + M + WorldMapPackEnd));
                PictureCount += SavePictures(DarkCloudPack.GetMember(ArrayWorldPack, WorldMapPictureMember), BrightSky2Content.MenuTextureFolder);
            }

            WriteFile(MenuDataPath + BrightSky2Content.BuildUpEffectScriptName,
                DarkCloudPack.GetMember(File.ReadAllBytes(Path.Combine(UnpackedFolder, BuildUpEffectPackPath)), "info.cfg"));
            PictureCount += SavePictures(DarkCloudPack.GetMember(File.ReadAllBytes(Path.Combine(UnpackedFolder, MenuBoardPackPath)), SwirlPictureMember),
                BrightSky2Content.MenuTextureFolder);
            return "Saved " + PictureCount + " pictures of the main menu.";
        }

        /// <summary>
        /// The movies of the title and of the story.
        /// </summary>
        private string ImportMovies()
        {
            string ConverterPath = DarkCloud2Movie.GetConverterPath();
            if (ConverterPath == null)
            {
                return "The movies are not imported: ffmpeg.exe is in no folder of the PATH.";
            }

            int MovieCount = 0;
            foreach (string MovieName in DarkCloud2MoviePlayer.GetStoryMovies())
            {
                string SourcePath = Path.Combine(ExtractedFolder, StoryMovieFolder + MovieName + MovieExtension);
                if (File.Exists(SourcePath)
                    && new DarkCloud2Movie(File.ReadAllBytes(SourcePath)).Save(ConverterPath, "Content/" + DarkCloud2MoviePlayer.MovieFolder + MovieName))
                {
                    ++MovieCount;
                }
            }

            return "Saved " + MovieCount + " movies of the story.";
        }

        private int SavePagePictures(string PackPath, int Entry)
        {
            byte[] ArrayPagePack = File.ReadAllBytes(Path.Combine(UnpackedFolder, PackPath));
            List<DarkCloudPicture> ListPicture = DarkCloudTextureBank.ReadBank(DarkCloudPack.GetMember(ArrayPagePack, PagePictureMember));
            foreach (DarkCloudPicture ActivePicture in ListPicture)
            {
                int Page = Convert.ToInt32(ActivePicture.Name.Substring(PagePictureStart.Length));
                ActivePicture.SavePng(BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, DarkCloud2HelpContent.GetPagePictureName(Entry, Page)));
            }

            return ListPicture.Count;
        }

        /// <summary>
        /// The fishing: where each fish lives, the help lines, the tackle, the lures and the fish with their motions, Max's own motions, the pictures of
        /// the line's gauges, and the sounds.
        /// </summary>
        private string ImportFishing()
        {
            string TackleFilePath = Path.Combine(UnpackedFolder, DarkCloud2FishingContent.TacklePackPath);
            if (!File.Exists(TackleFilePath))
            {
                return "Fishing not imported: " + DarkCloud2FishingContent.TacklePackPath + " is missing.";
            }

            CopyFile(Path.Combine(UnpackedFolder, DarkCloud2FishingContent.PlacePath), BrightSky2Content.DataPath + DarkCloud2FishingContent.PlacePath);
            CopyFile(Path.Combine(UnpackedFolder, DarkCloud2FishingContent.HelpMessagePath), BrightSky2Content.DataPath + DarkCloud2FishingContent.HelpMessagePath);

            byte[] ArrayTacklePack = File.ReadAllBytes(TackleFilePath);
            int ModelCount = 0;
            foreach (string TackleName in DarkCloud2FishingContent.ArrayTackleName)
            {
                string TackleFolder = DarkCloud2FishingContent.TacklePackPath + BrightSky2Content.PackSeparator + TackleName + ".chr/";
                string ModelName = TackleName + ".mds" + BrightSky2Content.ModelExtension;
                WriteFile(BrightSky2Content.DataPath + DarkCloud2FishingContent.FishingFolder + TackleName + BrightSky2Content.RoomEventExtension,
                    DarkCloudPack.GetMember(DarkCloudPack.GetMember(ArrayTacklePack, TackleName + ".chr"), BrightSky2Content.PackInfoName));
                CopyFile(Path.Combine(GltfFolder, TackleFolder + ModelName), BrightSky2Content.ModelsPath + TackleFolder + ModelName);
                ++ModelCount;
            }

            List<string> ListFishPackPath = new List<string>();
            foreach (string FishPackPath in Directory.GetFiles(Path.Combine(UnpackedFolder, DarkCloud2FishingContent.FishingFolder),
                DarkCloud2FishingContent.FishPackSearch))
            {
                ListFishPackPath.Add(GetRelativePath(FishPackPath));
            }

            CopyPackConfigs(ListFishPackPath.ToArray());
            CopyPackConfigs(new string[] { DarkCloud2FishingContent.AnglerPackPath });
            List<string> ListMissingFolder = new List<string>();
            CopyModelFiles("sg/fish", DarkCloud2FishingContent.FishPackSearch + "*", ListMissingFolder);
            string AnglerModelPath = DarkCloud2FishingContent.AnglerModelPath + BrightSky2Content.ModelExtension;
            CopyFile(Path.Combine(GltfFolder, AnglerModelPath), BrightSky2Content.ModelsPath + AnglerModelPath);

            int PictureCount = SavePictures(DarkCloudPack.GetMember(ArrayTacklePack, "linetens.img"), BrightSky2Content.InterfaceTextureFolder)
                + SavePictures(DarkCloudPack.GetMember(ArrayTacklePack, "fish_juji.img"), BrightSky2Content.InterfaceTextureFolder);
            foreach (string SoundBankPath in ArrayFishingSoundBankPath)
            {
                if (!ListSoundBankPath.Contains(SoundBankPath))
                {
                    ListSoundBankPath.Add(SoundBankPath);
                }
            }

            return "Fishing: " + ModelCount + " pieces of tackle, " + ListFishPackPath.Count + " fish, " + PictureCount + " pictures.";
        }

        /// <summary>
        /// The train's shooting game: the info.cfg and the models of its packs, Max's motions with a bomb, the picture of its gauges and its sounds.
        /// </summary>
        private string ImportTrainBattle()
        {
            string BattlePackPath = Path.Combine(UnpackedFolder, TrainBattleContent.PackPath);
            if (!File.Exists(BattlePackPath))
            {
                return "Train's shooting game not imported: " + TrainBattleContent.PackPath + " is missing.";
            }

            byte[] ArrayBattlePack = File.ReadAllBytes(BattlePackPath);
            foreach (string ModelPackName in TrainBattleContent.ArrayModelPack)
            {
                WriteBattleConfig(ArrayBattlePack, ModelPackName);
                string ExportFolder = Path.Combine(GltfFolder, TrainBattleContent.PackPath + BrightSky2Content.PackSeparator + ModelPackName);
                foreach (string ModelFilePath in Directory.GetFiles(ExportFolder))
                {
                    CopyFile(ModelFilePath, BrightSky2Content.ModelsPath + TrainBattleContent.BattleFolder + ModelPackName + BrightSky2Content.PackSeparator
                        + Path.GetFileName(ModelFilePath));
                }
            }

            WriteBattleConfig(ArrayBattlePack, TrainBattleContent.MaxPack);
            string MaxModelEnd = BrightSky2Content.GetEventCostumeModelEnd(ActionCharacter.CharacterMax, false) + BrightSky2Content.ModelExtension;
            CopyFile(Path.Combine(GltfFolder, TrainBattleContent.PackPath + MaxModelEnd),
                BrightSky2Content.ModelsPath + TrainBattleContent.BattleFolder + TrainBattleContent.MaxPack + MaxModelEnd);
            SavePictures(DarkCloudPack.GetMember(ArrayBattlePack, TrainBattleContent.GaugeBank), BrightSky2Content.InterfaceTextureFolder);
            ListSoundBankPath.Add(TrainBattleContent.SoundBankPath);
            ListSoundBankPath.Add(TrainBattleContent.MusicBankPath);
            return "Train's shooting game: " + TrainBattleContent.ArrayModelPack.Length + " models.";
        }

        /// <summary>
        /// A pack of the train's shooting game calls its text info.cfg, or by its own name.
        /// </summary>
        private void WriteBattleConfig(byte[] ArrayBattlePack, string PackName)
        {
            string ConfigName = Path.ChangeExtension(PackName, BrightSky2Content.RoomEventExtension);
            byte[] ArrayPack = DarkCloudPack.GetMember(ArrayBattlePack, PackName);
            byte[] ArrayConfig = DarkCloudPack.GetMember(ArrayPack, ConfigName);
            if (ArrayConfig == null)
            {
                ArrayConfig = DarkCloudPack.GetMember(ArrayPack, BrightSky2Content.PackInfoName);
            }

            WriteFile(BrightSky2Content.DataPath + TrainBattleContent.BattleFolder + ConfigName, ArrayConfig);
        }

        /// <summary>
        /// The aquarium: its messages, its three tanks, the fish with their motions and their colours' pictures, the window's plates, the heart of a
        /// birth, the name entry's pictures and the sounds.
        /// </summary>
        private string ImportAquarium()
        {
            string SheetFilePath = Path.Combine(UnpackedFolder, DarkCloud2AquariumContent.SheetBankPath);
            if (!File.Exists(SheetFilePath))
            {
                return "Aquarium not imported: " + DarkCloud2AquariumContent.SheetBankPath + " is missing.";
            }

            CopyFile(Path.Combine(UnpackedFolder, DarkCloud2AquariumContent.MessagePath), BrightSky2Content.DataPath + DarkCloud2AquariumContent.MessagePath);
            int PictureCount = SavePictures(File.ReadAllBytes(SheetFilePath), BrightSky2Content.InterfaceTextureFolder);
            PictureCount += SavePictures(DarkCloudPack.GetMember(File.ReadAllBytes(Path.Combine(UnpackedFolder, DarkCloud2AquariumContent.GetTankPackPath(0))),
                DarkCloud2AquariumContent.ReflectionBankName), BrightSky2Content.InterfaceTextureFolder);

            List<string> ListModelPath = new List<string>();
            for (int T = 0; T < DarkCloud2PartyFishing.TankCount; ++T)
            {
                foreach (string PieceName in DarkCloud2AquariumContent.ArrayPieceName)
                {
                    ListModelPath.Add(DarkCloud2AquariumContent.GetTankModelPath(T, PieceName));
                }
            }

            ListModelPath.Add(DarkCloud2AquariumContent.InnerPieceModelPath);
            ListModelPath.Add(DarkCloud2AquariumContent.LoveModelPath);
            foreach (string ModelPath in ListModelPath)
            {
                CopyFile(Path.Combine(GltfFolder, ModelPath + BrightSky2Content.ModelExtension), BrightSky2Content.ModelsPath + ModelPath + BrightSky2Content.ModelExtension);
            }

            string FishFolderPath = Path.Combine(UnpackedFolder, DarkCloud2AquariumContent.FishFolder);
            List<string> ListPackPath = new List<string>();
            foreach (string FishPackPath in Directory.GetFiles(FishFolderPath, DarkCloud2AquariumContent.FishPackSearch))
            {
                ListPackPath.Add(GetRelativePath(FishPackPath));
            }

            int FishCount = ListPackPath.Count;
            ListPackPath.Add(DarkCloud2AquariumContent.LovePackPath);
            CopyPackConfigs(ListPackPath.ToArray());
            CopyModelFiles(DarkCloud2AquariumContent.FishFolder, DarkCloud2AquariumContent.FishPackSearch + "*", new List<string>());
            foreach (string FishPicturePath in Directory.GetFiles(FishFolderPath, DarkCloud2AquariumContent.FishPictureSearch))
            {
                foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(File.ReadAllBytes(FishPicturePath)))
                {
                    ActivePicture.SavePng(BrightSky2Content.GetTexturePath(DarkCloud2AquariumContent.FishFolder, Path.GetFileNameWithoutExtension(FishPicturePath)));
                    ++PictureCount;
                }
            }

            byte[] ArrayNamePack = File.ReadAllBytes(Path.Combine(UnpackedFolder, DarkCloud2AquariumContent.NamePackPath));
            foreach (string BankName in DarkCloudPack.GetMemberNames(ArrayNamePack))
            {
                PictureCount += SavePictures(DarkCloudPack.GetMember(ArrayNamePack, BankName), DarkCloud2AquariumContent.NameFrameTextureFolder);
            }

            foreach (string ActiveBankPath in new string[] { DarkCloud2AquariumContent.SoundBankPath, DarkCloud2AquariumContent.RoastSoundBankPath })
            {
                if (!ListSoundBankPath.Contains(ActiveBankPath))
                {
                    ListSoundBankPath.Add(ActiveBankPath);
                }
            }

            return "Aquarium: " + ListModelPath.Count + " pieces, " + FishCount + " fish, " + PictureCount + " pictures.";
        }

        /// <summary>
        /// The nine holes of the title's extras: their scripts and the pictures of their menu. Their floors come with the dungeons.
        /// </summary>
        private string ImportSphedaTour()
        {
            string PicturePath = Path.Combine(UnpackedFolder, BrightSky2Content.SphedaTourPicturePath);
            if (!File.Exists(PicturePath))
            {
                return "Spheda's bonus holes not imported: " + BrightSky2Content.SphedaTourPicturePath + " is missing.";
            }

            int ScriptCount = 0;
            foreach (GridDungeon ActiveDungeon in GridDungeon.ArrayDungeon)
            {
                string ScriptPath = ActiveDungeon.TourScriptPath;
                CopyFile(Path.Combine(UnpackedFolder, ScriptPath), BrightSky2Content.DataPath + ScriptPath);
                ++ScriptCount;
            }

            return "Spheda's bonus holes: " + ScriptCount + " scripts, " + SavePictures(File.ReadAllBytes(PicturePath), BrightSky2Content.SphedaTourTextureFolder)
                + " pictures.";
        }

        /// <summary>
        /// The fish races and the fishing contest: the speaker's words, the rivals, the prizes, the board's pictures and the sounds.
        /// </summary>
        private string ImportFishRaces()
        {
            string SheetFilePath = Path.Combine(UnpackedFolder, DarkCloud2FishRaceContent.SheetBankPath);
            if (!File.Exists(SheetFilePath))
            {
                return "Fish races not imported: " + DarkCloud2FishRaceContent.SheetBankPath + " is missing.";
            }

            foreach (string ActiveDataPath in DarkCloud2FishRaceContent.ArrayDataPath)
            {
                CopyFile(Path.Combine(UnpackedFolder, ActiveDataPath), BrightSky2Content.DataPath + ActiveDataPath);
            }

            foreach (string ActiveBankPath in DarkCloud2FishRaceContent.ArraySoundBankPath)
            {
                if (!ListSoundBankPath.Contains(ActiveBankPath))
                {
                    ListSoundBankPath.Add(ActiveBankPath);
                }
            }

            return "Fish races: " + SavePictures(File.ReadAllBytes(SheetFilePath), BrightSky2Content.InterfaceTextureFolder) + " pictures.";
        }

        /// <summary>
        /// The files of a menu folder a search finds, copied to Data/menu.
        /// </summary>
        private void CopyMenuFiles(string MenuFolder, string SearchPattern)
        {
            string MenuFolderPath = Path.Combine(UnpackedFolder, MenuFolder);
            if (!Directory.Exists(MenuFolderPath))
            {
                return;
            }

            foreach (string MenuFilePath in Directory.GetFiles(MenuFolderPath, SearchPattern))
            {
                CopyFile(MenuFilePath, BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + Path.GetFileName(MenuFilePath));
            }
        }

        private static Weapon.LaserLooks GetLaserLook(int ShotType, int Item)
        {
            if (ShotType == LaserShotType && Item == BlueLaserItem)
            {
                return Weapon.LaserLooks.Blue;
            }

            if (ShotType == LaserShotType && Item == PurpleLaserItem)
            {
                return Weapon.LaserLooks.Purple;
            }

            return Weapon.LaserLooks.Green;
        }

        private static int SavePictures(byte[] ArrayBank, string TextureFolder)
        {
            if (ArrayBank == null)
            {
                return 0;
            }

            int PictureCount = 0;
            foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(ArrayBank))
            {
                ActivePicture.SavePng(BrightSky2Content.GetTexturePath(TextureFolder, ActivePicture.Name));
                ++PictureCount;
            }

            return PictureCount;
        }

        /// <summary>
        /// The info.cfg of each model pack, or the settings under another name (star.cfg of key_star.chr), written to Data under the pack's own path as
        /// a .cfg.
        /// </summary>
        private void CopyPackConfigs(string[] ArrayPackPath)
        {
            foreach (string PackPath in ArrayPackPath)
            {
                string PackFilePath = Path.Combine(UnpackedFolder, PackPath);
                if (!File.Exists(PackFilePath))
                {
                    continue;
                }

                byte[] ArrayPack = File.ReadAllBytes(PackFilePath);
                byte[] ArrayConfig = DarkCloudPack.GetMember(ArrayPack, BrightSky2Content.PackInfoName);
                foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
                {
                    if (ArrayConfig == null && MemberName.EndsWith(BrightSky2Content.RoomEventExtension, StringComparison.OrdinalIgnoreCase))
                    {
                        ArrayConfig = DarkCloudPack.GetMember(ArrayPack, MemberName);
                    }
                }

                if (ArrayConfig != null)
                {
                    WriteFile(BrightSky2Content.DataPath + Path.ChangeExtension(PackPath, ".cfg"), ArrayConfig);
                }
            }
        }

        /// <summary>
        /// The game's geo1.cfg, with what its program has about the villages.
        /// </summary>
        private void ImportVillageConditions()
        {
            string TargetPath = BrightSky2Content.DataPath + BrightSky2Content.VillageConditionPath;
            if (!Files.CanWrite(TargetPath))
            {
                return;
            }

            File.Copy(Path.Combine(UnpackedFolder, BrightSky2Content.VillageConditionPath), TargetPath, true);
            VillageConditionFile Conditions = new VillageConditionFile(TargetPath, new List<string>());
            DarkCloud2VillageRules.Fill(Conditions);
            Conditions.Save();
        }

        /// <summary>
        /// What the story events read: the first dungeon's script, the boss rooms' maps, meshes and scripts, and each scene folder's English
        /// subtitles, pictures and packs. A pack gives its info.cfg, the pictures its characters wear and the TEX_ANIME text of its banks.
        /// </summary>
        private string ImportStoryEvents()
        {
            int PackCount = 0;
            int FileCount = 0;
            List<string> ListFilePath = new List<string>();
            foreach (GridDungeon ActiveDungeon in GridDungeon.ArrayDungeon)
            {
                ListFilePath.Add(ActiveDungeon.StoryScriptPath);
                SavePictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, BrightSky2Content.DungeonTitleFolder + BrightSky2Content.DungeonTitleStart
                    + (ActiveDungeon.Number - GridDungeon.FirstDungeon).ToString("00") + ".img")), BrightSky2Content.EventTextureFolder);
            }

            ListFilePath.Add(BrightSky2Content.DefeatTextPath);
            SavePictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, FirbitsPicturePath)), BrightSky2Content.EventTextureFolder);
            foreach (string ActiveSealPath in ArraySealPicturePath)
            {
                SavePictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, ActiveSealPath)), BrightSky2Content.EventTextureFolder);
            }

            ListFilePath.AddRange(BrightSky2Content.ArrayVillagePartPath);
            ImportVillageConditions();
            for (int C = FirstPictureChapter; C <= LastPictureChapter; ++C)
            {
                SavePictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, ChapterPictureStart + C + ChapterPictureEnd)),
                    BrightSky2Content.EventTextureFolder + "/" + ChapterCard.PictureFolder + C);
            }

            for (int C = BrightSky2Content.FirstTalkTextChapter; C <= BrightSky2Content.LastTalkTextChapter; ++C)
            {
                ListFilePath.Add(BrightSky2Content.GetTalkTextPath(C));
            }

            foreach (FinishedRoom ActiveRoom in GetFinishedRooms())
            {
                if (!Directory.Exists(Path.Combine(UnpackedFolder, ActiveRoom.Folder)))
                {
                    return "Story events not imported: " + ActiveRoom.Folder + " is missing.";
                }

                AddFinishedMap(ActiveRoom.Folder, ActiveRoom.Name, ListFilePath, ref PackCount);
                if (ActiveRoom.AddedMapName != string.Empty)
                {
                    AddFinishedMap(ActiveRoom.AddedMapFolder, ActiveRoom.AddedMapName, ListFilePath, ref PackCount);
                }

                foreach (string DistrictFolder in ActiveRoom.ArrayDistrictFolder)
                {
                    AddFinishedMap(DistrictFolder, Path.GetFileName(DistrictFolder), ListFilePath, ref PackCount);
                }

                if (ActiveRoom.HasEventFile)
                {
                    ListFilePath.Add(ActiveRoom.Folder + "/" + ActiveRoom.Name + BrightSky2Content.RoomEventExtension);
                }

                foreach (string ScriptName in ActiveRoom.ArrayScriptName)
                {
                    ListFilePath.Add(ActiveRoom.GetRoomScriptPath(ScriptName));
                }
            }

            ImportSkyScript(BrightSky2Content.DefaultSkyPath);
            ImportSkyScript(BrightSky2Content.GetLateSkyPath(BrightSky2Content.DefaultSkyPath));
            CopyPackConfigs(BrightSky2Content.ArrayStoryPackPath);
            CopyPackConfigs(BrightSky2Content.ArrayResidentPackPath);
            CopyPackConfigs(BrightSky2Content.ArrayMapPersonPackPath);
            List<string> ListPackPath = new List<string>(BrightSky2Content.ArrayStoryPackPath);
            ListPackPath.AddRange(BrightSky2Content.ArrayResidentPackPath);
            ListPackPath.AddRange(BrightSky2Content.ArrayMapPersonPackPath);
            foreach (string PackPath in ListPackPath)
            {
                ImportEventFaces(PackPath);
            }

            SavePictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, BrightSky2Content.DefeatPicturePath)), BrightSky2Content.EventTextureFolder);
            SavePictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, BrightSky2Content.EmberPicturePath)), BrightSky2Content.EventTextureFolder);
            SavePictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, BrightSky2Content.SphedaPicturePath)), BrightSky2Content.EventTextureFolder);
            ListFilePath.Add(BrightSky2Content.SphedaCollisionPath);
            SavePictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, BrightSky2Content.GeyserPicturePath)), BrightSky2Content.EventTextureFolder);
            foreach (string EventFolder in BrightSky2Content.ArrayStoryEventFolder)
            {
                foreach (string EventFilePath in Directory.GetFiles(Path.Combine(UnpackedFolder, EventFolder)))
                {
                    string RelativePath = GetRelativePath(EventFilePath);
                    if (RelativePath.EndsWith(BrightSky2Content.StoryTextEnd, StringComparison.Ordinal))
                    {
                        ListFilePath.Add(RelativePath);
                    }
                    else if (RelativePath.EndsWith(".img", StringComparison.Ordinal) && !Path.GetFileName(RelativePath).Contains(CapturePictureStart))
                    {
                        SavePictures(File.ReadAllBytes(EventFilePath), BrightSky2Content.EventTextureFolder);
                    }
                    else if (RelativePath.EndsWith(BrightSky2Content.CharacterPackExtension, StringComparison.Ordinal))
                    {
                        CopyPackConfigs(new string[] { RelativePath });
                        ImportEventFaces(RelativePath);
                        ++PackCount;
                    }
                }
            }

            foreach (string RelativePath in ListFilePath)
            {
                CopyFile(Path.Combine(UnpackedFolder, RelativePath), BrightSky2Content.DataPath + RelativePath);
                ++FileCount;
            }

            return "Copied " + FileCount + " files and " + PackCount + " packs of the story events.";
        }

        /// <summary>
        /// The finished maps of the story: the boss rooms of the dungeon and the maps of the town.
        /// </summary>
        private static List<FinishedRoom> GetFinishedRooms()
        {
            List<FinishedRoom> ListRoom = new List<FinishedRoom>();
            ListRoom.AddRange(BossRoom.ArrayRoom);
            ListRoom.AddRange(TownRoom.ArrayRoom);
            return ListRoom;
        }

        /// <summary>
        /// A finished map's .map, its meshes and the info.cfg of its pieces with motions of their own. Two rooms may share an added map.
        /// </summary>
        private void AddFinishedMap(string MapFolder, string MapName, List<string> ListFilePath, ref int PackCount)
        {
            string MapPath = MapFolder + "/" + MapName + BrightSky2Content.MapExtension;
            if (ListFilePath.Contains(MapPath))
            {
                return;
            }

            ListFilePath.Add(MapPath);
            ImportMapTextures(MapPath);
            string SkyPath = Path.ChangeExtension(MapPath, BrightSky2Content.SkyExtension);
            ImportSkyScript(SkyPath);
            ImportSkyScript(BrightSky2Content.GetLateSkyPath(SkyPath));
            string ModelPackPath = Path.Combine(UnpackedFolder, MapFolder, MapName + BrightSky2Content.ModelPackExtension);
            CopyModelPack(ModelPackPath, ref PackCount);
        }

        /// <summary>
        /// The info.cfg of the pieces of a map's pack that have motions of their own, such as the star of a gate (star-m.chr).
        /// </summary>
        private void CopyMovingPieceInfo(string RelativePackPath, string InnerPackName, byte[] ArrayInnerPack)
        {
            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayInnerPack))
            {
                if (!MemberName.EndsWith(BrightSky2Content.CharacterPackExtension, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                byte[] ArrayConfig = DarkCloudPack.GetMember(DarkCloudPack.GetMember(ArrayInnerPack, MemberName), BrightSky2Content.PackInfoName);
                if (ArrayConfig != null)
                {
                    WriteFile(BrightSky2Content.GetInnerPackMemberPath(RelativePackPath, InnerPackName,
                        Path.ChangeExtension(MemberName, BrightSky2Content.RoomEventExtension)), ArrayConfig);
                }
            }
        }

        /// <summary>
        /// The models of the finished maps, of the skies and of the townspeople who stand in the maps.
        /// </summary>
        private int CopyTownModels(List<string> ListMissingFolder)
        {
            int ModelCount = 0;
            foreach (FinishedRoom ActiveRoom in GetFinishedRooms())
            {
                ModelCount += CopyMapModels(ActiveRoom.Folder, ActiveRoom.Name, ListMissingFolder);
                if (ActiveRoom.AddedMapName != string.Empty)
                {
                    ModelCount += CopyMapModels(ActiveRoom.AddedMapFolder, ActiveRoom.AddedMapName, ListMissingFolder);
                }

                foreach (string DistrictFolder in ActiveRoom.ArrayDistrictFolder)
                {
                    ModelCount += CopyMapModels(DistrictFolder, Path.GetFileName(DistrictFolder), ListMissingFolder);
                }
            }

            ModelCount += CopySkyModels(BrightSky2Content.DefaultSkyPath, ListMissingFolder);
            ModelCount += CopySkyModels(BrightSky2Content.GetLateSkyPath(BrightSky2Content.DefaultSkyPath), ListMissingFolder);
            ModelCount += CopyModelFiles("map", Path.GetFileName(TownTreasureBoxes.ModelPath), ListMissingFolder);
            List<string> ListPersonPath = new List<string>(ArrayPersonPackPath);
            ListPersonPath.AddRange(BrightSky2Content.ArrayResidentPackPath);
            ListPersonPath.AddRange(BrightSky2Content.ArrayMapPersonPackPath);
            foreach (string PersonPath in ListPersonPath)
            {
                ModelCount += CopyModelFiles(Path.GetDirectoryName(PersonPath), Path.GetFileName(PersonPath) + BrightSky2Content.PackSeparator + "*",
                    ListMissingFolder);
            }

            return ModelCount;
        }

        private int CopySkyModels(string SkyPath, List<string> ListMissingFolder)
        {
            return CopyModelFiles(Path.GetDirectoryName(SkyPath), Path.GetFileName(SkyPath) + BrightSky2Content.PackSeparator + "*", ListMissingFolder);
        }

        private int CopyMapModels(string MapFolder, string MapName, List<string> ListMissingFolder)
        {
            int ModelCount = 0;
            string SkyPath = MapFolder + "/" + MapName + BrightSky2Content.SkyExtension;
            if (File.Exists(Path.Combine(UnpackedFolder, SkyPath)))
            {
                ModelCount += CopySkyModels(SkyPath, ListMissingFolder);
            }

            string LateSkyPath = BrightSky2Content.GetLateSkyPath(SkyPath);
            if (File.Exists(Path.Combine(UnpackedFolder, LateSkyPath)))
            {
                ModelCount += CopySkyModels(LateSkyPath, ListMissingFolder);
            }

            string[] ArrayPackFolder = Array.Empty<string>();
            string SourceFolder = Path.Combine(GltfFolder, MapFolder);
            if (Directory.Exists(SourceFolder))
            {
                ArrayPackFolder = Directory.GetDirectories(SourceFolder, MapName + BrightSky2Content.ModelPackExtension + BrightSky2Content.PackSeparator + "*");
            }

            if (ArrayPackFolder.Length == 0)
            {
                ListMissingFolder.Add(MapFolder);
            }

            foreach (string PackFolder in ArrayPackFolder)
            {
                ModelCount += CopyModelFolder(PackFolder);
            }

            return ModelCount;
        }

        /// <summary>
        /// A pack may hold two models of one name, which the export numbers; the game finds the first.
        /// </summary>
        private int CopyModelFolder(string SourceFolder)
        {
            int ModelCount = 0;
            foreach (string ModelPath in Directory.GetFiles(SourceFolder, "*" + BrightSky2Content.ModelExtension, SearchOption.AllDirectories))
            {
                string RelativePath = Path.GetRelativePath(GltfFolder, ModelPath).Replace('\\', '/');
                CopyFile(ModelPath, BrightSky2Content.ModelsPath + RelativePath.Replace(FirstModelEnd, string.Empty));
                ++ModelCount;
            }

            return ModelCount;
        }

        private int CopyModelFiles(string ModelFolder, string ModelName, List<string> ListMissingFolder)
        {
            string SourceFolder = Path.Combine(GltfFolder, ModelFolder);
            if (!Directory.Exists(SourceFolder))
            {
                ListMissingFolder.Add(ModelFolder);
                return 0;
            }

            int ModelCount = 0;
            foreach (string ModelPath in Directory.GetFiles(SourceFolder, ModelName + BrightSky2Content.ModelExtension))
            {
                CopyFile(ModelPath, BrightSky2Content.ModelsPath + ModelFolder + "/" + Path.GetFileName(ModelPath));
                ++ModelCount;
            }

            return ModelCount;
        }

        /// <summary>
        /// The picture banks of an event character's pack: their pictures in Textures under the pack's name, and their #texanime text (the
        /// TEX_ANIME groups the scenes turn on by name) one after the other.
        /// </summary>
        private void ImportEventFaces(string PackPath)
        {
            byte[] ArrayPack = File.ReadAllBytes(Path.Combine(UnpackedFolder, PackPath));
            string PackName = PackPath.Substring(0, PackPath.Length - BrightSky2Content.CharacterPackExtension.Length);
            StringBuilder AnimationText = new StringBuilder();
            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
            {
                if (!MemberName.EndsWith(".img", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                byte[] ArrayBank = DarkCloudPack.GetMember(ArrayPack, MemberName);
                AnimationText.Append(ReadTextureAnimationText(ArrayBank));
            }

            if (AnimationText.Length == 0)
            {
                return;
            }

            WriteFile(BrightSky2Content.DataPath + PackName + BrightSky2Content.TextureAnimationEnd, ShiftJis.GetBytes(AnimationText.ToString()));
            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
            {
                if (MemberName.EndsWith(".img", StringComparison.OrdinalIgnoreCase))
                {
                    SavePictures(DarkCloudPack.GetMember(ArrayPack, MemberName), PackName);
                }
            }
        }

        /// <summary>
        /// The info.cfg of a sky pack, which only some maps have.
        /// </summary>
        private void ImportSkyScript(string SkyPath)
        {
            string SkyPackPath = Path.Combine(UnpackedFolder, SkyPath);
            if (!File.Exists(SkyPackPath))
            {
                return;
            }

            byte[] ArrayConfig = DarkCloudPack.GetMember(File.ReadAllBytes(SkyPackPath), BrightSky2Content.PackInfoName);
            if (ArrayConfig != null)
            {
                WriteFile(BrightSky2Content.GetSkyScriptPath(SkyPath), ArrayConfig);
            }
        }

        /// <summary>
        /// The moving pictures of a map: the #texanime text of its picture banks (the .ipk beside it) one after the other, and the pictures it names.
        /// </summary>
        private void ImportMapTextures(string MapPath)
        {
            string MapFilePath = MapPath.Substring(0, MapPath.Length - BrightSky2Content.MapExtension.Length);
            string PicturePackPath = Path.Combine(UnpackedFolder, MapFilePath + PicturePackExtension);
            if (!File.Exists(PicturePackPath))
            {
                return;
            }

            byte[] ArrayPack = File.ReadAllBytes(PicturePackPath);
            StringBuilder AnimationText = new StringBuilder();
            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
            {
                AnimationText.Append(ReadTextureAnimationText(DarkCloudPack.GetMember(ArrayPack, MemberName)));
            }

            if (AnimationText.Length == 0)
            {
                return;
            }

            WriteFile(BrightSky2Content.DataPath + MapFilePath + BrightSky2Content.TextureAnimationEnd, ShiftJis.GetBytes(AnimationText.ToString()));
            List<string> ListPictureName = new List<string>();
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(AnimationText.ToString()))
            {
                if (ActiveStatement.Tag == "SRC_TEX" || ActiveStatement.Tag == "DEST_TEX")
                {
                    ListPictureName.Add(ActiveStatement.GetText(0).ToLowerInvariant());
                }
            }

            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
            {
                foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(DarkCloudPack.GetMember(ArrayPack, MemberName)))
                {
                    if (ListPictureName.Contains(ActivePicture.Name.ToLowerInvariant()))
                    {
                        ActivePicture.SavePng(BrightSky2Content.GetTexturePath(MapFilePath, ActivePicture.Name));
                    }
                }
            }
        }

        /// <summary>
        /// The #texanime entry of an IM3 bank (entries of 64 bytes from 16: the name, the offset at 36, the size at 52), or empty.
        /// </summary>
        private string ReadTextureAnimationText(byte[] ArrayBank)
        {
            const int EntrySize = 64;
            const int FirstEntry = 16;
            if (ReadText(ArrayBank, 0, 4) != "IM3")
            {
                return string.Empty;
            }

            int EntryCount = BitConverter.ToInt32(ArrayBank, 8);
            for (int E = 0; E < EntryCount; ++E)
            {
                int EntryOffset = FirstEntry + E * EntrySize;
                if (ReadText(ArrayBank, EntryOffset, 32) == TextureAnimationMember)
                {
                    return ReadText(ArrayBank, BitConverter.ToInt32(ArrayBank, EntryOffset + 36), BitConverter.ToInt32(ArrayBank, EntryOffset + 52)) + "\r\n";
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// The collision mesh of each floor's treasure box (tbox_a.mds of its tbox0.chr), beside the floor's map in Data.
        /// </summary>
        private string ImportTreasureBoxes()
        {
            int BoxCount = 0;
            foreach (string BoxPackPath in Directory.GetFiles(Path.Combine(UnpackedFolder, DungeonMapFolder), BrightSky2Content.TreasureBoxPackName,
                SearchOption.AllDirectories))
            {
                byte[] ArrayMesh = DarkCloudPack.GetMember(File.ReadAllBytes(BoxPackPath), BrightSky2Content.TreasureBoxCollisionName);
                if (ArrayMesh != null)
                {
                    string BoxFolder = Path.GetDirectoryName(GetRelativePath(BoxPackPath)).Replace('\\', '/');
                    WriteFile(BrightSky2Content.DataPath + BoxFolder + "/" + BrightSky2Content.TreasureBoxCollisionName, ArrayMesh);
                    ++BoxCount;
                }
            }

            return "Copied the collision of " + BoxCount + " floors' treasure boxes.";
        }

        /// <summary>
        /// Every entry that sounds of the banks the floor, Max and the monsters use, as Sounds/bank/se<n>.wav.
        /// </summary>
        private string ImportSoundBanks()
        {
            int SoundCount = 0;
            int BankCount = 0;
            List<string> ListMissingBank = new List<string>();
            foreach (string SoundBankPath in ListSoundBankPath)
            {
                string PackPath = Path.Combine(UnpackedFolder, SoundBankPath);
                if (!File.Exists(PackPath))
                {
                    ListMissingBank.Add(SoundBankPath);
                    continue;
                }

                string BankName = Path.GetFileNameWithoutExtension(SoundBankPath);
                DarkCloud2SoundBank Bank = new DarkCloud2SoundBank(File.ReadAllBytes(PackPath), BankName);
                SoundCount += Bank.Export(BrightSky2Content.SoundsPath + BankName, ShiftJis);
                ++BankCount;
            }

            string Report = "Wrote " + SoundCount + " sounds of " + BankCount + " sound banks into " + BrightSky2Content.SoundsPath + ".";
            if (ListMissingBank.Count > 0)
            {
                Report += " Banks not found: " + string.Join(", ", ListMissingBank) + ".";
            }

            return Report;
        }

        /// <summary>
        /// An effect's model and motions from its pack's info.cfg (MODEL and KEY lines), as CEffectScriptMan::BuildBase loads the pack.
        /// </summary>
        private void ReadEffectModel(string PackPath, MonsterEffect ActiveEffect)
        {
            string PackFilePath = Path.Combine(UnpackedFolder, PackPath);
            if (!File.Exists(PackFilePath))
            {
                return;
            }

            byte[] ArrayConfig = DarkCloudPack.GetMember(File.ReadAllBytes(PackFilePath), "info.cfg");
            if (ArrayConfig == null)
            {
                return;
            }

            string MeshName = Path.GetFileNameWithoutExtension(PackPath) + ".mds";
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(ArrayConfig)))
            {
                if (ActiveStatement.Tag == "MODEL")
                {
                    MeshName = ActiveStatement.GetText(0);
                }
                else if (ActiveStatement.Tag == "KEY")
                {
                    ActiveEffect.ListMotionName.Add(ActiveStatement.GetText(0));
                    ActiveEffect.ListMotion.Add(new MonsterMotion(ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2),
                        ActiveStatement.GetNumber(3) * TickRateRatio));
                }
            }

            ActiveEffect.ModelPath = PackPath + "__" + MeshName;
        }

        /// <summary>
        /// Every row of Damage_Param_Table as a hit.
        /// </summary>
        private List<ActionHit> ReadDamageTable(byte[] ArrayExecutable)
        {
            List<ActionHit> ListDamageHit = new List<ActionHit>();
            for (int R = 0; R < DamageTableRowCount; ++R)
            {
                int Offset = DamageTableOffset + R * DamageRowSize;
                if (Offset + DamageRowSize > ArrayExecutable.Length)
                {
                    break;
                }

                string Name = ReadText(ArrayExecutable, Offset, 16);
                if (Name == string.Empty)
                {
                    break;
                }

                ActionHit NewHit = new ActionHit();
                NewHit.Name = Name;
                NewHit.Shape = (sbyte)ArrayExecutable[Offset + 0x10];
                NewHit.Target = BitConverter.ToInt32(ArrayExecutable, Offset + 0x14);
                NewHit.Kind = (sbyte)ArrayExecutable[Offset + 0x18];
                NewHit.Damage = BitConverter.ToInt32(ArrayExecutable, Offset + 0x1C);
                NewHit.IsMultiHit = ArrayExecutable[Offset + 0x20] != 0;
                NewHit.Stagger = (sbyte)ArrayExecutable[Offset + 0x22];
                NewHit.GuardRate = BitConverter.ToInt16(ArrayExecutable, Offset + 0x24);
                NewHit.HitFlags = BitConverter.ToInt16(ArrayExecutable, Offset + 0x26);
                for (int E = 0; E < ActionHit.ElementCount; ++E)
                {
                    NewHit.ArrayElement[E] = BitConverter.ToInt16(ArrayExecutable, Offset + 0x2C + E * 2);
                }

                NewHit.Source = BitConverter.ToInt32(ArrayExecutable, Offset + 0x3C);
                NewHit.Status = BitConverter.ToInt32(ArrayExecutable, Offset + 0x40);
                NewHit.StunTime = BitConverter.ToInt16(ArrayExecutable, Offset + 0x44);
                NewHit.HitCount = BitConverter.ToInt16(ArrayExecutable, Offset + 0x46);
                ListDamageHit.Add(NewHit);
            }

            return ListDamageHit;
        }

        /// <summary>
        /// The hits of the damage table whose name is one of the script's strings (a whole string, ended by a zero byte).
        /// </summary>
        private void AddNamedHits(List<ActionHit> ListDamageHit, byte[] ArrayScript, List<ActionHit> ListHit)
        {
            foreach (ActionHit ActiveHit in ListDamageHit)
            {
                if (FindHit(ListHit, ActiveHit.Name) == null && HasString(ArrayScript, ShiftJis.GetBytes(ActiveHit.Name)))
                {
                    ListHit.Add(ActiveHit);
                }
            }
        }

        /// <summary>
        /// Every run of bytes between two zeros of a script, read as Shift-JIS: its strings among them.
        /// </summary>
        private Dictionary<string, bool> GetScriptTexts(byte[] ArrayScript)
        {
            Dictionary<string, bool> DicScriptText = new Dictionary<string, bool>();
            int Start = 0;
            for (int S = 0; S <= ArrayScript.Length; ++S)
            {
                if (S < ArrayScript.Length && ArrayScript[S] != 0)
                {
                    continue;
                }

                if (S > Start)
                {
                    DicScriptText[ShiftJis.GetString(ArrayScript, Start, S - Start)] = true;
                }

                Start = S + 1;
            }

            return DicScriptText;
        }

        private static bool HasString(byte[] ArrayScript, byte[] ArrayText)
        {
            for (int S = 0; S + ArrayText.Length < ArrayScript.Length; ++S)
            {
                if ((S > 0 && ArrayScript[S - 1] != 0) || ArrayScript[S + ArrayText.Length] != 0)
                {
                    continue;
                }

                bool IsSame = true;
                for (int T = 0; T < ArrayText.Length && IsSame; ++T)
                {
                    IsSame = ArrayScript[S + T] == ArrayText[T];
                }

                if (IsSame)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// DngMain's thrown or kicked random stone hits with 壷 (0x92D9) of the damage table (ColPrimMan.GetPrim then SetDamage), which no script names:
        /// every character who can lift or kick one carries it.
        /// </summary>
        private static void AddStoneHit(List<ActionHit> ListDamageHit, List<ActionHit> ListHit)
        {
            ActionHit StoneHit = FindHit(ListDamageHit, StoneHitName);
            if (StoneHit != null && FindHit(ListHit, StoneHitName) == null)
            {
                ListHit.Add(StoneHit);
            }
        }

        private static ActionHit FindHit(List<ActionHit> ListHit, string HitName)
        {
            foreach (ActionHit ActiveHit in ListHit)
            {
                if (ActiveHit.Name == HitName)
                {
                    return ActiveHit;
                }
            }

            return null;
        }

        /// <summary>
        /// An OBJECT_NAME2 line (_OBJECT_NAME2): its group, then frame names each followed by a size (0 when the line has only one frame and no size).
        /// </summary>
        private static void AddEntryObjects(GridMapStatement ActiveStatement, List<ActionEntryObject> ListEntryObject)
        {
            int Group = ActiveStatement.GetInteger(0);
            for (int A = 1; A < ActiveStatement.ListArgument.Count; A += 2)
            {
                float Size = 0f;
                if (A + 1 < ActiveStatement.ListArgument.Count)
                {
                    Size = ActiveStatement.GetNumber(A + 1);
                }

                ListEntryObject.Add(new ActionEntryObject(Group, ActiveStatement.GetText(A), Size));
            }
        }

        /// <summary>
        /// A zero-ended Shift-JIS text of the executable.
        /// </summary>
        private string ReadText(byte[] ArrayData, int Offset, int Length)
        {
            int End = Offset;
            while (End < Offset + Length && ArrayData[End] != 0)
            {
                ++End;
            }

            return ShiftJis.GetString(ArrayData, Offset, End - Offset);
        }

        /// <summary>
        /// The file name of an item's model (its COM line's tenth value, such as wm001), read again from the item table.
        /// </summary>
        private string GetWeaponFileName(int Item)
        {
            string ItemTableFilePath = Path.Combine(UnpackedFolder, ItemTablePath);
            if (!File.Exists(ItemTableFilePath))
            {
                return string.Empty;
            }

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(ItemTableFilePath))))
            {
                if (ActiveStatement.Tag == "COM" && ActiveStatement.GetInteger(0) == Item)
                {
                    return ActiveStatement.GetText(9);
                }
            }

            return string.Empty;
        }

        private string ImportSparePictures()
        {
            int PictureCount = 0;
            foreach (string BankPath in ArraySparePicturePath)
            {
                PictureCount += SavePictures(File.ReadAllBytes(Path.Combine(UnpackedFolder, BankPath)), BrightSky2Content.GetPictureBankFolder(BankPath));
            }

            return "Saved " + PictureCount + " second pictures of bosses.";
        }

        /// <summary>
        /// The pictures that move by themselves on the monsters and the ridepod's pieces (their fires, eyes and treads).
        /// </summary>
        private string ImportMovingPictures()
        {
            int PackCount = 0;
            string[] ArrayFolder = { MonsterFolder, RidepodFolder };
            foreach (string ActiveFolder in ArrayFolder)
            {
                foreach (string PackFilePath in Directory.GetFiles(Path.Combine(UnpackedFolder, ActiveFolder), "*" + BrightSky2Content.CharacterPackExtension))
                {
                    string PackPath = ActiveFolder + Path.GetFileName(PackFilePath);
                    ImportEventFaces(PackPath);
                    string PackName = PackPath.Substring(0, PackPath.Length - BrightSky2Content.CharacterPackExtension.Length);
                    if (File.Exists(BrightSky2Content.DataPath + PackName + BrightSky2Content.TextureAnimationEnd))
                    {
                        ++PackCount;
                    }
                }
            }

            return "Moving pictures of " + PackCount + " monsters and pieces of the ridepod.";
        }

        /// <summary>
        /// The sword trail's picture, saved as Textures/sweff.png.
        /// </summary>
        private string ImportSwordTrail()
        {
            string BankPath = Path.Combine(UnpackedFolder, SwordTrailBankPath);
            if (!File.Exists(BankPath))
            {
                return "No sword trail picture: " + SwordTrailBankPath + " is missing.";
            }

            foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(File.ReadAllBytes(BankPath)))
            {
                if (ActivePicture.Name == SwordTrailPictureName)
                {
                    ActivePicture.SavePng(BrightSky2Content.SwordTrailTexturePath);
                    return "Saved the sword trail picture as " + BrightSky2Content.SwordTrailTexturePath + ".";
                }
            }

            return "No sword trail picture: " + SwordTrailBankPath + " has no " + SwordTrailPictureName + ".";
        }

        /// <summary>
        /// The key frames the guard and death rules check, from the motions' own ranges.
        /// </summary>
        private static void SetKeyRange(PlayerCharacter Character, int GuardRaiseMotion, int GuardLowerMotion, int DeathMotion)
        {
            if (GuardRaiseMotion != PlayerCharacter.NoMotion)
            {
                Character.GuardRaiseKeyStart = Character.ListMotion[GuardRaiseMotion].Start;
                Character.GuardRaiseKeyEnd = Character.ListMotion[GuardRaiseMotion].End;
            }

            if (GuardLowerMotion != PlayerCharacter.NoMotion)
            {
                Character.GuardLowerKeyStart = Character.ListMotion[GuardLowerMotion].Start;
                Character.GuardLowerKeyEnd = Character.ListMotion[GuardLowerMotion].End;
            }

            if (DeathMotion != PlayerCharacter.NoMotion)
            {
                Character.DeathKeyStart = Character.ListMotion[DeathMotion].Start;
                Character.KnockedOutSoundKey = Character.ListMotion[DeathMotion].Start;
            }
        }

        private static int FindMotion(List<string> ListKeyName, string KeyName, List<string> ListMissingMotion)
        {
            int Motion = ListKeyName.IndexOf(KeyName);
            if (Motion < 0)
            {
                ListMissingMotion.Add(KeyName);
                return PlayerCharacter.NoMotion;
            }

            return Motion;
        }

        private string CopyModels()
        {
            if (!Directory.Exists(GltfFolder))
            {
                return "No models copied: export the models with the Dark Cloud 2 Explorer (Export Dark Cloud 2 Assets to GLB) and pick its glTF folder.";
            }

            int ModelCount = 0;
            List<string> ListMissingFolder = new List<string>();
            foreach (string ModelFolder in ArrayModelFolder)
            {
                string SourceFolder = Path.Combine(GltfFolder, ModelFolder);
                if (!Directory.Exists(SourceFolder))
                {
                    ListMissingFolder.Add(ModelFolder);
                    continue;
                }

                ModelCount += CopyModelFolder(SourceFolder);
            }

            ModelCount += CopyTownModels(ListMissingFolder);

            string WeaponFolder = Path.Combine(GltfFolder, BrightSky2Content.WeaponItemModelFolder);
            if (Directory.Exists(WeaponFolder))
            {
                foreach (string ModelPath in Directory.GetFiles(WeaponFolder, "*" + BrightSky2Content.ModelExtension))
                {
                    CopyFile(ModelPath, BrightSky2Content.ModelsPath + BrightSky2Content.WeaponItemModelFolder + Path.GetFileName(ModelPath));
                    ++ModelCount;
                }
            }
            else
            {
                ListMissingFolder.Add(BrightSky2Content.WeaponItemModelFolder);
            }

            string Report = "Copied " + ModelCount + " models into " + BrightSky2Content.ModelsPath + ".";
            if (ListMissingFolder.Count > 0)
            {
                Report += " The glTF export has no " + string.Join(", ", ListMissingFolder) + " folder.";
            }

            return Report;
        }

        private string GetRelativePath(string FilePath)
        {
            return Path.GetRelativePath(UnpackedFolder, FilePath).Replace('\\', '/');
        }

        private void AddEditedTables()
        {
            foreach (GridDungeon ActiveDungeon in GridDungeon.ArrayDungeon)
            {
                ListEditedTablePath.Add(BrightSky2Content.GetFloorTaskPath(ActiveDungeon.Number));
                ListEditedTablePath.Add(BrightSky2Content.GetFloorTitlePath(ActiveDungeon.Number));
                ListEditedTablePath.Add(BrightSky2Content.GetMonsterPlacePath(ActiveDungeon.Number));
                ListEditedTablePath.Add(BrightSky2Content.GetTreasureTablePath(ActiveDungeon.Number));
            }

            string MenuPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder;
            ListEditedTablePath.Add(MenuPath + DarkCloud2ItemFiles.ItemTableFile);
            ListEditedTablePath.Add(MenuPath + DarkCloud2ItemFiles.ItemNameFile);
            ListEditedTablePath.Add(MenuPath + DarkCloud2ItemFiles.ItemUseFile);
            ListEditedTablePath.Add(MenuPath + DarkCloud2ItemFiles.AttachmentFile);
            for (int C = DarkCloud2ShopFile.FirstChapter; C <= DarkCloud2ShopFile.LastChapter; ++C)
            {
                ListEditedTablePath.Add(DarkCloud2ShopFile.GetPath(C));
            }

            for (int V = 0; V < BrightSky2Content.ArrayVillagePartPath.Length; ++V)
            {
                ListEditedTablePath.Add(BrightSky2Content.DataPath + BrightSky2Content.ArrayVillagePartPath[V]);
                ListEditedTablePath.Add(BrightSky2Content.DataPath + BrightSky2Content.ArrayVillageLayoutPath[V]);
            }
        }

        /// <summary>
        /// Whether an editor changes the file: a table of theirs, or any text of the game.
        /// </summary>
        private bool IsEdited(string TargetPath)
        {
            return ListEditedTablePath.Contains(TargetPath) || TargetPath.EndsWith(BrightSky2Content.StoryTextEnd, StringComparison.Ordinal)
                || TargetPath.EndsWith(MessageExtension, StringComparison.Ordinal);
        }

        private void CopyFile(string SourcePath, string TargetPath)
        {
            if (IsEdited(TargetPath) && !Files.CanWrite(TargetPath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(TargetPath));
            File.Copy(SourcePath, TargetPath, true);
        }

        private void WriteFile(string TargetPath, byte[] ArrayData)
        {
            if (IsEdited(TargetPath) && !Files.CanWrite(TargetPath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(TargetPath));
            File.WriteAllBytes(TargetPath, ArrayData);
        }
    }
}
