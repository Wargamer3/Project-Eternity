using System;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where Bright Sky finds Dark Cloud 2's files once imported, apart from Dark Cloud's (BrightSkyContent) so both games' files can share names.
    /// Models keep the layout of the Dark Cloud 2 Explorer's glTF export, data files the layout of DATA.DAT. A pack inside a pack, such as a .pcp
    /// inside a map's .mpk, is a folder named after the outer pack, two underscores, then the inner pack.
    /// </summary>
    public static class BrightSky2Content
    {
        public const string ContentPath = "Content/Bright Sky 2/";
        public const string ModelsPath = "Content/Bright Sky 2/Models/";
        public const string DataPath = "Content/Bright Sky 2/Data/";
        public const string CharactersPath = "Content/Bright Sky 2/Characters/";
        public const string WeaponsPath = "Content/Bright Sky 2/Weapons/";

        /// <summary>
        /// The special powers of the weapons and the attachments.
        /// </summary>
        public const string WeaponEffectsPath = "Content/Bright Sky 2/Weapon Effects/";

        /// <summary>
        /// Monster files (.bsm), one to each row of base_monster_define, named after the monster's number (000.bsm for the Sewer Rat).
        /// </summary>
        public const string MonstersPath = "Content/Bright Sky 2/Monsters/";

        /// <summary>
        /// The folder of Monica's monster forms among the characters and among the weapons.
        /// </summary>
        public const string MonsterFormFolder = "Monster";
        /// <summary>
        /// The folder of Max's and Monica's motions with the melee weapons of another kind than their first one (Characters/Weapon Moves/Max 1.bsc).
        /// </summary>
        public const string WeaponMovesFolder = "Weapon Moves/";
        public const string TexturesPath = "Content/Bright Sky 2/Textures/";

        /// <summary>
        /// The sword trail's picture (sweff of dungeon/image/beffect_00.img), 128 x 128 in 64 x 32 cells, one to each weapon palette.
        /// </summary>
        public const string SwordTrailTexturePath = "Content/Bright Sky 2/Textures/sweff.png";

        /// <summary>
        /// The pictures of the texture blocks the dungeon's effects draw with: the system ones (effect00, effect01, effect02 of
        /// dungeon/articles/tex01_0.chr) in Textures/system, an effect's own picture file in Textures/eff_script/<file>, one PNG to each picture.
        /// </summary>
        public const string SystemTextureFolder = "system";
        public const string EffectTextureFolder = "eff_script/";

        /// <summary>
        /// The pictures of the maps' fires and of their glow, and the TEX_ANIME text that draws the flame.
        /// </summary>
        public const string FireEffectPath = "effect/fire";

        /// <summary>
        /// The pictures the grenades' and the laser beams' trails are drawn with (CRocketLauncherMan and CLaserGunMan::Initialize): Shell_kemuri
        /// of the grenade's own pack (Shell.img of dungeon/eff_script/Shell.chr) in Textures/eff_script/Shell, potbeam (potbeam.img of
        /// dungeon/articles/tex01_0.chr) in Textures/system.
        /// </summary>
        public const string GrenadeTrailTextureFolder = "eff_script/Shell";

        /// <summary>
        /// The HUD's pictures in Textures/interface: frame, frame2, status_icon and the icon cells (frame_basic.img of the English
        /// dungeon/articles/tex01_1.chr), itemicon and wepicon (img/allitem.img).
        /// </summary>
        public const string InterfaceTextureFolder = "interface";
        public const string FramePicture = "frame";
        public const string SecondFramePicture = "frame2";
        public const string StatusIconPicture = "status_icon";
        public const string ItemIconPicture = "itemicon";
        public const string WeaponIconPicture = "wepicon";

        /// <summary>
        /// The English message font (LoadFontTexture: meswin/FontTex_1_0.tm2) and the Shift-JIS code of each of its glyphs
        /// (LoadFontTblBin: meswin/fonttbl_1.bin, kept as the game has it).
        /// </summary>
        public const string FontPicture = "FontTex_1_0";
        public const string FontTablePath = "meswin/fonttbl_1.bin";

        /// <summary>
        /// The mini map's tiles (minimap1 of dungeon/minimap/<floor>.img) in Textures/minimap/<floor>.
        /// </summary>
        public const string MiniMapTextureFolder = "minimap/";

        /// <summary>
        /// The pickups' picture of each dungeon (keyetc of dungeon/articles/d0<n>etc.img, the fifth dungeon's d05f01etc.img under floor 16 and
        /// d05f02etc.img from it) in Textures/pickup/<file>.
        /// </summary>
        public const string PickupTextureFolder = "pickup/";
        public const string PickupPicture = "keyetc";
        public const string PickupBankFolder = "dungeon/articles/";
        public const int PickupSplitDungeon = 4;
        public const int PickupSplitFloor = 16;

        /// <summary>
        /// gatekey_index: the gate key item of each dungeon; the fifth dungeon's floors from 17 (counted from 0) take the Rope.
        /// </summary>
        public static readonly int[] ArrayGateKey = { 337, 339, 341, 342, 344, 348, 350 };
        public const int RopeDungeon = 4;
        public const int RopeFloor = 17;
        public const string MiniMapPicture = "minimap1";

        /// <summary>
        /// The item menu's pictures in Textures/menu (item0, makebrd and mtetc of the English item menu pack's item.img, mt0 and menueff0 of
        /// mb2.pac's edmenu.img, bg16 and mnmain of men0.pac's frametex.img) and its layout scripts in Data/menu (item.cfg and the common
        /// menu0.cfg, whose TD entries name the pictures' rectangles).
        /// </summary>
        public const string MenuTextureFolder = "menu";
        public const string MenuDataFolder = "menu/";
        public const string ItemMenuScriptName = "item.cfg";
        public const string CommonMenuScriptName = "menu0.cfg";
        public const string OptionMenuScriptName = "option.cfg";
        public const string WorldMapScriptName = "wldmap.cfg";

        /// <summary>
        /// The partner menu (CMenuChrCngMenu) of the English chrchg0.pac: its layout script in Data/menu and the pictures of its chr_bg.img
        /// (chr_bg, chr0) in Textures/menu, with the menu texts it shows (allmenu.mes of men0.pac, kept as the game has it).
        /// </summary>
        public const string PartnerMenuScriptName = "chrchg.cfg";
        public const string CharacterMenuPictureName = "chr0";
        public const string MenuMessageName = "allmenu.mes";

        /// <summary>
        /// The monster box's script and titles (menu/1/mosbox.pac: mosbox.cfg and menumos.mes, the titles by level and the forms' two attacks)
        /// in Data/menu, its class change's effect (the info.cfg of menu/eff/mos_chn.chr as mos_chn.cfg, its model in Models/menu/eff) and the
        /// sound banks of the class change (sp_045) and of the random circle's coin (sp_011).
        /// </summary>
        public const string MonsterBoxScriptName = "mosbox.cfg";
        public const string MonsterBoxMessageName = "menumos.mes";
        public const string ClassChangeEffectScriptName = "mos_chn.cfg";
        public const string ClassChangeEffectModelPath = "menu/eff/mos_chn.chr__mons_chaenge.mds";
        public const string ClassChangeSoundBank = "sp_045";
        public const string RandomCircleSoundBank = "sp_011";

        /// <summary>
        /// The improvement of weapons: the light of a build-up (menu/eff/buildup.chr), and the sounds of a Synth Sphere made and of one fused.
        /// </summary>
        public const string BuildUpEffectScriptName = "buildup.cfg";
        public const string BuildUpEffectModelPath = "menu/eff/buildup.chr__buildup.mds";
        public const string RepairEffectModelPath = "menu/eff/repair_powder.chr__repair_powder.mds";
        public const string SpectrumizeSoundBank = "sp_002";
        public const string FusionSoundBank = "sp_005";

        /// <summary>
        /// The village's building menu (CEditMenu): the forms of men0.pac's geo.cfg in Data/menu and the pictures of georama0.pac's g.img in
        /// Textures/menu (geo, geobg3, geoname, menudl).
        /// </summary>
        public const string VillageMenuScriptName = "geo.cfg";
        public const string VillageMenuPictureName = "geo";
        public const string VillageMenuBackPictureName = "geobg3";
        public const string VillageMenuTitlePictureName = "geoname";

        /// <summary>
        /// The shops' menu (CShopMenu): its forms, the shops' names and the goods and prices of each chapter in Data/menu, its picture and the trade
        /// board's in Textures/menu, the sound bank of a sale.
        /// </summary>
        public const string ShopMenuScriptName = "shop.cfg";
        public const string ShopNameFile = "shopname.mes";
        public const string ShopListFileStart = "shopusa";
        public const string ShopMenuPictureName = "shop";
        public const string TradeBoardPictureName = "makebrd";
        public const string ShopSoundBank = "SP_042";

        /// <summary>
        /// The invention menu (CMenuInvent): its forms, the recipes, the names of the ideas and the notes of the scoops in Data/menu, its pictures in
        /// Textures/menu, the camera's view in Textures/interface, Max in the menu with his motions, and the light over him.
        /// </summary>
        public const string InventionMenuScriptName = "invent.cfg";
        public const string MapTitlesPath = "map1.cfg";
        public const string InventionRecipeName = "inv6.lst";
        public const string InventionIdeaName = "neta2.lst";
        public const string ScoopNoteName = "scoop.cfg";
        public const string QuestNoteName = "quest1.cfg";
        public const string InventionPictureName = "inv0";
        public const string InventionSecondPictureName = "inv1";
        public const string InventionBackPictureName = "inv_bg";
        public const string InventionCloudPictureName = "fuki0";
        public const string InventionLightCloudPictureName = "fuki1";
        public const string ScoopMemoPictureName = "memonpc";
        public const string QuestMemoPictureName = "memoquest";
        public const string CameraViewPicture = "camera";
        public const string MenuCharacterFolder = "menu/chara4/";
        public const string InventionThinkPackPath = "menu/chara4/c01b_think.chr";
        public const string InventionSuccessPackPath = "menu/chara4/c01_success.chr";
        public const string InventionRegretPackPath = "menu/chara4/c01_regret.chr";
        public const string InventionFailurePackPath = "menu/chara4/c01_failure.chr";
        public const string PhotoMenuPackPath = "menu/chara4/c01b_menu.chr";
        public const string MonicaMenuPackPath = "menu/chara4/c02a_menu.chr";
        public const string MonicaMenuCostumeModelEnd = "__c02fuku1.chr__bo001.chr__ac000.chr";
        public const string PhotoMotionPackPath = "menu/chara4/c01_camera.chr";
        public static readonly string[] ArrayInventionPackPath = { InventionThinkPackPath, InventionSuccessPackPath, InventionRegretPackPath,
            InventionFailurePackPath, PhotoMenuPackPath, PhotoMotionPackPath, MonicaMenuPackPath };
        public const string MenuCostumeModelEnd = "__c01fuku3.chr__sh001.chr__ha001.chr";
        public const string PhotoCameraModelPath = "menu/chara4/camera.pac__camera.chr/camera.mds";
        public const string InventionEffectPackPath = "menu/inventsub.pac";
        public const string InventionSuccessLightPath = "menu/inventsub.pac__inv_ok.mds";
        public const string InventionFailureLightPath = "menu/inventsub.pac__inv_ng.mds";
        public const string InventionThinkSoundBank = "SP_003";
        public const string InventionFailureSoundBank = "SP_008";
        public const string InventionSuccessSoundBank = "SP_009";
        public const string InventionMakeSoundBank = "SP_001";

        /// <summary>
        /// The save menu's picture in Textures/menu, and the title's in Textures/title: its logo and its texts.
        /// </summary>
        public const string SaveMenuPictureName = "save";
        public const string TitleTextureFolder = "title";
        public const string TitleLogoPictureName = "chro";
        public const string TitleTextPictureName = "moji";
        public const string TitleAmbienceBank = "SR_600";
        public const string TitleSoundBank = "EV_600_000";

        /// <summary>
        /// What the party builds with (etc/gsys.pak): the shovel, the arm and the brush, whose info.cfg are in Data/etc and whose models are in
        /// Models/etc, the cone at the cursor, and the pictures of the building effects.
        /// </summary>
        public const string BuildFolder = "etc/";
        public const string ShovelPackPath = "etc/sukkopu.chr";
        public const string ArmPackPath = "etc/a_mu.chr";
        public const string BrushPackPath = "etc/hake.chr";
        public const string ConeModelPath = "etc/cone.mds";
        public const string BuildEffectPicture = "haichi_eff";

        /// <summary>
        /// The event system messages (meswin/sysmes_1.mes, MakeMesWin's buffer: 60 to 63 when a character falls) in Data/menu.
        /// </summary>
        public const string EventMessageName = "sysmes.mes";

        /// <summary>
        /// What the monsters of a dungeon say to Monica in their form (dungeon/msg/mostalk0_1.txt for the first: @param lines, one per placed monster).
        /// </summary>
        private const string MonsterTalkPathStart = "dungeon/msg/mostalk";

        /// <summary>
        /// The random circle's ring (event/dng/ring.chr, its info.cfg as ring.cfg in Data/event/dng) and the coin of event 1120 (randomcoin.chr),
        /// their models in Models/event/dng.
        /// </summary>
        public static readonly string[] ArrayRandomCirclePackPath = { "event/dng/ring.chr", "event/dng/randomcoin.chr" };
        public const string RandomCircleModelPath = "event/dng/ring.chr__ring_ef01.mds";
        public const string RandomCoinModelPath = "event/dng/randomcoin.chr__randomcoin.mds";
        public const string RandomCircleScriptPath = "event/dng/ring.cfg";

        /// <summary>
        /// The ring of the circles on the floor (ring_loop.chr of the dungeon pack dungeon/articles/pack01.chr, LoadPack in the dungeon's start):
        /// its model in Models and its info.cfg as Data/dungeon/articles/ring_loop.cfg.
        /// </summary>
        public const string FloorCirclePackPath = "dungeon/articles/pack01.chr";
        public const string FloorCircleMemberName = "ring_loop.chr";
        public const string FloorCircleModelPath = "dungeon/articles/pack01.chr__ring_loop.chr/ring_ef02.mds";
        public const string FloorCircleScriptPath = "dungeon/articles/ring_loop.cfg";

        /// <summary>
        /// The treasure boxes: each floor's box (tbox0.chr of its map folder: the box with its lid, and tbox_a.mds, its collision, kept in
        /// Data), the item table of each dungeon (tbox_d0<n>.cfg) and the red mark over a character by something to use (bikkuri_aka).
        /// </summary>
        public const string TreasureBoxPackName = "tbox0.chr";
        public const string TreasureBoxModelName = "tbox0.chr__tbox0.mds";
        public const string TreasureBoxShadowName = "tbox1.mds";
        public const string TreasureBoxCollisionName = "tbox_a.mds";
        public const string RedMarkModelPath = "dungeon/articles/pack01_1.chr__bikkuri_aka.mds";

        /// <summary>
        /// The models of event 1100 (a treasure box opened), the info.cfg of the ones that move as .cfg in Data: the light of an item got
        /// (itemget), the clown and its smoke, its hands' smoke, and the box of each hand.
        /// </summary>
        public static readonly string[] ArrayTreasureEventPackPath = { "effect/itemget.chr", "event/tbox/p00_41a.chr", "event/tbox/p00_27a_ex.chr",
            "event/tbox/p00_27a_ex_l.chr", "event/tbox/p00_27a_ex_r.chr" };
        public const string ItemGetModelPath = "effect/itemget.chr__itemget.mds";
        public const string ItemGetScriptPath = "effect/itemget.cfg";
        public const string ClownModelPath = "event/tbox/p00_41a.chr__p00_41a.mds";
        public const string ClownScriptPath = "event/tbox/p00_41a.cfg";
        public const string ClownSmokeModelPath = "event/tbox/p00_27a_ex.chr__p00_27a_ex.mds";
        public const string ClownSmokeScriptPath = "event/tbox/p00_27a_ex.cfg";
        public const string ClownLeftSmokeModelPath = "event/tbox/p00_27a_ex_l.chr__p00_27a_ex_l.mds";
        public const string ClownLeftSmokeScriptPath = "event/tbox/p00_27a_ex_l.cfg";
        public const string ClownRightSmokeModelPath = "event/tbox/p00_27a_ex_r.chr__p00_27a_ex_r.mds";
        public const string ClownRightSmokeScriptPath = "event/tbox/p00_27a_ex_r.cfg";
        public const string ClownLeftBoxModelPath = "event/tbox/l_box.chr__l_box.mds";
        public const string ClownRightBoxModelPath = "event/tbox/r_box.chr__r_box.mds";
        public const string ClownSoundBank = "sp_010";

        /// <summary>
        /// The dungeon's floors (menu/dngmap/dflr<n>.cfg: the time and the task of each floor's medals) and their English titles
        /// (menu/1/flrtitle<n>.txt), n the dungeon counted from 0, kept in Data/menu.
        /// </summary>
        public const string FloorTaskFileStart = "dflr";
        public const string FloorTitleFileStart = "flrtitle";

        /// <summary>
        /// The screen of a dungeon's map (menu/1/dmap<n>.pac): its messages in Data/menu and its pictures in Textures/dmap<n>, n counted from 0.
        /// </summary>
        public const string FloorMapMessageName = "systree.mes";
        public const string FloorMapPictureFolder = "dmap";

        /// <summary>
        /// The pictures of the Monster Notes (menu/1/memomos.pac).
        /// </summary>
        public const string MonsterBookTextureFolder = "memomos";

        /// <summary>
        /// A floor cleared (func_1c8c0): its English words (senmetu of dungeon/image/senmetsu/usa/finish.img) in Textures/event, and its jingle.
        /// </summary>
        public const string FloorClearBankPath = "dungeon/image/senmetsu/usa/finish.img";
        public const string EventTextureFolder = "event";

        /// <summary>
        /// The embers and the steam of Heim Rada (InitFirePowder, InitGeyserEffect).
        /// </summary>
        public const string EmberPicturePath = "effect/firerain.img";
        public const string EmberPicture = "firerain";
        public const string GeyserPicturePath = "effect/geyser.img";
        public const string GeyserPicture = "geyser_eff";
        public const string FloorClearPicture = "senmetu";
        public const string FloorClearSoundBank = "SP_000";

        /// <summary>
        /// What Max and Monica say then (SOUND.DAT's 8500160.wav and 8510170.wav), one entry to each character's number.
        /// </summary>
        public const string FloorClearVoiceBank = "FloorClearVoice";

        /// <summary>
        /// The motion packs the dungeon scripts load onto Max and Monica (_LOAD_MOTION: c01b_miss.chr, c01b_win.chr), by the character's model.
        /// </summary>
        public const string ExtraMotionFolder = "dungeon/chara/";
        private const string GeostoneMotionEnd = "_gio.chr";

        /// <summary>
        /// The motion packs of the dungeons' locked doors (c01d02gkey.chr), loaded the same way.
        /// </summary>
        public const string DoorMotionFolder = "event/dng_inout/";
        private const string WoodDoorMotionEnd = "d02gkey.chr";

        /// <summary>
        /// GetItemFilePath: the folders of the items' own models, and what follows a weapon's name (wep_t/wm001_item.chr); an arm or legs of the ridepod
        /// are among the weapons' under their own name.
        /// </summary>
        public const string ItemModelFolder = "item/";
        public const string WeaponItemModelFolder = "wep_t/";
        public const string WeaponItemSuffix = "_item";

        /// <summary>
        /// keydoor_key_index: the door key item of each dungeon (the third has none); the fifth dungeon's floors from 17 (counted from 0) take
        /// the White Wind Vase.
        /// </summary>
        public static readonly int[] ArrayDoorKey = { 338, 340, -1, 343, 346, 349, 351 };

        /// <summary>
        /// The command window's names (system.mes of meswin/usa, 5000 + the command) in Data/menu.
        /// </summary>
        public const string SystemMessageName = "system.mes";

        /// <summary>
        /// The English messages of the dungeons' events (dungeon/msg/d01_1.mes, d01_0 being the Japanese ones), such as its gate's.
        /// </summary>
        public const string DungeonMessagePath = "dungeon/msg/d01_1.mes";

        /// <summary>
        /// The story events: the end of the English scripts' names, of the dungeons (GridDungeon) as well as of the maps (FinishedRoom), and the folders of its scenes: the English subtitles (_1.txt), their pictures and the packs of their characters, whose
        /// info.cfg is written as Data/event/.../pack.cfg and the TEX_ANIME text of their picture banks as pack_texanime.cfg.
        /// </summary>
        public const string StoryScriptEnd = "_1.stb";
        public const string RoomEventExtension = ".cfg";
        public static readonly string[] ArrayStoryEventFolder = { "event/opening/p1", "event/opening/p2", "event/opening/p3", "event/opening/p4",
            "event/opening/p5", "event/opening/p6", "event/e00/e50",
            "event/e00/e70", "event/e00/e75", "event/e100/e103", "event/e100/e104", "event/e100/e107", "event/e100/e108",
            "event/e100/e110", "event/e100/e111", "event/helpreceiver", "event/e100/e101", "event/e100/e102", "event/e100/e105", "event/e100/e106",
            "event/e100/e109", "event/e200/e201", "event/e200/e202", "event/train/steam", TrainPersonFolder, "event/itemget_ev", "event/basic_evmot", "event/e200/e215",
            "event/e200/e220", "event/e200/e230", "event/e200/e235", "event/e200/e240", "event/e200/e245", "event/e200/e247", "event/e200/e253",
            "event/e200/e255", "event/e200/e256", "event/e200/e257", "event/e200/e260", "event/e600/e624",
            "event/e200/e203", "event/e200/e204", "event/e200/e205", "event/e200/e206", "event/e200/e207", "event/e200/e209", "event/e200/e212", "event/e500/e500",
            "event/e00/e80", "event/LM/e250r", "event/e200/e208", "event/e200/e250", "event/e200/e254", "event/e200/e270", "event/e200/e272", "event/e200/e275",
            "event/e200/e277", "event/e200/e280", "event/e200/e285", "event/e500/e522", "event/e500/e523", "event/time_gate/blue", "event/time_gate/red",
            "event/e300/e300", "event/e300/e302", "event/e300/e304", "event/e300/e305", "event/e300/e306", "event/e300/e307", "event/e300/e308", "event/e300/e312",
            "event/e300/e314", "event/e300/e315", "event/e300/e316", "event/e300/e317", "event/e300/e320", "event/e300/e324", "event/e300/e328", "event/e300/e330",
            "event/e300/e332", "event/e300/e336", "event/e300/e340", "event/e300/e344", "event/e300/e348", "event/e300/e352", "event/e300/e356", "event/e300/e360",
            "event/e300/e364", "event/e300/e368", "event/e300/e372", "event/e300/e376", "event/e600/e628", "event/e400/e424", "event/d03", "event/LM/mo_vs_gil2",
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
            "event/e800/e800", "event/e800/e804", "event/e800/e808", "event/e800/e812", "event/e800/e816", "event/e800/e820", "event/e800/e824",
            "event/e800/d07domari", "event/etc", "event/dng_inout" };

        /// <summary>
        /// The packs of an item's model, the ones the scenes hand over, the townspeople who stand in the scenes' maps and the sky of the day.
        /// </summary>
        public const string ItemPackFolder = "item/";
        public const string EquipmentPackFolder = "mainchr/";
        public const string RidepodPartPackFolder = "dungeon/robo/";
        public static readonly string[] ArrayStoryPackPath = { "item/helpreceiver.chr", "item/camera.chr", "item/d02gkey.chr", "chara/p01_03a.chr", "event/dng/g01_gkey.chr",
            "event/dng/key_star.chr", "event/dng_inout/d02nkey_h.chr", "event/dng_inout/kumonosu.chr", "dungeon/monster/e205e.chr", "dungeon/monster/b02a.chr",
            "dungeon/monster/b02a1.chr", "dungeon/monster/b02a2.chr", "dungeon/monster/b02a3.chr", "dungeon/monster/b02a4.chr", "dungeon/monster/b02a5.chr",
            "dungeon/monster/b02a6.chr", "dungeon/monster/b02a7.chr", "chara/b04a.chr", "event/nanahige/p02_07a.chr", "item/f_rod.chr", "chara/p00_31a.chr",
            "chara/p01_06a.chr", "chara/p01_07a.chr", ActionGeoStone.PackPath, "dungeon/chara/c01_gio.chr", "dungeon/chara/c02_gio.chr",
            "mainchr/wg001.chr", "mainchr/wg010.chr", "mainchr/wm001.chr", "mainchr/wm004.chr", "mainchr/ws001.chr", "mainchr/ws012.chr", "mainchr/ws042.chr", "mainchr/ws050.chr",
            "dungeon/robo/arm10.chr", SavePointPackPath, SaveBookPackPath, RedGatePackPath, RedGateLightPackPath, BlueGatePackPath, BlueGateLightPackPath,
            "dungeon/monster/e220a.chr", "dungeon/monster/e253e.chr", "dungeon/sphida/bball.chr",
            "dungeon/sphida/rball.chr", "dungeon/sphida/bgool.chr", "dungeon/sphida/bgool2.chr", "dungeon/sphida/rgool.chr", "dungeon/sphida/rgool2.chr",
            "dungeon/sphida/gool_end.chr", SphedaMotionPackPath, "event/dng_inout/c01d03gkey.chr", "event/dng_inout/c02d03gkey.chr", "dungeon/monster/b07a.chr",
            "dungeon/monster/e54e.chr", "dungeon/monster/e117e.chr", "dungeon/monster/e117f.chr", "dungeon/monster/e117g.chr", "dungeon/monster/e214e.chr",
            "dungeon/monster/e219e.chr", "dungeon/monster/e220e.chr", "dungeon/monster/e40e.chr", "event/dng_inout/magumarock.chr",
            "event/dng_inout/whitewind.chr", "event/dng_inout/c01d04gkey.chr", "event/dng_inout/c02d04gkey.chr", "event/dng_inout/c01d05gkey.chr",
            "event/dng_inout/c02d05gkey.chr", "dungeon/monster/e202d.chr", "dungeon/monster/e212d.chr", "dungeon/monster/e216d.chr" };

        /// <summary>
        /// The time gates of the villages and of their futures, each with the light under it.
        /// </summary>
        public const string RedGatePackPath = "effect/tg_maru_red.chr";
        public const string RedGateLightPackPath = "effect/tg_sita_red.chr";
        public const string BlueGatePackPath = "effect/tg_maru_blue.chr";
        public const string BlueGateLightPackPath = "effect/tg_sita_blue.chr";

        /// <summary>
        /// A save point: its circle and the book over it.
        /// </summary>
        public const string SavePointPackPath = "effect/savepoint.chr";
        public const string SaveBookPackPath = "effect/book.chr";

        /// <summary>
        /// The other people who can live in the village of Sindain.
        /// </summary>
        public static readonly string[] ArrayResidentPackPath = { "chara/p01_01a.chr", "chara/p01_02a.chr", "chara/p01_04a.chr", "chara/p01_05a.chr", "chara/p01_08a.chr",
            "chara/p01_09a.chr", "chara/p01_10a.chr", "chara/p01_11a.chr", "chara/p01_12a.chr", "chara/p01_13a.chr", "chara/p01_14a.chr", "chara/p01_15a.chr",
            "chara/p01_16a.chr", "chara/p01_17a.chr", "chara/p01_18a.chr", "chara/p01_25a.chr", "chara/p01_27a.chr", "chara/p01_29a.chr", "chara/p01_30a.chr",
            "chara/p01_31a.chr", "chara/p01_32a.chr", "chara/p00_13a.chr" };

        /// <summary>
        /// The people of Jurak Mall, of the Starlight Temple, of the Luna Lab, of the Gundorada Workshop and of Palm Brinks.
        /// </summary>
        public static readonly string[] ArrayMapPersonPackPath = { "chara/p03_01a.chr", "chara/p03_02a.chr", "chara/p03_03a.chr", "chara/p03_04a.chr", "chara/p00_19a.chr",
            "chara/p00_16a.chr", "chara/p03_07a.chr", "chara/p03_08a.chr", "chara/p03_37a.chr", "chara/p01_20a.chr", "chara/p00_25a.chr", "chara/p03_20a.chr", "chara/p03_22a.chr",
            "chara/p03_24a.chr", "chara/p03_38a.chr", "chara/p03_39a.chr", "chara/p03_11a.chr", "chara/p03_34a.chr", "chara/p03_35a.chr", "chara/p03_36a.chr",
            "chara/p00_32a.chr", "chara/p00_05a.chr", "chara/p00_29a.chr", "chara/p03_05a.chr", "chara/p03_06a.chr", "chara/p01_19a.chr", "chara/p01_21a.chr",
            "chara/p01_22a.chr", "chara/p01_23a.chr", "chara/p01_24a.chr", "chara/p01_26a.chr", "chara/p03_26a.chr", "chara/p03_27a.chr", "chara/p03_28a.chr",
            "chara/p03_30a.chr", "chara/p03_32a.chr", "chara/p03_33a.chr", "chara/p03_40a.chr", "chara/p03_42a.chr", "chara/p01_28a.chr" };

        /// <summary>
        /// The skies of the day, the evening, the night and the morning, and their suns and moon.
        /// </summary>
        public const string SkyExtension = ".sky";

        /// <summary>
        /// The sky of the maps that have none of their own.
        /// </summary>
        public const string DefaultSkyPath = "map/def" + SkyExtension;

        /// <summary>
        /// GetLoadMapInfo: the maps have other skies, with this at the end of their names, from one chapter to the other.
        /// </summary>
        private const string LateSkyEnd = "b";
        private const int FirstLateSkyChapter = 8;
        private const int LastLateSkyChapter = 9;
        public const string StoryTextEnd = "_1.txt";
        private const string TalkTextPathStart = "event/talk/npc_talk_c";

        /// <summary>
        /// The last chapter, the only one the party walks in Palm Brinks in.
        /// </summary>
        public const int FirstTalkTextChapter = 2;
        public const int LastTalkTextChapter = 8;
        public const string DefeatTextPath = "event/boss_btl_lose_1.txt";
        public const string DefeatPicturePath = "dungeon/image/gameover.img";

        /// <summary>
        /// The Spheda: its gauges' picture, the walls of the distortion the ball goes into and Max's swings.
        /// </summary>
        public const string SphedaFolder = "dungeon/sphida/";
        public const string SphedaPicturePath = "dungeon/sphida/eng_sphida_bar.img";
        public const string SphedaPicture = "sphida_bar";
        public const string SphedaCollisionPath = "dungeon/sphida/gool_a.mds";
        public const string SphedaMotionPackPath = "dungeon/sphida/c01_golf.chr";

        /// <summary>
        /// The nine holes of the title's extras: the pictures of their menu and the end of each dungeon's own script.
        /// </summary>
        public const string SphedaTourPicturePath = "menu/1/omake.img";
        public const string SphedaTourTextureFolder = "omake";
        public const string SphedaTourSheet = "omaketx";
        public const string SphedaTourTile = "mnbg";
        public const string SphedaTourHoleSheet = "omake_sfida";
        public const string SphedaTourScriptEnd = "_sfida";

        public const string TownspersonPackFolder = "chara/";

        /// <summary>
        /// The townspeople as they sit in the train: the folder of their packs, whose names start with a t.
        /// </summary>
        public const string TrainPersonFolder = "event/train";
        public const string TrainPersonPackStart = TrainPersonFolder + "/t";

        /// <summary>
        /// The parts of each village (gpi), its first layout and its river (cfg), and what the future asks of all of them (geo1.cfg).
        /// </summary>
        public static readonly string[] ArrayVillagePartPath =
        {
            "map/g/g01/g011.gpi", "map/g/g02/g021.gpi", "map/g/g03/g031.gpi", "map/g/g04/g041.gpi", "map/g/g05/g051.gpi"
        };
        public static readonly string[] ArrayVillageLayoutPath =
        {
            "map/g/g01/g01.cfg", "map/g/g02/g02.cfg", "map/g/g03/g03.cfg", "map/g/g04/g04.cfg", "map/g/g05/g05.cfg"
        };
        public const string VillageConditionPath = "geo1.cfg";

        /// <summary>
        /// The end of the names of the models that cut a hole in the ground of a village.
        /// </summary>
        public const string GroundMaskEnd = "_r-m.mds";

        /// <summary>
        /// The picture the scripts show as the party walks into a dungeon (_IMG_SET_NAME "logo_d01"), the first dungeon's being logo_d00.
        /// </summary>
        public const string DungeonTitleFolder = "dungeon/image/s_title/usa/";
        public const string DungeonTitleStart = "logo_d";
        public const string TextureAnimationEnd = "_texanime.cfg";

        /// <summary>
        /// Where the monsters and the ridepod's pieces are, whose pictures move by themselves.
        /// </summary>
        public const string FloorCharacterFolder = "dungeon/";

        private const string CostumePieceFolder = "costume/";
        private const string CostumePackFolder = "mainchr/";

        /// <summary>
        /// The Max inside the ridepod and the cap he wears, by the number of his clothes or of his hat.
        /// </summary>
        public const string RidepodDriverPartName = "mints";
        public const string RidepodCapPartName = "cap";

        /// <summary>
        /// GetItemFileName: once the seventh chapter is over, the clothes of Max and Monica (and the Max inside the ridepod) are the ones without their
        /// Atlamillia, whose names end with this.
        /// </summary>
        public const string LateClothesEnd = "t";
        public const string ClothesMenuSheetName = "fukusen";

        /// <summary>
        /// Monica's clothes at the castle, before she leaves it: the ones of a princess. The first scene there has a Monica of its own.
        /// </summary>
        public const string PrincessClothesName = "c02fuku4";
        public const string PrincessModelPath = "mainchr/c02_base0.chr" + PrincessCostumeModelEnd;
        public const string MonicaCastlePath = "event/e00/e50/c02_base_e50.chr";
        private const string PrincessCostumeModelEnd = "__c02a.mds__c02fuku4.chr__bo005.chr__ac005.chr";

        /// <summary>
        /// The Wrench Max takes to the circus: the model of the Battle Wrench, with a file of its own for its numbers.
        /// </summary>
        public const int CircusWrenchItem = 387;
        public const string CircusWrenchFileName = "wm001_circus";
        /// <summary>
        /// The packs whose export is used for a costume a scene gives no motions of its own.
        /// </summary>
        private const string MaxPlainCostumePath = "event/basic_evmot/mints_set.chr";
        private const string MonicaPlainCostumePath = "event/basic_evmot/monica_set.chr";

        private const string EventCostumeModelEnd = "__c01b.mds__c01fuku3.chr__sh001.chr__ha001.chr";
        private const string MonicaCostumeModelEnd = "__c02a.mds__c02fuku1.chr__bo001.chr__ac000.chr";

        /// <summary>
        /// Max's and Monica's models with all their clothes (_LOAD_CHARA), and the motions of most of their scenes.
        /// </summary>
        public const string MaxEventPath = "chara/c01_base.chr";
        public const string MonicaEventPath = "chara/c02_base.chr";
        public const string MaxFaceEventPath = "chara/c01_event.chr";

        /// <summary>
        /// The motions of their own packs, which come first in their event models; the ones after them there are the ones of the extra packs.
        /// </summary>
        private const int MaxMotionCount = 46;
        private const int MonicaMotionCount = 41;

        /// <summary>
        /// The story events' voices (SOUND.DAT's 1030010.wav), one entry to each line's number.
        /// </summary>
        public const string StoryVoiceBank = "StoryVoice";

        /// <summary>
        /// The sounds of the menus and of the messages.
        /// </summary>
        public const string SystemSoundBank = "SY_000";

        /// <summary>
        /// The base banks: the steps on each ground, the doors and the boxes of each place. snd2/MAP_index.txt gives a map the bank of the place its ambience is
        /// of: SR_231 of Balance Valley goes with BS_230.
        /// </summary>
        public const string BaseSoundBankStart = "BS_";
        public const string PalmBrinksBaseSoundBank = "BS_000";
        public const string CastleBaseSoundBank = "BS_051";
        public const string OpeningBaseSoundBank = "BS_001";
        private const string TrainBaseSoundBank = "BS_300";
        private const string GundorBaseSoundBank = "BS_150";
        private const string MoonPalaceBaseSoundBank = "BS_170";
        public static readonly string[] ArrayBaseSoundBank = { PalmBrinksBaseSoundBank, "BS_110", "BS_120", "BS_130", "BS_140", GundorBaseSoundBank, "BS_160",
            MoonPalaceBaseSoundBank, "BS_180", "BS_220", "BS_230", "BS_240", "BS_250", "BS_270", TrainBaseSoundBank };
        private const int AmbiencePlaceStart = 3;
        private const int AmbiencePlaceLength = 2;

        /// <summary>
        /// The quick change's strip (change_logo of the English img/esystem1.img, a 256 by 64 row for each character) in Textures/menu.
        /// </summary>
        public const string ChangeLogoPicture = "change_logo";

        /// <summary>
        /// The message windows' frames, their Yes and No and their hand (the English meswin/usa/gaiji.img) in Textures/interface.
        /// </summary>
        public const string WindowPicture = "gaiji";
        public const string GrenadeTrailPicture = "Shell_kemuri";
        public const string LaserTrailPicture = "potbeam";

        /// <summary>
        /// The laser beam's model, which the scene loads by its pack (dungeon/eff_script/rp_beam_s.chr).
        /// </summary>
        public const string LaserModelPath = "dungeon/eff_script/rp_beam_s.chr__rp_beam_s.mds";

        /// <summary>
        /// The lock-on diamond (cursor.mds of the English articles pack, which MainTextureInterface's dungeon load reads).
        /// </summary>
        public const string LockOnModelPath = "dungeon/articles/pack01_1.chr__cursor.mds";

        /// <summary>
        /// A model of the pack that BodyModelPath's model comes from (a body wearing clothes has more names after its own).
        /// </summary>
        public static string GetPackShadowPath(string BodyModelPath, string ShadowModelName)
        {
            return BodyModelPath.Substring(0, BodyModelPath.IndexOf(PackSeparator, StringComparison.Ordinal) + PackSeparator.Length) + ShadowModelName;
        }

        /// <summary>
        /// The shadow's model in the pack of a pair of the ridepod's legs: leg02s.mds for leg02.mds.
        /// </summary>
        public static string GetLegShadowName(string LegModelPath)
        {
            string LegName = LegModelPath.Substring(LegModelPath.IndexOf(PackSeparator, StringComparison.Ordinal) + PackSeparator.Length);
            return LegName.Insert(LegName.IndexOf('.'), "s");
        }

        /// <summary>
        /// What the people of the maps say in a chapter.
        /// </summary>
        /// <summary>
        /// The base bank that goes with an ambience.
        /// </summary>
        public static string GetBaseSoundBank(string AmbienceBank)
        {
            switch (AmbienceBank)
            {
                case "SR_050":
                    return PalmBrinksBaseSoundBank;

                case "SR_001":
                case "SR_002":
                case "SR_003":
                case "SR_005":
                    return OpeningBaseSoundBank;

                case "SR_051":
                    return MoonPalaceBaseSoundBank;

                case "SR_052":
                    return GundorBaseSoundBank;

                case "SR_310":
                case "SR_311":
                    return TrainBaseSoundBank;

                default:
                    return BaseSoundBankStart + AmbienceBank.Substring(AmbiencePlaceStart, AmbiencePlaceLength) + "0";
            }
        }

        public static string GetTalkTextPath(int Chapter)
        {
            return TalkTextPathStart + Chapter + StoryTextEnd;
        }

        public static string GetMonsterTalkPath(int DungeonNumber)
        {
            return MonsterTalkPathStart + (DungeonNumber - GridDungeon.FirstDungeon) + StoryTextEnd;
        }

        /// <summary>
        /// A head item, a pair of shoes or clothes of the party, with the skeleton it is worn on.
        /// </summary>
        public static string GetCostumePiecePath(string FileName)
        {
            return ModelsPath + CostumePieceFolder + FileName + ModelExtension;
        }

        /// <summary>
        /// Clothes of the party as the game names their pack, whose picture banks hold the faces that go with them.
        /// </summary>
        public static string GetClothesPath(string FileName)
        {
            return CostumePackFolder + FileName;
        }

        /// <summary>
        /// The end of a party member's event model name after its pack.
        /// </summary>
        public static string GetEventCostumeModelEnd(int CharacterNumber, bool IsPrincess)
        {
            if (IsPrincess)
            {
                return PrincessCostumeModelEnd;
            }

            if (CharacterNumber == ActionCharacter.CharacterMonica)
            {
                return MonicaCostumeModelEnd;
            }

            return EventCostumeModelEnd;
        }

        public static string GetPlainCostumeModelPath(int CharacterNumber, bool IsPrincess)
        {
            if (IsPrincess)
            {
                return PrincessModelPath;
            }

            if (CharacterNumber == ActionCharacter.CharacterMonica)
            {
                return MonicaPlainCostumePath + MonicaCostumeModelEnd;
            }

            return MaxPlainCostumePath + EventCostumeModelEnd;
        }

        /// <summary>
        /// _LOAD_EQUIP: the part of the model that holds the melee weapon (0) or the second one (1).
        /// </summary>
        public static string GetWeaponNode(int CharacterNumber, int Part)
        {
            if (CharacterNumber == ActionCharacter.CharacterMonica)
            {
                if (Part == 0)
                {
                    return "sword_hand";
                }

                return "wr";
            }

            if (Part == 0)
            {
                return "ef00";
            }

            return "gun_hand";
        }

        /// <summary>
        /// The file of a weapon's item, named after its model.
        /// </summary>
        public static string GetWeaponFileName(DarkCloud2ItemInfo Info)
        {
            if (Info.ItemNumber == CircusWrenchItem)
            {
                return CircusWrenchFileName;
            }

            return Info.FileName;
        }

        public static int GetEventMotionCount(int CharacterNumber)
        {
            if (CharacterNumber == ActionCharacter.CharacterMonica)
            {
                return MonicaMotionCount;
            }

            return MaxMotionCount;
        }

        /// <summary>
        /// Whether the import gave Max's and Monica's own models the motions of a pack.
        /// </summary>
        public static bool IsPartyMotionPack(string PackPath)
        {
            return (PackPath.StartsWith(ExtraMotionFolder, StringComparison.Ordinal) && !PackPath.EndsWith(GeostoneMotionEnd, StringComparison.Ordinal))
                || (PackPath.StartsWith(DoorMotionFolder, StringComparison.Ordinal) && PackPath.EndsWith(WoodDoorMotionEnd, StringComparison.Ordinal));
        }

        /// <summary>
        /// A thrown item's model (ItemBaseData: dungeon/articles/item01b.chr, one pack of each model), by its name.
        /// </summary>
        public static string GetThrowItemModelPath(string ModelName)
        {
            return "dungeon/articles/item01b.chr__" + ModelName + ".chr/" + ModelName + ".mds";
        }

        /// <summary>
        /// The sound banks (snd2/*/*.snd), one folder to each bank named after it (CH_000, EN_009, FG_000), with one WAV file to each entry of
        /// its .cfg that plays (se0.wav, se1.wav...), already at its default volume.
        /// </summary>
        public const string SoundsPath = "Content/Bright Sky 2/Sounds/";
        public const string ModelExtension = ".glb";
        public const string PictureExtension = ".png";
        public const string PackSeparator = "__";
        public const string MapExtension = ".map";
        public const string ModelPackExtension = ".mpk";
        public const string PackInfoName = "info.cfg";

        /// <summary>
        /// The extension of a character's or a part's pack (mainchr/c01_base2.chr, dungeon/robo/leg01.chr).
        /// </summary>
        public const string CharacterPackExtension = ".chr";
        public const string RoomScriptFolder = "dungeon/cfg_file/";
        public const string RoomScriptExtension = ".cfg";

        /// <summary>
        /// The folder of a pack inside a pack, such as map/d/d01/f01/d01f01.mpk__d01f01_0.pcp.
        /// </summary>
        public static string GetInnerPackPath(string PackPath, string InnerPackName)
        {
            return PackPath + "__" + InnerPackName;
        }

        /// <summary>
        /// The glTF export of a model of a .pcp, such as Models/map/d/d01/f01/d01f01.mpk__d01f01_0.pcp/d01d01_2-m.mds.glb.
        /// </summary>
        public static string GetInnerPackModelPath(string PackPath, string InnerPackName, string ModelName)
        {
            return ModelsPath + GetInnerPackPath(PackPath, InnerPackName) + "/" + ModelName + ModelExtension;
        }

        /// <summary>
        /// A file of a .pcp the import copies as it is, such as a collision mesh or the pack's info.cfg:
        /// Data/map/d/d01/f01/d01f01.mpk__d01f01_0.pcp/d01da01-a.mds.
        /// </summary>
        public static string GetInnerPackMemberPath(string PackPath, string InnerPackName, string MemberName)
        {
            return DataPath + GetInnerPackPath(PackPath, InnerPackName) + "/" + MemberName;
        }

        /// <summary>
        /// The character file of a member's motions with the melee weapons of an action code, relative to CharactersPath, without its extension.
        /// </summary>
        public static string GetWeaponMovesPath(string MemberName, int ActionCode)
        {
            return WeaponMovesFolder + MemberName + " " + ActionCode;
        }

        /// <summary>
        /// The glTF export of a model of a character pack, such as Models/dungeon/chara/c01_base.chr__c01b.mds.glb.
        /// </summary>
        public static string GetPackedModelPath(string PackPath, string ModelName)
        {
            return ModelsPath + PackPath + "__" + ModelName + ModelExtension;
        }

        /// <summary>
        /// The library map of a dungeon floor, such as Data/map/d/d01/f01/d01f01.map for map/d/d01/f01.
        /// </summary>
        public static string GetFloorMapPath(string FloorFolder, string FloorName)
        {
            return DataPath + FloorFolder + "/" + FloorName + MapExtension;
        }

        public static bool IsLateSkyShown(int Chapter)
        {
            return Chapter >= FirstLateSkyChapter && Chapter <= LastLateSkyChapter;
        }

        /// <summary>
        /// The sky of the last chapters beside another, such as map/g/g03/g03b.sky.
        /// </summary>
        public static string GetLateSkyPath(string SkyPath)
        {
            return SkyPath.Substring(0, SkyPath.Length - SkyExtension.Length) + LateSkyEnd + SkyExtension;
        }

        /// <summary>
        /// The script of a sky pack such as map/g/g03/g03.sky: Data/map/g/g03/g03.sky__info.cfg.
        /// </summary>
        public static string GetSkyScriptPath(string SkyPath)
        {
            return DataPath + SkyPath + PackSeparator + PackInfoName;
        }

        /// <summary>
        /// The model pack of a dungeon floor, such as map/d/d01/f01/d01f01.mpk, as the paths above take it.
        /// </summary>
        public static string GetFloorModelPackPath(string FloorFolder, string FloorName)
        {
            return FloorFolder + "/" + FloorName + ModelPackExtension;
        }

        /// <summary>
        /// The room script CAutoMapGen reads for a floor, such as Data/dungeon/cfg_file/d01f01.cfg.
        /// </summary>
        public static string GetRoomScriptPath(string RoomScriptName)
        {
            return DataPath + RoomScriptFolder + RoomScriptName + RoomScriptExtension;
        }

        public static string GetFloorTaskPath(int Dungeon)
        {
            return DataPath + MenuDataFolder + FloorTaskFileStart + (Dungeon - 1) + ".cfg";
        }

        public static string GetFloorTitlePath(int Dungeon)
        {
            return DataPath + MenuDataFolder + FloorTitleFileStart + (Dungeon - 1) + ".txt";
        }

        /// <summary>
        /// The folder of the pictures of a dungeon's map, its number counted from 0.
        /// </summary>
        public static string GetFloorMapTextureFolder(int DungeonIndex)
        {
            return FloorMapPictureFolder + DungeonIndex;
        }

        /// <summary>
        /// The spawn table of a dungeon (dungeon/cfg_file/mos_place&lt;dungeon - 1&gt;.cfg: FLS floor; FL number, param, ...; FLE;), such as
        /// Data/dungeon/cfg_file/mos_place0.cfg for the Underground Channel.
        /// </summary>
        public static string GetMonsterPlacePath(int Dungeon)
        {
            return DataPath + RoomScriptFolder + "mos_place" + (Dungeon - 1) + RoomScriptExtension;
        }

        /// <summary>
        /// The monster file of a monster number, such as Monsters/000.bsm.
        /// </summary>
        public static string GetMonsterPath(int Number)
        {
            return MonstersPath + Number.ToString("000") + Monster.FileExtension;
        }

        /// <summary>
        /// The character file and the weapon file of Monica's form as a monster of the base table (Characters/Monster/000.bsc and
        /// Weapons/Monster/000.bsw), both given relative to their folder.
        /// </summary>
        public static string GetMonsterFormPath(int MonsterNumber)
        {
            return MonsterFormFolder + "/" + MonsterNumber.ToString("000");
        }

        /// <summary>
        /// A picture of a texture block's folder, such as Textures/system/effect00.png.
        /// </summary>
        /// <summary>
        /// DngInit's stage picture file (d0<n>etc), by the dungeon's and the floor's index from 0.
        /// </summary>
        /// <summary>
        /// GetGateKeyIndex: the gate key of each dungeon (gatekey_index), the Rope from the fifth dungeon's eighteenth floor.
        /// </summary>
        public static int GetGateKey(int DungeonIndex, int FloorIndex)
        {
            if (DungeonIndex == RopeDungeon && FloorIndex >= RopeFloor)
            {
                return DarkCloud2ItemTable.ItemRope;
            }

            if (DungeonIndex >= 0 && DungeonIndex < ArrayGateKey.Length)
            {
                return ArrayGateKey[DungeonIndex];
            }

            return 0;
        }

        /// <summary>
        /// GetKeyDoorIndex: the door key of each dungeon, the White Wind Vase from the fifth dungeon's eighteenth floor.
        /// </summary>
        public static int GetDoorKey(int DungeonIndex, int FloorIndex)
        {
            if (DungeonIndex == RopeDungeon && FloorIndex >= RopeFloor)
            {
                return DarkCloud2ItemTable.ItemWhiteWindVase;
            }

            if (DungeonIndex >= 0 && DungeonIndex < ArrayDoorKey.Length)
            {
                return ArrayDoorKey[DungeonIndex];
            }

            return 0;
        }

        /// <summary>
        /// GetItemFilePath: the pack of the item's model, by what the item is used for.
        /// </summary>
        public static string GetItemPackPath(DarkCloud2ItemInfo Info)
        {
            string Folder = ItemPackFolder;
            if (Info.UsedType == DarkCloud2ItemInfo.UsedTypes.Weapon || Info.UsedType == DarkCloud2ItemInfo.UsedTypes.Costume)
            {
                Folder = EquipmentPackFolder;
            }
            else if (Info.UsedType == DarkCloud2ItemInfo.UsedTypes.RidepodPart)
            {
                Folder = RidepodPartPackFolder;
            }

            return Folder + Info.FileName + CharacterPackExtension;
        }

        /// <summary>
        /// GetItemFilePath: the item's own model, relative to Models without its extension, or an empty text when the import has none. A weapon's is
        /// among the weapons' (wep_t); the model inside may not bear its file's name.
        /// </summary>
        public static string GetItemModelPath(DarkCloud2ItemInfo Info)
        {
            string Folder = ItemModelFolder;
            string FileStart = Info.FileName + ".chr__";
            if (Info.UsedType == DarkCloud2ItemInfo.UsedTypes.Weapon)
            {
                Folder = WeaponItemModelFolder;
                FileStart = Info.FileName + WeaponItemSuffix + ".chr__";
            }
            else if (Info.Type == DarkCloud2ItemInfo.TypeRidepodArm || Info.Type == DarkCloud2ItemInfo.TypeRidepodLeg)
            {
                Folder = WeaponItemModelFolder;
            }

            if (Info.FileName == string.Empty || !Directory.Exists(ModelsPath + Folder))
            {
                return string.Empty;
            }

            string[] ArrayModelPath = Directory.GetFiles(ModelsPath + Folder, FileStart + "*" + ModelExtension);
            if (ArrayModelPath.Length == 0)
            {
                return string.Empty;
            }

            string ModelName = Path.GetFileName(ArrayModelPath[0]);
            return Folder + ModelName.Substring(0, ModelName.Length - ModelExtension.Length);
        }

        /// <summary>
        /// The item table of a dungeon's treasure boxes, such as Data/dungeon/cfg_file/tbox_d01.cfg.
        /// </summary>
        public static string GetTreasureTablePath(int Dungeon)
        {
            return DataPath + RoomScriptFolder + "tbox_d0" + Dungeon + RoomScriptExtension;
        }

        public static string GetPickupBankName(int DungeonIndex, int FloorIndex)
        {
            if (DungeonIndex != PickupSplitDungeon)
            {
                return "d0" + (DungeonIndex + 1) + "etc";
            }

            if (FloorIndex < PickupSplitFloor)
            {
                return "d05f01etc";
            }

            return "d05f02etc";
        }

        public static string GetTexturePath(string TextureFolder, string PictureName)
        {
            return TexturesPath + TextureFolder + "/" + PictureName + PictureExtension;
        }

        /// <summary>
        /// The texture folder of a picture bank with a folder of its own: its path without the extension.
        /// </summary>
        public static string GetPictureBankFolder(string BankPath)
        {
            return BankPath.Replace(".img", string.Empty);
        }

        /// <summary>
        /// The event boxes a finished map keeps beside its .map, such as Data/map/s/s06/s06.cfg.
        /// </summary>
        public static string GetRoomEventPath(string RoomFolder, string RoomName)
        {
            return DataPath + RoomFolder + "/" + RoomName + RoomEventExtension;
        }

        /// <summary>
        /// The WAV file of an entry of a sound bank, such as Sounds/FG_000/se28.wav.
        /// </summary>
        public static string GetSoundPath(string Bank, int SoundNumber)
        {
            return SoundsPath + Bank + "/se" + SoundNumber + ".wav";
        }
    }
}
