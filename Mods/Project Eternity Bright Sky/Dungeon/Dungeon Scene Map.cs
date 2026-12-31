using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A map of the town editor a dungeon's script jumps to for a scene (_MAP_JUMP with its map and event number), such as the Shipwreck's
    /// map 45 (gedit/s34, the church before the Ice Queen): its scene.scn models drawn where they stand, its mapinfo.cfg lights, fog and
    /// background, and its own event script, whose program of the event number runs once the map is up. The scene leaves by a jump of its
    /// own, back to the dungeon's map on a floor (_SET_DUNGEON_FLOOR) or out of the dungeon.
    /// A town house's interior is one too (GotoInterior, EditInInit): gedit/e04/in/i04h01 for Chief Bonga's, its .scn, .cfg and models those
    /// of the hour's light (i04h01m by day and morning, i04h01e in the evening, i04h01n at night), its own event script, and the town's talk
    /// messages, which the interior keeps.
    /// </summary>
    public class DungeonSceneMap
    {
        /// <summary>
        /// No scene map (a boss floor without an arrival scene).
        /// </summary>
        public const int NoScene = 0;

        public const string ModelPrefix = "scene.scn__scene__";
        public const string ConfigName = "mapinfo.cfg";
        public const string ScenePackName = "scene.scn";
        public const string EventScriptName = "event";
        public const string PackedModelPackName = "mds.pak";
        public const string InteriorFolder = "in";
        private const string SceneStem = "scene";
        private const string SceneExtension = ".scn";
        private const string ConfigExtension = ".cfg";
        private const string ModelNameSeparator = "__";

        /// <summary>
        /// GotoInterior's file of each hour (EdGetTime: day, evening, night, morning).
        /// </summary>
        private static readonly string[] ArrayPeriodSuffix = { "m", "e", "n", "m" };

        /// <summary>
        /// What ends a scene model's name before its extension: "___" and the scene's offset in scene.scn, in hexadecimal.
        /// </summary>
        public const string SceneOffsetSeparator = "___";

        /// <summary>
        /// The talk messages' language: 1, English, the language of the scripts' own messages (the US release's s34talk_1.mes).
        /// </summary>
        public const int TalkLanguage = 1;

        /// <summary>
        /// The main character of the town maps (EdLoadMainChara("chara/c01d.chr", "info.cfg")): its motions 0 to 10, such as 5 and 6 for an
        /// item, stay under those a scene's cfg adds from 200.
        /// </summary>
        public const string MainCharacterPackPath = "chara/c01d.chr";
        public const string MainCharacterConfigName = "info.cfg";

        /// <summary>
        /// The map's number as the scripts give it to _MAP_JUMP, counted from 1 (MapJump takes one off).
        /// </summary>
        public readonly int MapNumber;

        /// <summary>
        /// The map's folder in the game's data, such as gedit/s34.
        /// </summary>
        public readonly string Folder;

        /// <summary>
        /// The objects of its models the scenes turn (_GET_OBJHDL then _SET_OBJHDL_ROT), by their name before "__".
        /// </summary>
        public readonly List<string> ListSwitchObjectName;

        /// <summary>
        /// A map the player walks on once no program runs (ED_MODE_WALK): its GROUND and BUILD parts are placed by name with their collision,
        /// whose ground kinds start the map's programs, as Muska Racka and the square before the Sun and Moon Temple (s32).
        /// </summary>
        public readonly bool IsWalkable;

        /// <summary>
        /// The town the player builds on this map (its georama), or null.
        /// </summary>
        public readonly GeoramaTown Town;

        /// <summary>
        /// The house's interior (i04h01), empty for a map.
        /// </summary>
        public readonly string InteriorName;

        /// <summary>
        /// The town map an interior is in, null for a map.
        /// </summary>
        public readonly DungeonSceneMap TownMap;

        /// <summary>
        /// The name its .scn and .cfg take: scene for a map, the interior and the hour's letter (i04h01m) for an interior.
        /// </summary>
        private readonly string FileStem;

        public DungeonSceneMap(int MapNumber, string Folder)
            : this(MapNumber, Folder, false, null)
        {
        }

        public DungeonSceneMap(int MapNumber, string Folder, bool IsWalkable, GeoramaTown Town)
        {
            this.MapNumber = MapNumber;
            this.Folder = Folder;
            this.IsWalkable = IsWalkable;
            this.Town = Town;
            ListSwitchObjectName = new List<string>();
            InteriorName = string.Empty;
            TownMap = null;
            FileStem = SceneStem;
        }

        /// <summary>
        /// The interior of a house of TownMap, as its files are at the hour Period (DungeonPartSet.GetTimePeriod).
        /// </summary>
        public DungeonSceneMap(DungeonSceneMap TownMap, string InteriorName, int Period)
        {
            MapNumber = TownMap.MapNumber;
            Folder = TownMap.Folder + "/" + InteriorFolder + "/" + InteriorName;
            IsWalkable = true;
            Town = null;
            ListSwitchObjectName = new List<string>();
            this.InteriorName = InteriorName;
            this.TownMap = TownMap;
            FileStem = InteriorName + GetPeriodSuffix(Period);
            // An interior of a map whose clock stands (Yellow Drops' s2201) has one set of files, without a letter.
            if (!File.Exists(BrightSkyContent.DataPath + Folder + "/" + FileStem + ConfigExtension)
                && File.Exists(BrightSkyContent.DataPath + Folder + "/" + InteriorName + ConfigExtension))
            {
                FileStem = InteriorName;
            }
        }

        public bool IsInterior
        {
            get
            {
                return TownMap != null;
            }
        }

        /// <summary>
        /// The letter of the interior's files at that hour.
        /// </summary>
        public static string GetPeriodSuffix(int Period)
        {
            if (Period < 0 || Period >= ArrayPeriodSuffix.Length)
            {
                return ArrayPeriodSuffix[0];
            }

            return ArrayPeriodSuffix[Period];
        }

        /// <summary>
        /// What the import's names of its scene models start with: scene.scn__scene__ for a map, i04h01m.scn__i04h01m__ for an interior.
        /// </summary>
        public string ModelNamePrefix
        {
            get
            {
                return FileStem + SceneExtension + ModelNameSeparator + FileStem + ModelNameSeparator;
            }
        }
        /// <summary>
        /// The developer's layout of the town's parts (gdata0.edt), the start of the town here.
        /// </summary>
        public string LayoutPath
        {
            get
            {
                return Folder + "/" + GeoramaTown.DeveloperLayoutName;
            }
        }

        /// <summary>
        /// A model of its pack mds.pak, such as the building grid (e04g01_0.mds).
        /// </summary>
        public string GetPackedModelPath(string MemberName)
        {
            return BrightSkyContent.GetPackedModelPath(Folder + "/" + PackedModelPackName, MemberName);
        }

        /// <summary>
        /// The scene model whose level of detail 0 starts at Offset in scene.scn (DungeonScenePart.ModelOffset), or an empty path.
        /// </summary>
        public static string FindModelPath(List<string> ListModelPath, long Offset)
        {
            foreach (string ModelPath in ListModelPath)
            {
                if (GetSceneOffset(ModelPath) == Offset)
                {
                    return ModelPath;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Its scene.scn as the game has it, for the function records of its parts (DungeonSceneFunction).
        /// </summary>
        public string ScenePackPath
        {
            get
            {
                return Folder + "/" + FileStem + SceneExtension;
            }
        }

        public string ConfigPath
        {
            get
            {
                if (IsInterior)
                {
                    return Folder + "/" + FileStem + ConfigExtension;
                }

                return Folder + "/" + ConfigName;
            }
        }

        /// <summary>
        /// The event script, without its extension, as MonsterScript takes it.
        /// </summary>
        public string EventScriptPath
        {
            get
            {
                return Folder + "/" + EventScriptName;
            }
        }

        /// <summary>
        /// Its talk messages (EditMapName + "talk_" + language + ".mes"), which the scenes' window 0 shows, such as gedit/s34/s34talk_1.mes.
        /// </summary>
        public string TalkMessagePath
        {
            get
            {
                if (IsInterior)
                {
                    return TownMap.TalkMessagePath;
                }

                return Folder + "/" + Path.GetFileName(Folder) + "talk_" + TalkLanguage + ".mes";
            }
        }

        /// <summary>
        /// The messages of its scenes in the game's language (LoadScript: the map's name, "_" and the language), such as gedit/e01/in/i01h06/i01h06_1.mes.
        /// They stand for those in its script, a first translation, which only the maps without the file show.
        /// </summary>
        public string EventMessagePath
        {
            get
            {
                return Folder + "/" + Path.GetFileName(Folder) + "_" + TalkLanguage + ".mes";
            }
        }

        /// <summary>
        /// The models of its scene.scn (the church, its roof and the snow outside for s34), each placed by its own nodes, in the order of
        /// their offsets in scene.scn: the order of its parts, which the cfg's GROUND lines place one after the other.
        /// </summary>
        public List<string> GetModelPaths()
        {
            List<string> ListModelPath = new List<string>();
            string ModelFolder = BrightSkyContent.ModelsPath + Folder;
            if (!Directory.Exists(ModelFolder))
            {
                return ListModelPath;
            }

            foreach (string ModelPath in Directory.GetFiles(ModelFolder, ModelNamePrefix + "*" + BrightSkyContent.ModelExtension))
            {
                ListModelPath.Add(ModelPath.Replace('\\', '/'));
            }

            ListModelPath.Sort(System.StringComparer.Ordinal);
            for (int M = 1; M < ListModelPath.Count; ++M)
            {
                string MovedPath = ListModelPath[M];
                long MovedOffset = GetSceneOffset(MovedPath);
                int Place = M;
                while (Place > 0 && GetSceneOffset(ListModelPath[Place - 1]) > MovedOffset)
                {
                    ListModelPath[Place] = ListModelPath[Place - 1];
                    --Place;
                }

                ListModelPath[Place] = MovedPath;
            }

            return ListModelPath;
        }

        /// <summary>
        /// The offset in scene.scn a scene model's name ends with (scene.scn__scene__obj55___92B80.glb), or long.MaxValue without one.
        /// </summary>
        public static long GetSceneOffset(string ModelPath)
        {
            string Name = Path.GetFileNameWithoutExtension(ModelPath);
            int SeparatorIndex = Name.LastIndexOf(SceneOffsetSeparator, System.StringComparison.Ordinal);
            long Offset;
            if (SeparatorIndex < 0 || !long.TryParse(Name.Substring(SeparatorIndex + SceneOffsetSeparator.Length), NumberStyles.HexNumber,
                CultureInfo.InvariantCulture, out Offset))
            {
                return long.MaxValue;
            }

            return Offset;
        }
    }
}
