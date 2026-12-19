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
        public const string SwordTrailPictureName = "sweff";

        /// <summary>
        /// Where the party's weapon models are, relative to Models.
        /// </summary>
        private const string PartyWeaponFolder = "mainchr/";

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
        /// The row's drop_item (three s16 item numbers), after next_id.
        /// </summary>
        private const int MonsterDropItemOffset = 0xA0;

        /// <summary>
        /// BASE_MONSTER_TBL user_mons_id (s8): the transformation badge the monster leaves, -1 for none.
        /// </summary>
        private const int MonsterBadgeOffset = 0x54;
        private const int MonsterGiftTypeOffset = 0x44;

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
        /// (menu/1/men0.pac: menu0.cfg and frametex.img) and the pack of the menu boards (menu/mb2.pac: edmenu.img).
        /// </summary>
        public const string ItemMenuPackPath = "menu/1/itemmn0.pac";
        public const string CommonMenuPackPath = "menu/1/men0.pac";
        public const string MenuBoardPackPath = "menu/mb2.pac";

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
        /// The sound banks: the floor's base and battle banks (Underground Channel's row of snd2/MAP_index.txt), Max's bank with his Classic
        /// Gun and Monica's (GetCharacterSnd: CH_000, CH_020) and each monster's bank (snd2/mon/EN_nnn.snd, the table's sound_no at 0x48, none below 1).
        /// </summary>
        public const string SoundFolder = "snd2/";
        public const string BaseSoundBankPath = "snd2/bs/BS_110.snd";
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
        /// the event system messages (meswin/usa/sysmes.mes: "Your party was defeated.") and the monsters' talk (dungeon/msg/mostalk0_1.txt).
        /// </summary>
        public const string MonsterBoxPackPath = "menu/1/mosbox.pac";
        public const string ClassChangeEffectPackPath = "menu/eff/mos_chn.chr";
        public const string ClassChangeSoundBankPath = "snd2/sp/sp_045.snd";
        public const string RandomCircleSoundBankPath = "snd2/sp/sp_011.snd";
        public const string EventSystemMessagePath = "meswin/usa/sysmes.mes";
        public const string MonsterSoundFolder = "snd2/mon/";
        private const int MonsterSoundOffset = 0x48;

        private static readonly string[] ArrayModelFolder;

        private readonly string ExtractedFolder;
        private readonly string UnpackedFolder;
        private readonly string GltfFolder;
        private readonly Encoding ShiftJis;
        private readonly List<string> ListEffectName;
        private readonly List<int> ListEffectType;
        private readonly List<string> ListEffectFile;
        private readonly List<string> ListEffectScript;
        private readonly Dictionary<int, MonsterEffect> DicEffectByRow;
        private readonly Dictionary<int, byte[]> DicEffectScriptByRow;
        private readonly List<string> ListEffectTextureFile;
        private readonly List<string> ListSoundBankPath;

        /// <summary>
        /// The model number (WEP_SPE model_no) of each weapon the import wrote, by item.
        /// </summary>
        private readonly Dictionary<int, int> DicActionCodeByItem;

        static DarkCloud2Import()
        {
            ArrayModelFolder = new string[] { DungeonMapFolder, "dungeon/chara", "dungeon/monster", "dungeon/eff_script", "dungeon/articles", "mainchr",
                "dungeon/robo", "menu/eff", "event/dng" };
            ArraySystemTextureName = new string[] { "effect00", "effect01", "effect02" };
            // Max: ShotNormalGun's bullet and flash, GuardEffectSet, the foot effects of CheckFootEffect, the grenade's burst and model, the
            // laser's flash, the hits of his guns (ShotNormalGun, the machine gun of _SET_SHOT, ShotGrenadGun, ShotLaserGun), and the glow of
            // an item eaten or drunk (UsedItemAction's 通常回復), and a thrown item (EntryThrowItem's 手投げ爆弾).
            string[] ArrayMaxEffect = new string[] { "銃弾", "マズルフラッシュ", "ガードエフェクトＡ", "足砂煙", "足芝生", "足水パシャ", "ＹグレＨ", "ワイン樽弾",
                "ＹビームＨ", "通常回復", "手投げ爆弾" };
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
                ++MapCount;

                string ModelPackPath = Path.ChangeExtension(MapPath, BrightSky2Content.ModelPackExtension);
                if (File.Exists(ModelPackPath))
                {
                    MeshCount += CopyModelPack(ModelPackPath, ref PackCount);
                }
            }

            ListReport.Add("Copied " + MapCount + " dungeon maps into " + BrightSky2Content.DataPath + DungeonMapFolder + ".");
            ListReport.Add("Copied the info.cfg of " + PackCount + " model packs and " + MeshCount + " collision and camera meshes beside them.");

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
            ListSoundBankPath.Add(BaseSoundBankPath);
            ListSoundBankPath.Add(BattleSoundBankPath);
            ListSoundBankPath.Add(SystemSoundBankPath);
            ListSoundBankPath.Add(GateSoundBankPath);
            ListSoundBankPath.Add(ClassChangeSoundBankPath);
            ListSoundBankPath.Add(RandomCircleSoundBankPath);
            ReadEffectTable(ArrayExecutable);

            DicActionCodeByItem.Clear();
            foreach (DarkCloud2PartyMember ActiveMember in ArrayPartyMember)
            {
                ListReport.Add(ImportPartyWeapons(ActiveMember));
                ListReport.Add(ImportPartyMember(ActiveMember, ListDamageHit));
            }

            ListReport.Add(ImportRidepod(ListDamageHit));
            ListReport.Add(ImportRidepodVoices());

            ListReport.Add(ImportMonsters(ArrayExecutable, ListDamageHit));
            ListReport.Add(ImportMonsterForms(ArrayExecutable, ListDamageHit));
            ListReport.Add(ImportSwordTrail());
            ListReport.Add(ImportEffectTextures());
            ListReport.Add(ImportInterfacePictures());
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

                GridModelPack PackInfo = GridModelPack.Parse(Encoding.Latin1.GetString(ArrayPackInfo));
                foreach (KeyValuePair<string, int> ActiveModel in PackInfo.DicTypeByModelName)
                {
                    if (ActiveModel.Value != GridModelPack.TypeCollision && ActiveModel.Value != GridModelPack.TypeCamera)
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
        /// A character of the party from the dungeon pack of its starting melee weapon: its model (its MODEL line, wearing its starting
        /// equipment), its height (BODY_SIZE) and every KEY line as a motion, at Bright Sky's 60 ticks a second. The motions the dungeon plays
        /// are found by their names. It moves at _SET_MOVE_SPEED's default and has no water.
        /// </summary>
        private string ImportPartyMember(DarkCloud2PartyMember Member, List<ActionHit> ListDamageHit)
        {
            int ActionCode;
            if (!DicActionCodeByItem.TryGetValue(Member.MainWeaponItem, out ActionCode))
            {
                ActionCode = 0;
            }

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

            string CharacterPath = BrightSky2Content.CharactersPath + Member.Name + PlayerCharacter.FileExtension;
            Directory.CreateDirectory(Path.GetDirectoryName(CharacterPath));
            FileStream FS = new FileStream(CharacterPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
            NewCharacter.Save(BW);
            BW.Close();
            FS.Close();

            string Report = "Wrote " + CharacterPath + " with " + NewCharacter.ListMotion.Count + " motions, " + NewCharacter.ListHit.Count + " hits, " + NewCharacter.ListEffect.Count
                + " effects, " + NewCharacter.ListSoundCue.Count + " sound cues and the action script " + NewCharacter.ActionScriptPath + ".";
            if (ListMissingMotion.Count > 0)
            {
                Report += " Motions not found: " + string.Join(", ", ListMissingMotion) + ".";
            }

            return Report;
        }

        /// <summary>
        /// The ridepod as Characters/Ridepod.bsc (SetupMainUnit's USER_CHARA_ROBO and SetupRobo): its legs are the character (their pack's
        /// motions, size, entry objects and sounds), and the arm, the body, the Max inside, the back pack and Max's cap are its parts, hung
        /// from frames of the chain (the arm from the legs' "body" frame of the arm's offset, the body from the arm's "spine", Max from the
        /// body's "joint2", the pack from its "joint1", the cap from Max's "hat"; the arm's "ude" takes the place of its "arm" frame of the
        /// body's offset). From the RB_PARTS lines: its life is the pack's energy, its defence the body's, its move type the legs' and its
        /// attack type the arm's; the arm is its weapon (Weapons/Ridepod), with the arm's attack, durability and elements, and the energy pack
        /// its second weapon, for its icon. GetRoboPartsInfo
        /// picks the Max inside by the body's offset and Max's clothes (mints0 body offset, then a to f by the clothes' rank among his).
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
            NewCharacter.ListPart.Add(CreateStillPart("mints", RidepodFolder + GetRidepodDriverFileName(DicItemByNumber, BodyOffset), "joint2"));
            NewCharacter.ListPart.Add(CreateStillPart("bpack", RidepodFolder + PackFileName + BrightSky2Content.CharacterPackExtension, "joint1"));
            NewCharacter.ListPart.Add(CreateStillPart("cap", PartyWeaponFolder + ArrayPartyMember[0].HeadPackName, "hat"));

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
            Directory.CreateDirectory(Path.GetDirectoryName(CharacterPath));
            FileStream FS = new FileStream(CharacterPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
            NewCharacter.Save(BW);
            BW.Close();
            FS.Close();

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
        /// with its defence; an energy pack with its energy. The arms' and legs' models get a part choice with their pack's motions and sounds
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
                        PlayerCharacterPart DriverChoice = CreateStillPart("mints", RidepodFolder + GetRidepodDriverFileName(DicItemByNumber, Offset), "joint2");
                        DriverChoice.Offset = Offset;
                        ListPartChoice.Add(DriverChoice);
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
        /// CRoboVoiceSystem's lines from the streamed voices of SOUND.DAT (SOUND.HD3: 16-byte records of name offset, size, sector, sector
        /// count, then the names): each 8520xxx.wav as Sounds/RoboVoice/se&lt;xxx&gt;.wav.
        /// </summary>
        private string ImportRidepodVoices()
        {
            string IndexPath = Path.Combine(ExtractedFolder, "SOUND.HD3");
            string DataPath = Path.Combine(ExtractedFolder, "SOUND.DAT");
            if (!File.Exists(IndexPath) || !File.Exists(DataPath))
            {
                return "Ridepod voices not imported: SOUND.HD3 or SOUND.DAT is missing.";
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
                int VoiceNumber;
                if (!Name.StartsWith(RidepodVoiceStart, StringComparison.Ordinal) || Name.Length != 11
                    || !int.TryParse(Name.Substring(4, 3), out VoiceNumber))
                {
                    continue;
                }

                DataStream.Seek(Sector * 2048, SeekOrigin.Begin);
                byte[] ArrayVoice = DataReader.ReadBytes(Size);
                string VoicePath = BrightSky2Content.SoundsPath + RidepodVoiceBank + "/se" + VoiceNumber + ".wav";
                Directory.CreateDirectory(Path.GetDirectoryName(VoicePath));
                File.WriteAllBytes(VoicePath, ArrayVoice);
                ++VoiceCount;
            }

            DataReader.Close();
            DataStream.Close();
            return "Wrote " + VoiceCount + " ridepod voices to " + BrightSky2Content.SoundsPath + RidepodVoiceBank + ".";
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

        private static void SaveWeapon(Weapon SavedWeapon, string WeaponPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(WeaponPath));
            FileStream WeaponStream = new FileStream(WeaponPath, FileMode.Create, FileAccess.Write);
            BinaryWriter WeaponWriter = new BinaryWriter(WeaponStream, Encoding.UTF8);
            SavedWeapon.Save(WeaponWriter);
            WeaponWriter.Close();
            WeaponStream.Close();
        }

        /// <summary>
        /// GetRoboPartsInfo's pack of the Max inside the ridepod: mints0 (mints past offset 9) with the body's offset, then a to f by the rank of
        /// Max's starting clothes among the items of their COM type whose files start as theirs (c01fuku1 is a).
        /// </summary>
        private string GetRidepodDriverFileName(Dictionary<int, GridMapStatement> DicItemByNumber, int BodyOffset)
        {
            string ClothesFileName = Path.GetFileNameWithoutExtension(ArrayPartyMember[0].ClothesPackName);
            int ClothesItem = -1;
            int ClothesType = -1;
            foreach (KeyValuePair<int, GridMapStatement> ActiveItem in DicItemByNumber)
            {
                if (ActiveItem.Value.GetText(9) == ClothesFileName)
                {
                    ClothesItem = ActiveItem.Key;
                    ClothesType = ActiveItem.Value.GetInteger(1);
                }
            }

            int FirstClothesItem = ClothesItem;
            foreach (KeyValuePair<int, GridMapStatement> ActiveItem in DicItemByNumber)
            {
                if (ActiveItem.Value.GetInteger(1) == ClothesType && ActiveItem.Key < FirstClothesItem
                    && ActiveItem.Value.GetText(9).StartsWith(ClothesFileName.Substring(0, ClothesFileName.Length - 1)))
                {
                    FirstClothesItem = ActiveItem.Key;
                }
            }

            string FilePrefix = "mints0";
            if (BodyOffset >= 10)
            {
                FilePrefix = "mints";
            }

            return FilePrefix + BodyOffset + (char)('a' + ClothesItem - FirstClothesItem) + BrightSky2Content.CharacterPackExtension;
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

        /// <summary>
        /// A party member's weapons (Max's wrenches and guns, Monica's swords and armlets), as weapon files named after their models
        /// (Weapons/Max/wm001.bsw, Weapons/Monica/ws001.bsw...), the
        /// first item of each model only: from their COM line the model, the icon cell and the name of its message; from their weapon block WEP
        /// (WHP, ABS for the first level), WEP_ST (attack, durability), WEP_ST_L (highest attack), WEP_ST2 (the 8 element values), WEP_SPE
        /// (palette = the trail's cell, attack_type = what _GET_SHOT_TYPE reads, model_no = _GET_ACTION_CODE) and WEP_BUILD (the items it builds
        /// up into, kept when they are the member's weapons too).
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
            List<GridMapStatement> ListWeaponBuild = new List<GridMapStatement>();
            GridMapStatement WeaponSpecial = null;
            GridMapStatement WeaponBase = null;
            GridMapStatement WeaponStatus = null;
            GridMapStatement WeaponLimit = null;
            GridMapStatement WeaponElement = null;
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
                else if (ActiveStatement.Tag == "WEP_BUILD")
                {
                    ListWeaponSpecial.Add(WeaponSpecial);
                    ListWeaponBase.Add(WeaponBase);
                    ListWeaponStatus.Add(WeaponStatus);
                    ListWeaponLimit.Add(WeaponLimit);
                    ListWeaponElement.Add(WeaponElement);
                    ListWeaponBuild.Add(ActiveStatement);
                    WeaponSpecial = null;
                    WeaponBase = null;
                    WeaponStatus = null;
                    WeaponLimit = null;
                    WeaponElement = null;
                }
            }

            Dictionary<int, string> DicNameByMessage = ReadItemNames();

            // The items are taken in the order of their numbers, so the first item of a model names its file.
            List<int> ListItem = new List<int>(DicItemByNumber.Keys);
            ListItem.Sort();
            Dictionary<int, string> DicFileNameByItem = new Dictionary<int, string>();
            foreach (int ActiveItem in ListItem)
            {
                GridMapStatement ItemStatement = DicItemByNumber[ActiveItem];
                int ItemType = ItemStatement.GetInteger(1);
                string FileName = ItemStatement.GetText(9);
                bool IsMainWeapon = ItemType == Member.MainWeaponType && FileName.StartsWith(Member.MainWeaponModelStart);
                bool IsSubWeapon = ItemType == Member.SubWeaponType && FileName.StartsWith(Member.SubWeaponModelStart);
                if ((IsMainWeapon || IsSubWeapon) && !DicFileNameByItem.ContainsValue(FileName))
                {
                    DicFileNameByItem.Add(ActiveItem, FileName);
                }
            }

            int MainWeaponCount = 0;
            int SubWeaponCount = 0;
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
                    NewWeapon.Special = SpecialStatement.GetInteger(4);
                    if (SpecialStatement.ListArgument.Count >= 6)
                    {
                        NewWeapon.ShotType = SpecialStatement.GetInteger(5);
                        NewWeapon.LaserLook = GetLaserLook(NewWeapon.ShotType, ActiveItem);
                    }

                    if (SpecialStatement.ListArgument.Count >= 7)
                    {
                        NewWeapon.ActionCode = SpecialStatement.GetInteger(6);
                        DicActionCodeByItem[ActiveItem] = NewWeapon.ActionCode;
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
                }

                if (ListNumber >= 0 && ListNumber < ListWeaponElement.Count && ListWeaponElement[ListNumber] != null)
                {
                    for (int E = 0; E < ActionHit.ElementCount; ++E)
                    {
                        NewWeapon.ArrayElement[E] = ListWeaponElement[ListNumber].GetInteger(E);
                    }
                }

                string WeaponPath = BrightSky2Content.WeaponsPath + Member.Name + "/" + FileName + Weapon.FileExtension;
                Directory.CreateDirectory(Path.GetDirectoryName(WeaponPath));
                FileStream FS = new FileStream(WeaponPath, FileMode.Create, FileAccess.Write);
                BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
                NewWeapon.Save(BW);
                BW.Close();
                FS.Close();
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

                NewMonster.BadgeNumber = (sbyte)ArrayExecutable[Offset + MonsterBadgeOffset];
                NewMonster.GiftType = BitConverter.ToInt16(ArrayExecutable, Offset + MonsterGiftTypeOffset);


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

                string MonsterPath = BrightSky2Content.GetMonsterPath(NewMonster.Number);
                Directory.CreateDirectory(Path.GetDirectoryName(MonsterPath));
                FileStream FS = new FileStream(MonsterPath, FileMode.Create, FileAccess.Write);
                BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
                NewMonster.Save(BW);
                BW.Close();
                FS.Close();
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

                string CharacterPath = BrightSky2Content.CharactersPath + FormPath + PlayerCharacter.FileExtension;
                Directory.CreateDirectory(Path.GetDirectoryName(CharacterPath));
                FileStream FS = new FileStream(CharacterPath, FileMode.Create, FileAccess.Write);
                BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
                NewCharacter.Save(BW);
                BW.Close();
                FS.Close();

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
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + DarkCloud2ItemTable.ItemTableFile, File.ReadAllBytes(ItemTableFilePath));
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + DarkCloud2ItemTable.ItemNameFile, File.ReadAllBytes(ItemNameFilePath));
            }

            string ItemUseTableFilePath = Path.Combine(UnpackedFolder, ItemUseTablePath);
            if (File.Exists(ItemUseTableFilePath))
            {
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + DarkCloud2ItemTable.ItemUseFile, File.ReadAllBytes(ItemUseTableFilePath));
            }

            string TownspeopleFilePath = Path.Combine(UnpackedFolder, DarkCloud2Townspeople.FileName);
            if (File.Exists(TownspeopleFilePath))
            {
                WriteFile(BrightSky2Content.DataPath + DarkCloud2Townspeople.FileName, File.ReadAllBytes(TownspeopleFilePath));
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

            string MonsterTalkFilePath = Path.Combine(UnpackedFolder, BrightSky2Content.MonsterTalkPath);
            if (File.Exists(MonsterTalkFilePath))
            {
                WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MonsterTalkPath, File.ReadAllBytes(MonsterTalkFilePath));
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

            foreach (string CircleModelPath in BrightSky2Content.ArrayRandomCirclePackPath)
            {
                string CircleFilePath = Path.Combine(UnpackedFolder, CircleModelPath);
                if (File.Exists(CircleFilePath))
                {
                    byte[] ArrayCircleConfig = DarkCloudPack.GetMember(File.ReadAllBytes(CircleFilePath), "info.cfg");
                    if (ArrayCircleConfig != null)
                    {
                        WriteFile(BrightSky2Content.DataPath + Path.ChangeExtension(CircleModelPath, ".cfg"), ArrayCircleConfig);
                    }
                }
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
            string[] ArrayMenuPack = { ItemMenuPackPath, CommonMenuPackPath, MenuBoardPackPath, PartnerMenuPackPath, MonsterBoxPackPath };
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
                        || MemberName == BrightSky2Content.MonsterBoxScriptName || MemberName == BrightSky2Content.MonsterBoxMessageName)
                    {
                        WriteFile(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + MemberName, ArrayMember);
                        ++MenuScriptCount;
                    }
                    else if (MemberName == "item.img" || MemberName == "edmenu.img" || MemberName == "frametex.img" || MemberName == "chr_bg.img"
                        || MemberName == "mosbox.img")
                    {
                        MenuPictureCount += SavePictures(ArrayMember, BrightSky2Content.MenuTextureFolder);
                    }
                }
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

                foreach (string ModelPath in Directory.GetFiles(SourceFolder, "*" + BrightSky2Content.ModelExtension, SearchOption.AllDirectories))
                {
                    string RelativePath = Path.GetRelativePath(GltfFolder, ModelPath).Replace('\\', '/');
                    CopyFile(ModelPath, BrightSky2Content.ModelsPath + RelativePath);
                    ++ModelCount;
                }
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

        private static void CopyFile(string SourcePath, string TargetPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TargetPath));
            File.Copy(SourcePath, TargetPath, true);
        }

        private static void WriteFile(string TargetPath, byte[] ArrayData)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TargetPath));
            File.WriteAllBytes(TargetPath, ArrayData);
        }
    }
}
