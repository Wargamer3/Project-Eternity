using System.IO;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// Copies the files the dungeons draw and read into Content/Bright Sky: the models of the Dark Cloud Explorer's glTF export
    /// (map parts, playable characters and their weapons, monsters, the dungeon packs' markers and box cameras, the event characters),
    /// and from DATA.DAT the floors' cfg files, the collision meshes of the map packs (walls and camera) and of the Atla balls, the monsters'
    /// scripts and the dungeons' event scripts.
    /// </summary>
    public class DarkCloudAssetCopy
    {
        private const string MonsterFolder = "dun/monstor/";
        private const string EventScriptFolder = "dun/script/";
        private const string EventScriptName = "event";
        private const string MapPackFolder = "dun/mpd_pack/";
        private const string CollisionMeshSuffix = "_a.mds";
        private const string CameraMeshSuffix = "_v.mds";
        /// <summary>
        /// How the explorer ends the name of the first of two members of a pack with the same name (e301p73a.mds in e301.chr).
        /// </summary>
        private const string FirstDuplicateSuffix = "__0" + BrightSkyContent.ModelExtension;
        private const string InteriorSceneExtension = ".scn";
        private const string InteriorConfigExtension = ".cfg";
        private const string InteriorMessageExtension = ".mes";

        private static readonly string[] ArrayModelFolder;

        private readonly string UnpackedFolder;
        private readonly string GltfFolder;

        /// <summary>
        /// The world map page's region maps (WorldMapPage.ModelFolder): commenu/a_usa/map/{region}.pac__w_map1N.mds.
        /// </summary>
        private const string WorldMapModelFolder = "commenu/a_usa/map";

        static DarkCloudAssetCopy()
        {
            ArrayModelFolder = new string[] { "dun/mpd_pack", "dun/mainchara", "dun/monstor", "dun/effect", "dun/item/main_wep", "dun/item/main_data", "dun/pack", "dun/ex",
                "dun/d01/event", "dun/d02/event", "dun/etc", "commenu/weapon", "commenu/effect", DarkCloudCharacters.MenuFigureFolder, "gedit/s97/chara", "gedit/s99/chara", "gedit/s87/chara",
                "gedit/s95/chara", "gedit/s34", "gedit/s35", "gedit/s09", "gedit/s79/chara", "gedit/s93/chara", "gedit/s92/chara", "gedit/s32", "gedit/e04", "gedit/system", "commenu/shopchara", "chara",
                WorldMapModelFolder, "dun/d05", "gedit/s90/chara", "gedit/s91/chara", "gedit/e05", "gedit/s13", "gedit/s31", "gedit/s27",
                "gedit/s38", "dun/d06", "gedit/s88/chara", "gedit/s77/chara", "gedit/s28", "gedit/s30", "gedit/s37", "gedit/s40", "gedit/s15", "gedit/s16",
                "gedit/s39", "gedit/s41", "gedit/s50", "gedit/s51", "gedit/s78/chara", "gedit/e01", "gedit/s98/chara", "gedit/e02", "gedit/s01", "gedit/s03", "gedit/s23",
                "gedit/s96/chara", "gedit/e03", "gedit/s25", "gedit/s29", "gedit/s33", "gedit/s36", "gedit/s04", "gedit/s14", "gedit/s24", "gedit/s12",
                "gedit/s11", "opdat", "titledat", "rmdat" };
        }

        /// <summary>
        /// GltfFolder is the folder the Explorer's "Export Dark Cloud Assets to GLB" writes (glTF beside DATA_unpacked).
        /// </summary>
        public DarkCloudAssetCopy(string UnpackedFolder, string GltfFolder)
        {
            this.UnpackedFolder = UnpackedFolder;
            this.GltfFolder = GltfFolder;
        }

        /// <summary>
        /// Copies everything and returns one report line per kind of file.
        /// </summary>
        public List<string> Copy()
        {
            List<string> ListReport = new List<string>();

            int ConfigCount = 0;
            string DungeonFolder = Path.Combine(UnpackedFolder, "dun");
            if (Directory.Exists(DungeonFolder))
            {
                foreach (string ConfigPath in Directory.GetFiles(DungeonFolder, "d??*.cfg"))
                {
                    CopyFile(ConfigPath, BrightSkyContent.DataPath + "dun/" + Path.GetFileName(ConfigPath));
                    ++ConfigCount;
                }
            }

            ListReport.Add("Copied " + ConfigCount + " dungeon map cfg files (random floors, fixed and boss maps) into " + BrightSkyContent.DataPath + ".");

            int CollisionMeshCount = 0;
            string MapPackSourceFolder = Path.Combine(UnpackedFolder, "dun", "mpd_pack");
            if (Directory.Exists(MapPackSourceFolder))
            {
                foreach (string MapPackPath in Directory.GetFiles(MapPackSourceFolder, "*.mpd"))
                {
                    CollisionMeshCount += CopyCollisionMeshes(MapPackPath);
                }
            }

            ListReport.Add("Copied " + CollisionMeshCount + " map collision and camera meshes into " + BrightSkyContent.DataPath + MapPackFolder + ".");

            //CreateCollision: every Atla ball blocks with atrcol.mds, which the game reads loose from dun/etc.
            string AtlaCollisionPath = Path.Combine(UnpackedFolder, DungeonAtlaBalls.CollisionMeshPath);
            if (File.Exists(AtlaCollisionPath))
            {
                CopyFile(AtlaCollisionPath, BrightSkyContent.DataPath + DungeonAtlaBalls.CollisionMeshPath);
                ListReport.Add("Copied the Atla collision mesh into " + BrightSkyContent.DataPath + DungeonAtlaBalls.CollisionMeshPath + ".");
            }
            else
            {
                ListReport.Add("No Atla collision mesh: " + AtlaCollisionPath + " is missing.");
            }

            int ScriptCount = 0;
            string MonsterSourceFolder = Path.Combine(UnpackedFolder, "dun", "monstor");
            if (Directory.Exists(MonsterSourceFolder))
            {
                foreach (string ScriptPath in Directory.GetFiles(MonsterSourceFolder, "*" + MonsterScript.FileExtension))
                {
                    //The search also finds longer extensions that start the same, such as the .stb__ leftovers.
                    if (Path.GetExtension(ScriptPath) == MonsterScript.FileExtension)
                    {
                        CopyFile(ScriptPath, BrightSkyContent.DataPath + MonsterFolder + Path.GetFileName(ScriptPath));
                        ++ScriptCount;
                    }
                }
            }

            ListReport.Add("Copied " + ScriptCount + " monster scripts into " + BrightSkyContent.DataPath + MonsterFolder + ".");

            int EventScriptCount = 0;
            string EventScriptSourceFolder = Path.Combine(UnpackedFolder, "dun", "script");
            if (Directory.Exists(EventScriptSourceFolder))
            {
                foreach (string DungeonScriptFolder in Directory.GetDirectories(EventScriptSourceFolder, "d0?"))
                {
                    string EventScriptPath = Path.Combine(DungeonScriptFolder, EventScriptName + MonsterScript.FileExtension);
                    if (File.Exists(EventScriptPath))
                    {
                        CopyFile(EventScriptPath, BrightSkyContent.DataPath + EventScriptFolder + Path.GetFileName(DungeonScriptFolder) + "/"
                            + EventScriptName + MonsterScript.FileExtension);
                        ++EventScriptCount;
                    }
                }
            }

            ListReport.Add("Copied " + EventScriptCount + " dungeon event scripts into " + BrightSkyContent.DataPath + EventScriptFolder + ".");

            //The scene maps the dungeons' scripts jump to (_MAP_JUMP), such as the church before the Ice Queen: their script, mapinfo.cfg, talk
            //messages and scene.scn (its parts' function records: object timers and placed sounds).
            int SceneMapCount = 0;
            int InteriorFileCount = 0;
            foreach (DungeonFloorSetup ActiveSetup in DungeonFloorSetup.CreateDungeons())
            {
                foreach (DungeonSceneMap ActiveSceneMap in ActiveSetup.ListSceneMap)
                {
                    string SceneScriptPath = Path.Combine(UnpackedFolder, ActiveSceneMap.EventScriptPath + MonsterScript.FileExtension);
                    string SceneConfigPath = Path.Combine(UnpackedFolder, ActiveSceneMap.ConfigPath);
                    if (!File.Exists(SceneScriptPath) || !File.Exists(SceneConfigPath))
                    {
                        ListReport.Add("No scene map " + ActiveSceneMap.Folder + ": its event script or " + DungeonSceneMap.ConfigName + " is missing.");
                        continue;
                    }

                    CopyFile(SceneScriptPath, BrightSkyContent.DataPath + ActiveSceneMap.EventScriptPath + MonsterScript.FileExtension);
                    CopyFile(SceneConfigPath, BrightSkyContent.DataPath + ActiveSceneMap.ConfigPath);
                    string TalkMessagePath = Path.Combine(UnpackedFolder, ActiveSceneMap.TalkMessagePath);
                    if (File.Exists(TalkMessagePath))
                    {
                        CopyFile(TalkMessagePath, BrightSkyContent.DataPath + ActiveSceneMap.TalkMessagePath);
                    }

                    string ScenePackPath = Path.Combine(UnpackedFolder, ActiveSceneMap.ScenePackPath);
                    if (File.Exists(ScenePackPath))
                    {
                        CopyFile(ScenePackPath, BrightSkyContent.DataPath + ActiveSceneMap.ScenePackPath);
                    }

                    // A town's start: the developer's layout of its parts (gdata0.edt).
                    string LayoutPath = Path.Combine(UnpackedFolder, ActiveSceneMap.LayoutPath);
                    if (ActiveSceneMap.Town != null && File.Exists(LayoutPath))
                    {
                        CopyFile(LayoutPath, BrightSkyContent.DataPath + ActiveSceneMap.LayoutPath);
                    }

                    // A map's houses (edit_in): each interior's scene.scn and cfg for every part of the day, its script and its messages, as a
                    // town's, Yellow Drops' (Osmond's place, s2201) or the King's house's story copy (s36, whose only way in is _GOTO_INTERIOR).
                    string InteriorFolder = Path.Combine(UnpackedFolder, ActiveSceneMap.Folder, DungeonSceneMap.InteriorFolder);
                    if (Directory.Exists(InteriorFolder))
                    {
                        foreach (string InteriorPath in Directory.GetFiles(InteriorFolder, "*", SearchOption.AllDirectories))
                        {
                            string Extension = Path.GetExtension(InteriorPath);
                            if (Extension == InteriorSceneExtension || Extension == InteriorConfigExtension || Extension == MonsterScript.FileExtension
                                || Extension == InteriorMessageExtension)
                            {
                                string RelativePath = Path.GetRelativePath(UnpackedFolder, InteriorPath).Replace('\\', '/');
                                CopyFile(InteriorPath, BrightSkyContent.DataPath + RelativePath);
                                ++InteriorFileCount;
                            }
                        }
                    }
                    ++SceneMapCount;
                }
            }

            ListReport.Add("Copied the event script, " + DungeonSceneMap.ConfigName + ", talk messages and " + DungeonSceneMap.ScenePackName + " of " + SceneMapCount + " scene maps into " + BrightSkyContent.DataPath + ".");
            ListReport.Add("Copied " + InteriorFileCount + " files of the towns' houses into " + BrightSkyContent.DataPath + ".");

            // The georama's system messages (editsys), whose 1000 + town * 100 + number are the villagers' names.
            string NameMessagePath = Path.Combine(UnpackedFolder, GeoramaVillagers.NameMessagePath);
            if (File.Exists(NameMessagePath))
            {
                CopyFile(NameMessagePath, BrightSkyContent.DataPath + GeoramaVillagers.NameMessagePath);
            }
            else
            {
                ListReport.Add("No villager names: " + GeoramaVillagers.NameMessagePath + " is missing.");
            }

            if (!Directory.Exists(GltfFolder))
            {
                ListReport.Add("No models copied: export the models with the Dark Cloud Explorer (Export Dark Cloud Assets to GLB) and pick its glTF folder.");
                return ListReport;
            }

            int ModelCount = 0;
            foreach (string ModelFolder in ArrayModelFolder)
            {
                string SourceFolder = Path.Combine(GltfFolder, ModelFolder);
                if (!Directory.Exists(SourceFolder))
                {
                    ListReport.Add("The glTF export has no " + ModelFolder + " folder.");
                    continue;
                }

                foreach (string ModelPath in Directory.GetFiles(SourceFolder, "*" + BrightSkyContent.ModelExtension, SearchOption.AllDirectories))
                {
                    string RelativePath = Path.GetRelativePath(GltfFolder, ModelPath).Replace('\\', '/');
                    CopyFile(ModelPath, BrightSkyContent.ModelsPath + GetGameModelPath(RelativePath));
                    ++ModelCount;
                }
            }

            DarkCloudMeadowSky.Recolor(BrightSkyContent.ModelsPath + DarkCloudMeadowSky.ModelPath);
            ListReport.Add("Copied " + ModelCount + " models into " + BrightSkyContent.ModelsPath + ".");
            return ListReport;
        }

        /// <summary>
        /// The path the game's data names a model by: the first of two members with the same name is the one the game finds.
        /// </summary>
        public static string GetGameModelPath(string RelativePath)
        {
            if (RelativePath.EndsWith(FirstDuplicateSuffix))
            {
                return RelativePath.Substring(0, RelativePath.Length - FirstDuplicateSuffix.Length) + BrightSkyContent.ModelExtension;
            }

            return RelativePath;
        }

        /// <summary>
        /// The collision meshes a map pack holds, each written to Data/dun/mpd_pack/pack name/member name: the _a.mds members its cfg's
        /// PT_COLS and DRANS_COLS lines name, which characters walk on, and the _v.mds members its PT_CAM lines name, which only the camera meets.
        /// </summary>
        private static int CopyCollisionMeshes(string MapPackPath)
        {
            int CollisionMeshCount = 0;
            byte[] ArrayPack = File.ReadAllBytes(MapPackPath);
            string TargetFolder = BrightSkyContent.DataPath + MapPackFolder + Path.GetFileName(MapPackPath) + "/";

            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
            {
                if (!MemberName.EndsWith(CollisionMeshSuffix) && !MemberName.EndsWith(CameraMeshSuffix))
                {
                    continue;
                }

                byte[] ArrayMember = DarkCloudPack.GetMember(ArrayPack, MemberName);
                if (ArrayMember == null)
                {
                    continue;
                }

                Directory.CreateDirectory(TargetFolder);
                File.WriteAllBytes(TargetFolder + MemberName, ArrayMember);
                ++CollisionMeshCount;
            }

            return CollisionMeshCount;
        }

        private static void CopyFile(string SourcePath, string TargetPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TargetPath));
            File.Copy(SourcePath, TargetPath, true);
        }
    }
}
