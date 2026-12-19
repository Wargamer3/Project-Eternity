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
        /// Monster files (.bsm), one to each row of base_monster_define, named after the monster's number (000.bsm for the Sewer Rat).
        /// </summary>
        public const string MonstersPath = "Content/Bright Sky 2/Monsters/";

        /// <summary>
        /// The folder of Monica's monster forms among the characters and among the weapons.
        /// </summary>
        public const string MonsterFormFolder = "Monster";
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

        /// <summary>
        /// The partner menu (CMenuChrCngMenu) of the English chrchg0.pac: its layout script in Data/menu and the pictures of its chr_bg.img
        /// (chr_bg, chr0) in Textures/menu, with the menu texts it shows (allmenu.mes of men0.pac, kept as the game has it).
        /// </summary>
        public const string PartnerMenuScriptName = "chrchg.cfg";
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
        /// The event system messages (meswin/usa/sysmes.mes, MakeMesWin's buffer: 60 to 63 when a character falls) in Data/menu.
        /// </summary>
        public const string EventMessageName = "sysmes.mes";

        /// <summary>
        /// What the monsters of the first dungeon say to Monica in their form (dungeon/msg/mostalk0_1.txt: @param lines, one per placed monster).
        /// </summary>
        public const string MonsterTalkPath = "dungeon/msg/mostalk0_1.txt";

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
        /// The command window's names (system.mes of meswin/usa, 5000 + the command) in Data/menu.
        /// </summary>
        public const string SystemMessageName = "system.mes";

        /// <summary>
        /// The English messages of the first dungeon's events (dungeon/msg/d01_1.mes, d01_0 being the Japanese ones), such as its gate's.
        /// </summary>
        public const string DungeonMessagePath = "dungeon/msg/d01_1.mes";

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
            return TexturesPath + TextureFolder + "/" + PictureName + ".png";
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
