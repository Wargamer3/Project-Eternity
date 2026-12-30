using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The map parts of a dungeon floor, read from the game's own cfg (dun/dNNmain_X.cfg) the way TEIGIAnalyz reads it.
    /// Part N is the Nth DEF_PATS block; each PT_BASE line adds one model to the part, and its PT_COLS line names the collision mesh the game
    /// uses for it, with a turn of its own; its PT_CAM line names the mesh only the camera meets, with its own turn too.
    /// Each DRANS_PARTS line names a floor piece of Dran's floor, each DRANS_COLS line that piece's collision mesh.
    /// PT_FIRE (a torch) and PT_LIGHT (a glow) lines place the part's fires, six at most, a PT_WATER line gives it healing water (a rectangle
    /// at the height of its first corner) and a PT_HEAL_ZONE line a healing zone. AMBIENT and LIGHT_C lines light the characters.
    /// A FOG line (near, far, red, green, blue, far amount, near amount) fogs the parts and the characters (see ApplyFog), and BG_COL is the colour
    /// behind them. A back floor (lightingMode 1) reads the URA_AMBIENT, URA_LIGHT_C, URA_FOG and URA_BG_COL lines in their place.
    /// A PT_DRAW_FLAG line switches an object of the part's models off (OFF) or on as the floor starts.
    /// The MINIMAP_IMG line names the dungeon's mini map sheet, and each PT_BASE line's second number gives its part's first tile there.
    /// A town map's mapinfo.cfg (EdReadMapInfo) puts its lighting lines in twelve LIGHT_NO presets that the clock blends (see SetClock), places
    /// its scene parts with GROUND lines and names its sky layers with SKY and SUN lines (after a CD line), the sky's turning frames with the
    /// OBJ_ANIME lines under them. Those commands run over several lines: a line starting with a quote or a number goes on the one before.
    /// </summary>
    public class DungeonPartSet
    {
        private const float PartOffsetScale = 10f;
        private const int MaximumFireCount = 6;
        private const float FullFog = 255f;
        private const float FullColor = 255f;
        private const string BackFloorPrefix = "URA_";
        private static readonly string[] ArrayLightingCommand = { "AMBIENT", "LIGHT_C", "FOG", "BG_COL" };
        public const int LightPresetCount = 12;
        public const int SkyCount = 5;
        public const int MaximumBackgroundModelCount = 6;
        public const int SunCount = 4;
        public const int SkyBackIndex = 4;
        private const int GroundNameCount = 8;
        private const int ObjectAnimationRotation = 0;
        private const int ObjectAnimationLinear = 0;
        private const float ClockStartHour = 10f;
        private const float DayHours = 24f;
        private const float HoursPerPreset = 2f;
        private const int WaterSurfaceArgumentCount = 22;
        private const int MaximumWaterSurfaceCount = 4;
        public const int NoSoundSet = -1;
        public const int NoMusic = -1;

        /// <summary>
        /// How many MOTION_PARTS a map keeps.
        /// </summary>
        private const int MaximumMotionPartCount = 4;

        /// <summary>
        /// No PROJECTION line: the map keeps the projection it is drawn with.
        /// </summary>
        public const float NoProjection = 0f;

        // EdGetTime's hours of the clock and their numbers.
        public const int DayPeriod = 0;
        public const int EveningPeriod = 1;
        public const int NightPeriod = 2;
        public const int MorningPeriod = 3;
        public const int PeriodCount = 4;
        private const float DayStartClock = 11.5f;
        private const float EveningStartClock = 2.5f;
        private const float NightStartClock = 5.5f;
        private const float MorningStartClock = 8.5f;

        /// <summary>
        /// What a MAPJUMP names the interior of: the plot of the town part before it, or the last BUILD.
        /// </summary>
        private const int MapJumpOnBuild = -2;
        private const int MapJumpOnGround = -3;
        private const int People2ArgumentCount = 4;

        /// <summary>
        /// The commands that make a town part the current one, which a WATER_SURFACE line after them hangs off (now_parts_no).
        /// </summary>
        private static readonly string[] ArrayTownPartCommand = { "BLD_PARTS", "GRD_PARTS", "ROAD_PARTS", "RIVER_PARTS", "BRIDGE_PARTS", "LAKE_PARTS",
            "ON_RIVER_PARTS" };

        /// <summary>
        /// The ground each of those commands gives its plot's part (MapPartsSubtype), in the same order.
        /// </summary>
        private static readonly GeoramaMapInfo.PartSubtypes[] ArrayTownPartSubtype = { GeoramaMapInfo.PartSubtypes.None, GeoramaMapInfo.PartSubtypes.None,
            GeoramaMapInfo.PartSubtypes.Road, GeoramaMapInfo.PartSubtypes.River, GeoramaMapInfo.PartSubtypes.Bridge, GeoramaMapInfo.PartSubtypes.Lake,
            GeoramaMapInfo.PartSubtypes.OnRiver };
        private const int EditAreaArgumentCount = 9;
        private const int EditAreaRectArgumentCount = 6;
        private const int PartsInfoArgumentCount = 3;

        /// <summary>
        /// def_light: the first light's direction in each preset of a town whose clock runs (no TIME_STOP line), over its LIGHT_C line.
        /// </summary>
        private static readonly Vector3[] ArrayDefaultLightDirection =
        {
            new Vector3(0.47f, 0.79f, 0.46f), new Vector3(0f, 0.89f, 0.46f), new Vector3(-0.47f, 0.79f, 0.41f), new Vector3(-0.83f, 0.5f, 0.25f),
            new Vector3(-0.996f, 0.5f, 0.02f), new Vector3(-0.9f, 0.5f, 0.02f), new Vector3(0.55f, 0.5f, 0.38f), new Vector3(0f, 0.5f, 0.46f),
            new Vector3(-0.55f, 0.5f, 0.38f), new Vector3(0.9f, 0.5f, 0.02f), new Vector3(0.996f, 0.5f, 0.02f), new Vector3(0.83f, 0.5f, 0.25f),
        };

        public readonly List<List<DungeonPartModel>> ListPart;
        public readonly List<string> ListPartCollisionName;
        public readonly List<int> ListPartCollisionTurn;
        public readonly List<string> ListPartCameraName;
        public readonly List<int> ListPartCameraTurn;

        /// <summary>
        /// Each part's fires, in the part before it turns with its cell.
        /// </summary>
        public readonly List<List<DungeonFirePoint>> ListPartFire;
        public readonly List<bool> ListPartHasWater;
        public readonly List<float> ListPartWaterHeight;

        /// <summary>
        /// Each part's water (null when it has none) and healing zone (null when it has none).
        /// </summary>
        public readonly List<DungeonWaterArea> ListPartWater;
        public readonly List<DungeonHealZone> ListPartHealZone;

        /// <summary>
        /// The parts' PT_ROT and PT_SCALE: frames of their models that turn or swell each tick.
        /// </summary>
        public readonly List<DungeonFrameAnimation> ListFrameAnimation;
        private const float DegreesToRadians = MathHelper.Pi / 180f;
        public readonly List<string> ListPieceModelName;
        public readonly List<string> ListPieceCollisionName;

        /// <summary>
        /// Each part's first mini map tile (the second number of its last PT_BASE line, direction_offset): the cell's quarter turns are added
        /// to it to pick the 16 x 16 tile of the dungeon's mini map sheet.
        /// </summary>
        public readonly List<int> ListPartMapTile;

        /// <summary>
        /// Each part's event places (PT_MARKER and PT_HIT_MARKER), frames of its collision mesh, as its lines declare them.
        /// </summary>
        public readonly List<List<DungeonMapMarker>> ListPartMarker;

        /// <summary>
        /// Each part's objects that its PT_DRAW_FLAG lines switch off as the floor starts.
        /// </summary>
        public readonly List<List<string>> ListPartHiddenObjectName;

        /// <summary>
        /// The map's own characters (PT_NPC lines), the first line of each number kept as SetNPC keeps it.
        /// </summary>
        public readonly List<DungeonPartNpc> ListNpc;

        /// <summary>
        /// The colour behind the floor (MGSetBGColor), black without a BG_COL line.
        /// </summary>
        public Color BackgroundColor;

        /// <summary>
        /// The mini map sheet the MINIMAP_IMG line names, without its extension (minimap1 for the Divine Beast Cave); empty without one.
        /// </summary>
        public string MiniMapName;
        public bool HasFog;

        /// <summary>
        /// What of a town is blurred (DOF).
        /// </summary>
        public readonly DungeonDepthOfField DepthOfField;

        /// <summary>
        /// The fog's two depths and what of the model shows at each (255 all of it, 0 only the fog colour), as MGSetFogParm takes them.
        /// </summary>
        public float FogNear;
        public float FogFar;
        public float FogNearAmount;
        public float FogFarAmount;
        public Vector3 FogColor;

        /// <summary>
        /// How many times farther the fog's two depths stand: EdSetLightParam puts them at ten times in a town's building mode.
        /// </summary>
        public float FogDepthScale;
        public const float EditFogDepthScale = 10f;
        public readonly DungeonLighting Lighting;

        /// <summary>
        /// A town map's WIND, which its characters' cloths sway in: a way and a speed.
        /// </summary>
        public Vector3 WindDirection;
        public float WindVelocity;

        /// <summary>
        /// A town map's light presets (LIGHT_NO 1 to 12), whether its cfg has any, whether its clock stands still (TIME_STOP) and the clock
        /// the lights were last set for (0 to 12, two hours a step from 10:00).
        /// </summary>
        public readonly DungeonLightPreset[] ArrayLightPreset;
        public bool HasLightPresets;
        public bool IsTimeStopped;
        public float Clock;

        /// <summary>
        /// BG_COL2, the colour at the foot of the sky back.
        /// </summary>
        public Color BackgroundColor2;

        /// <summary>
        /// The GROUND lines, in the cfg's order.
        /// </summary>
        public readonly List<DungeonGroundPlace> ListGround;

        /// <summary>
        /// The interior a GROUND line's door opens on (CommandMAPJUMP after it: the map object's event point), empty for none, as Yellow Drops'
        /// houses (s1316 to Osmond's s2201).
        /// </summary>
        public readonly List<string> ListGroundInterior;

        /// <summary>
        /// Every MAPJUMP of each GROUND line, with its ENTRANCE: Norune's e01g02 leads to "dungeon".
        /// </summary>
        public readonly List<List<DungeonMapJump>> ListGroundMapJump;

        /// <summary>
        /// The map's fixed objects in cfg order (PlaceMapObject's map_objects, the index _HOBJ_FIXPARTS names): each GROUND, BUILD and WATER line
        /// with its kind (category_no: 1 ground, 2 building, 0x15 water, which only DrawWater draws), as Matataki's waterfall and pond.
        /// </summary>
        public readonly List<DungeonGroundPlace> ListFixedPlace;
        public readonly List<int> ListFixedKind;
        public const int FixedGroundKind = 1;
        public const int FixedBuildKind = 2;
        public const int FixedWaterKind = 0x15;

        /// <summary>
        /// The SKY layers 1 to 5 (the fifth the sky back) and the SUN layers 1 to 4 (the last the moon), as paths in the game's data with the
        /// CD folder before them; empty where the cfg names none.
        /// </summary>
        public readonly string[] ArraySkyPath;
        public readonly string[] ArraySunPath;
        public readonly List<DungeonSkyTurn> ListSkyTurn;

        /// <summary>
        /// BG_MODEL (TEIGI_BG_MODEL, the Moon Sea's sky, stars and land): models of the map's pack drawn around the camera before the map, at
        /// most six. DUMMY_MODEL: the scenery models buildDummyModel lays in empty cells (1, 2 and 3 cells wide). VIEWLEVEL (draw_dist_scale):
        /// how far, in cells past one, a dummy model shows.
        /// </summary>
        public readonly List<string> ListBackgroundModelName;
        public readonly List<string> ListDummyModelName;
        public float ViewLevel;

        /// <summary>
        /// SKY_FOLLOW: the axes along which the sky follows the camera, X and Z by default.
        /// </summary>
        public readonly bool[] ArraySkyFollow;

        /// <summary>
        /// The WATER_SURFACE lines with their WATER_SHAKE lines; EdLoadMap builds the first four.
        /// </summary>
        public readonly List<DungeonWaterSurfaceInfo> ListWaterSurface;

        /// <summary>
        /// The MOTION_PARTS lines, at most four (EDIT_MOTION_PARTS_INFO).
        /// </summary>
        public readonly List<DungeonMotionPart> ListMotionPart;

        /// <summary>
        /// SHADOW_LEVEL: how many times a town map's parts are gone through for their shadows (0 to 2), up to which depth of the view for each,
        /// and how much of the picture each takes away, in 128ths; what a map without the line has is set first.
        /// </summary>
        public int ShadowLevel;
        public float ShadowNear;
        public float ShadowFar;
        public int ShadowNearShade;
        public int ShadowFarShade;
        public const int DefaultShadowLevel = 2;
        public const float DefaultShadowNear = 320f;
        public const float DefaultShadowFar = 740f;
        public const int DefaultShadowNearShade = 0x34;
        public const int DefaultShadowFarShade = 0x20;

        /// <summary>
        /// SOUND_SET, the sound set a town map loads (sound/set/sndN.snd), -1 keeping the one loaded; BGM_NO, its music (sound/bgm/bgmN.snd),
        /// -1 for none.
        /// </summary>
        public int SoundSetNumber;
        public int MusicNumber;

        /// <summary>
        /// SE_AMBIENT_OFF: the map's sound set plays no ambience of the hour.
        /// </summary>
        public bool IsAmbientOff;

        /// <summary>
        /// An interior's PROJECTION (MGSetRenderInfo, 450 in Chief Bonga's house), or NoProjection.
        /// </summary>
        public float Projection;

        /// <summary>
        /// A town's georama lines (EDITAREA, EDITAREA_RECT, the plots' parts, PARTS_INFO, ROAD and BUILD); no grid on any other map.
        /// </summary>
        public readonly GeoramaMapInfo Georama;

        public DungeonPartSet(string ConfigPath) : this(ConfigPath, false)
        {
        }

        /// <summary>
        /// The parts of the cfg, lit as a back floor's when IsBackFloor.
        /// </summary>
        public DungeonPartSet(string ConfigPath, bool IsBackFloor)
        {
            ShadowLevel = DefaultShadowLevel;
            ShadowNear = DefaultShadowNear;
            ShadowFar = DefaultShadowFar;
            ShadowNearShade = DefaultShadowNearShade;
            ShadowFarShade = DefaultShadowFarShade;
            ListPart = new List<List<DungeonPartModel>>();
            ListPartCollisionName = new List<string>();
            ListPartCollisionTurn = new List<int>();
            ListPartCameraName = new List<string>();
            ListPartCameraTurn = new List<int>();
            ListPartFire = new List<List<DungeonFirePoint>>();
            ListPartHasWater = new List<bool>();
            ListPartWaterHeight = new List<float>();
            ListPartWater = new List<DungeonWaterArea>();
            ListPartHealZone = new List<DungeonHealZone>();
            ListFrameAnimation = new List<DungeonFrameAnimation>();
            ListPieceModelName = new List<string>();
            ListPieceCollisionName = new List<string>();
            ListPartMapTile = new List<int>();
            ListPartMarker = new List<List<DungeonMapMarker>>();
            ListPartHiddenObjectName = new List<List<string>>();
            ListNpc = new List<DungeonPartNpc>();
            BackgroundColor = Color.Black;
            MiniMapName = string.Empty;
            HasFog = false;
            FogNear = 0f;
            FogFar = 0f;
            FogNearAmount = FullFog;
            FogFarAmount = FullFog;
            FogDepthScale = 1f;
            FogColor = Vector3.Zero;
            DepthOfField = new DungeonDepthOfField();
            Lighting = new DungeonLighting();
            WindDirection = new Vector3(0.3f, 0f, 0.1f);
            WindVelocity = 0.4f;
            ArrayLightPreset = new DungeonLightPreset[LightPresetCount];
            for (int P = 0; P < LightPresetCount; ++P)
            {
                ArrayLightPreset[P] = new DungeonLightPreset();
            }

            HasLightPresets = false;
            IsTimeStopped = false;
            IsAmbientOff = false;
            Clock = 0f;
            BackgroundColor2 = Color.Black;
            ListGround = new List<DungeonGroundPlace>();
            ListGroundInterior = new List<string>();
            ListGroundMapJump = new List<List<DungeonMapJump>>();
            ListFixedPlace = new List<DungeonGroundPlace>();
            ListFixedKind = new List<int>();
            ArraySkyPath = new string[SkyCount];
            ArraySunPath = new string[SunCount];
            for (int S = 0; S < SkyCount; ++S)
            {
                ArraySkyPath[S] = string.Empty;
            }

            for (int S = 0; S < SunCount; ++S)
            {
                ArraySunPath[S] = string.Empty;
            }

            ListSkyTurn = new List<DungeonSkyTurn>();
            ListBackgroundModelName = new List<string>();
            ListDummyModelName = new List<string>();
            ViewLevel = 0f;
            ArraySkyFollow = new bool[] { true, false, true };
            ListWaterSurface = new List<DungeonWaterSurfaceInfo>();
            ListMotionPart = new List<DungeonMotionPart>();
            SoundSetNumber = NoSoundSet;
            MusicNumber = NoMusic;
            Projection = NoProjection;
            Georama = new GeoramaMapInfo();
            int CurrentTownPart = DungeonWaterSurfaceInfo.NoPart;
            int MapJumpPlot = DungeonWaterSurfaceInfo.NoPart;
            int TimeTableNumber = 0;
            DungeonMapJump ActiveMapJump = null;
            GeoramaVillagerInfo ActiveVillager = null;
            DungeonWaterSurfaceInfo ActiveWaterSurface = null;

            List<DungeonPartModel> ActivePart = null;
            DungeonLightPreset ActivePreset = ArrayLightPreset[0];
            string CurrentDirectory = string.Empty;
            int ActiveSkyIndex = -1;

            foreach (string Line in ReadLines(ConfigPath))
            {
                string Command = GetCommand(Line);
                List<string> ListArgument = GetArguments(Line.Substring(Command.Length));
                Command = GetLightingCommand(Command, IsBackFloor);
                if (Command != "OBJ_ANIME")
                {
                    ActiveSkyIndex = -1;
                }

                if (Command == "DEF_PATS")
                {
                    ActivePart = new List<DungeonPartModel>();
                    ListPart.Add(ActivePart);
                    ListPartCollisionName.Add(string.Empty);
                    ListPartCollisionTurn.Add(0);
                    ListPartCameraName.Add(string.Empty);
                    ListPartCameraTurn.Add(0);
                    ListPartFire.Add(new List<DungeonFirePoint>());
                    ListPartHasWater.Add(false);
                    ListPartWaterHeight.Add(0f);
                    ListPartWater.Add(null);
                    ListPartHealZone.Add(null);
                    ListPartMapTile.Add(0);
                    ListPartMarker.Add(new List<DungeonMapMarker>());
                    ListPartHiddenObjectName.Add(new List<string>());
                }
                else if (Command == "DEF_ENDS")
                {
                    ActivePart = null;
                }
                else if (Command == "PT_BASE" && ActivePart != null && ListArgument.Count >= 6)
                {
                    Vector3 Offset = new Vector3(ParseFloat(ListArgument[2]), ParseFloat(ListArgument[3]), ParseFloat(ListArgument[4])) * PartOffsetScale;
                    ActivePart.Add(new DungeonPartModel(ListArgument[0], Offset, ParseInt(ListArgument[5])));
                    ListPartMapTile[ListPart.Count - 1] = ParseInt(ListArgument[1]);
                }
                else if (Command == "PT_COLS" && ActivePart != null && ListArgument.Count >= 2)
                {
                    ListPartCollisionName[ListPart.Count - 1] = ListArgument[0];
                    ListPartCollisionTurn[ListPart.Count - 1] = ParseInt(ListArgument[1]);
                }
                else if (Command == "PT_CAM" && ActivePart != null && ListArgument.Count >= 2)
                {
                    ListPartCameraName[ListPart.Count - 1] = ListArgument[0];
                    ListPartCameraTurn[ListPart.Count - 1] = ParseInt(ListArgument[1]);
                }
                else if ((Command == "PT_FIRE" || Command == "PT_LIGHT") && ActivePart != null && ListArgument.Count >= 3)
                {
                    List<DungeonFirePoint> ListFire = ListPartFire[ListPart.Count - 1];
                    if (ListFire.Count < MaximumFireCount)
                    {
                        int Layers = DungeonFirePoint.LightLayers;
                        if (Command == "PT_FIRE")
                        {
                            Layers = DungeonFirePoint.TorchLayers;
                        }

                        Vector3 FireOffset = new Vector3(ParseFloat(ListArgument[0]), ParseFloat(ListArgument[1]), ParseFloat(ListArgument[2])) * PartOffsetScale;
                        ListFire.Add(new DungeonFirePoint(FireOffset, Vector3.Zero, Layers));
                    }
                }
                else if (Command == "PT_WATER" && ActivePart != null && ListArgument.Count >= 6)
                {
                    float WaterHeight = ParseFloat(ListArgument[1]) * PartOffsetScale;
                    ListPartHasWater[ListPart.Count - 1] = true;
                    ListPartWaterHeight[ListPart.Count - 1] = WaterHeight;
                    ListPartWater[ListPart.Count - 1] = new DungeonWaterArea(ParseFloat(ListArgument[0]) * PartOffsetScale, ParseFloat(ListArgument[2]) * PartOffsetScale,
                        ParseFloat(ListArgument[3]) * PartOffsetScale, ParseFloat(ListArgument[5]) * PartOffsetScale, WaterHeight);
                }
                else if (Command == "PT_HEAL_ZONE" && ActivePart != null && ListArgument.Count >= 5)
                {
                    Vector3 ZonePosition = new Vector3(ParseFloat(ListArgument[0]), ParseFloat(ListArgument[1]), ParseFloat(ListArgument[2])) * PartOffsetScale;
                    ListPartHealZone[ListPart.Count - 1] = new DungeonHealZone(ZonePosition, ParseFloat(ListArgument[3]) * PartOffsetScale,
                        ParseFloat(ListArgument[4]) * PartOffsetScale);
                }
                else if (Command == "PT_ROT" && ActivePart != null && ListArgument.Count >= 7)
                {
                    // Degrees in the cfg (ObjAnimePlay turns them into radians), radians here, as the object animations keep turns.
                    ListFrameAnimation.Add(new DungeonFrameAnimation(ListPart.Count - 1, ListArgument[0], DungeonObjectAnimation.Properties.Rotation,
                        DungeonObjectAnimation.Modes.Linear, ParseVector(ListArgument, 1) * DegreesToRadians, Vector3.Zero,
                        ParseVector(ListArgument, 4) * DegreesToRadians));
                }
                else if (Command == "PT_SCALE" && ActivePart != null && ListArgument.Count >= 10)
                {
                    ListFrameAnimation.Add(new DungeonFrameAnimation(ListPart.Count - 1, ListArgument[0], DungeonObjectAnimation.Properties.Scale,
                        DungeonObjectAnimation.Modes.PingPong, ParseVector(ListArgument, 1), ParseVector(ListArgument, 4), ParseVector(ListArgument, 7)));
                }
                else if (Command == "PT_MARKER" && ActivePart != null && ListArgument.Count >= 7)
                {
                    ListPartMarker[ListPart.Count - 1].Add(new DungeonMapMarker(ListArgument[0], ParseFloat(ListArgument[1]), ParseInt(ListArgument[2]),
                        ParseSwitch(ListArgument[3]), ParseSwitch(ListArgument[4]), ParseSwitch(ListArgument[5]), DungeonMapMarker.AnyCharacter, DungeonMapMarker.AnyKey));
                }
                else if (Command == "PT_HIT_MARKER" && ActivePart != null && ListArgument.Count >= 7)
                {
                    ListPartMarker[ListPart.Count - 1].Add(new DungeonMapMarker(ListArgument[0], ParseFloat(ListArgument[1]), ParseInt(ListArgument[2]), false, false,
                        ParseSwitch(ListArgument[5]), ParseInt(ListArgument[3]), ParseInt(ListArgument[4])));
                }
                else if (Command == "PT_NPC" && ActivePart != null && ListArgument.Count >= 10)
                {
                    AddNpc(ListArgument, ListPart.Count - 1);
                }
                else if (Command == "DRANS_PARTS" && ListArgument.Count >= 1)
                {
                    ListPieceModelName.Add(ListArgument[0]);
                }
                else if (Command == "DRANS_COLS" && ListArgument.Count >= 1)
                {
                    ListPieceCollisionName.Add(ListArgument[0]);
                }
                else if (Command == "AMBIENT" && ListArgument.Count >= 3)
                {
                    Lighting.Ambient = new Vector3(ParseFloat(ListArgument[0]), ParseFloat(ListArgument[1]), ParseFloat(ListArgument[2]));
                    ActivePreset.Ambient = Lighting.Ambient;
                }
                else if (Command == "LIGHT_C" && ListArgument.Count >= 7)
                {
                    Vector3 Direction = new Vector3(ParseFloat(ListArgument[0]), ParseFloat(ListArgument[1]), ParseFloat(ListArgument[2]));
                    Vector3 LightColor = new Vector3(ParseFloat(ListArgument[3]), ParseFloat(ListArgument[4]), ParseFloat(ListArgument[5]));
                    Lighting.SetLight(ParseInt(ListArgument[6]), Direction, LightColor);
                    ActivePreset.SetLight(ParseInt(ListArgument[6]), Direction, LightColor);
                }
                else if (Command == "LIGHT_NO" && ListArgument.Count >= 1)
                {
                    ActivePreset = ArrayLightPreset[MathHelper.Clamp(ParseInt(ListArgument[0]) - 1, 0, LightPresetCount - 1)];
                    HasLightPresets = true;
                }
                else if (Command == "BG_COL2" && ListArgument.Count >= 3)
                {
                    ActivePreset.BackgroundColor2 = new Vector3(ParseFloat(ListArgument[0]), ParseFloat(ListArgument[1]), ParseFloat(ListArgument[2]));
                    BackgroundColor2 = new Color(ActivePreset.BackgroundColor2 / FullColor);
                }
                else if (Command == "CD" && ListArgument.Count >= 1)
                {
                    CurrentDirectory = ListArgument[0];
                }
                else if (Command == "BG_MODEL" && ListArgument.Count >= 1 && ListBackgroundModelName.Count < MaximumBackgroundModelCount)
                {
                    ListBackgroundModelName.Add(ListArgument[0]);
                }
                else if (Command == "DUMMY_MODEL" && ListArgument.Count >= 1)
                {
                    ListDummyModelName.Add(ListArgument[0]);
                }
                else if (Command == "VIEWLEVEL" && ListArgument.Count >= 1)
                {
                    ViewLevel = ParseFloat(ListArgument[0]);
                }
                else if (Command == "SKY" && ListArgument.Count >= 2)
                {
                    int SkyIndex = ParseInt(ListArgument[0]) - 1;
                    if (SkyIndex >= 0 && SkyIndex < SkyCount)
                    {
                        ArraySkyPath[SkyIndex] = CurrentDirectory + ListArgument[1];
                        ActiveSkyIndex = SkyIndex;
                    }
                }
                else if (Command == "SUN" && ListArgument.Count >= 2)
                {
                    int SunIndex = ParseInt(ListArgument[0]) - 1;
                    if (SunIndex >= 0 && SunIndex < SunCount)
                    {
                        ArraySunPath[SunIndex] = CurrentDirectory + ListArgument[1];
                    }
                }
                else if (Command == "OBJ_ANIME" && ActiveSkyIndex >= 0 && ListArgument.Count >= 9)
                {
                    AddSkyTurn(ListArgument, ActiveSkyIndex);
                }
                else if (Command == "GROUND" && ListArgument.Count >= GroundNameCount + 6)
                {
                    Vector3 GroundPosition = new Vector3(ParseFloat(ListArgument[GroundNameCount]), ParseFloat(ListArgument[GroundNameCount + 1]),
                        ParseFloat(ListArgument[GroundNameCount + 2]));
                    Vector3 GroundRotation = new Vector3(ParseFloat(ListArgument[GroundNameCount + 3]), ParseFloat(ListArgument[GroundNameCount + 4]),
                        ParseFloat(ListArgument[GroundNameCount + 5])) * (MathHelper.Pi / 180f);
                    ListGround.Add(new DungeonGroundPlace(ListArgument[0], GroundPosition, GroundRotation));
                    ListFixedPlace.Add(ListGround[ListGround.Count - 1]);
                    ListFixedKind.Add(FixedGroundKind);
                    ListGroundInterior.Add(string.Empty);
                    ListGroundMapJump.Add(new List<DungeonMapJump>());
                    MapJumpPlot = MapJumpOnGround;
                    ActiveMapJump = null;
                }
                else if (Command == "WATER" && ListArgument.Count >= GroundNameCount + 6)
                {
                    // CommandWATER: a fixed object of kind 0x15 placed as a GROUND line is, with no door.
                    Vector3 WaterPosition = new Vector3(ParseFloat(ListArgument[GroundNameCount]), ParseFloat(ListArgument[GroundNameCount + 1]),
                        ParseFloat(ListArgument[GroundNameCount + 2]));
                    Vector3 WaterRotation = new Vector3(ParseFloat(ListArgument[GroundNameCount + 3]), ParseFloat(ListArgument[GroundNameCount + 4]),
                        ParseFloat(ListArgument[GroundNameCount + 5])) * (MathHelper.Pi / 180f);
                    ListFixedPlace.Add(new DungeonGroundPlace(ListArgument[0], WaterPosition, WaterRotation));
                    ListFixedKind.Add(FixedWaterKind);
                    MapJumpPlot = DungeonWaterSurfaceInfo.NoPart;
                    ActiveMapJump = null;
                }
                else if (Command == "SKY_FOLLOW" && ListArgument.Count >= 3)
                {
                    for (int A = 0; A < 3; ++A)
                    {
                        ArraySkyFollow[A] = ParseInt(ListArgument[A]) != 0;
                    }
                }
                else if (Command == "TIME_STOP")
                {
                    IsTimeStopped = true;
                }
                else if (Command == "SE_AMBIENT_OFF")
                {
                    IsAmbientOff = true;
                }
                else if (Command == "SOUND_SET" && ListArgument.Count >= 1)
                {
                    SoundSetNumber = ParseInt(ListArgument[0]);
                }
                else if (Command == "SHADOW_LEVEL" && ListArgument.Count >= 5)
                {
                    ShadowLevel = ParseInt(ListArgument[0]);
                    ShadowNear = ParseFloat(ListArgument[1]);
                    ShadowFar = ParseFloat(ListArgument[2]);
                    ShadowNearShade = ParseInt(ListArgument[3]);
                    ShadowFarShade = ParseInt(ListArgument[4]);
                }
                else if (Command == "BGM_NO" && ListArgument.Count >= 1)
                {
                    MusicNumber = ParseInt(ListArgument[0]);
                }
                else if (Command == "BUILD" && ListArgument.Count >= GroundNameCount + 6)
                {
                    Vector3 BuildPosition = new Vector3(ParseFloat(ListArgument[GroundNameCount]), ParseFloat(ListArgument[GroundNameCount + 1]),
                        ParseFloat(ListArgument[GroundNameCount + 2]));
                    Vector3 BuildRotation = new Vector3(ParseFloat(ListArgument[GroundNameCount + 3]), ParseFloat(ListArgument[GroundNameCount + 4]),
                        ParseFloat(ListArgument[GroundNameCount + 5])) * (MathHelper.Pi / 180f);
                    Georama.ListBuild.Add(new DungeonGroundPlace(ListArgument[0], BuildPosition, BuildRotation));
                    ListFixedPlace.Add(Georama.ListBuild[Georama.ListBuild.Count - 1]);
                    ListFixedKind.Add(FixedBuildKind);
                    Georama.ListBuildInterior.Add(string.Empty);
                    Georama.ListBuildMapJump.Add(new List<DungeonMapJump>());
                    MapJumpPlot = MapJumpOnBuild;
                    ActiveMapJump = null;
                }
                else if (Command == "MAPJUMP" && ListArgument.Count >= 2)
                {
                    // CommandMAPJUMP: the door of that link on the part declared last leads to the map named; the first names the house.
                    List<DungeonMapJump> ListPartMapJump = GetMapJumpList(MapJumpPlot);
                    if (ListPartMapJump != null)
                    {
                        ActiveMapJump = new DungeonMapJump(ParseInt(ListArgument[0]), ListArgument[1]);
                        ListPartMapJump.Add(ActiveMapJump);
                        if (ListPartMapJump.Count == 1)
                        {
                            SetFirstInterior(MapJumpPlot, ListArgument[1]);
                        }
                    }
                }
                else if (Command == "ENTRANCE" && ListArgument.Count >= 10 && ActiveMapJump != null)
                {
                    ActiveMapJump.SetEntrance(ListArgument[0], ParseVector(ListArgument, 1), ParseVector(ListArgument, 4), ParseFloat(ListArgument[7]));
                }
                else if (Command == "PEOPLE2" && ListArgument.Count >= People2ArgumentCount && Georama.ListVillager.Count < GeoramaTown.VillagerCount)
                {
                    ActiveVillager = new GeoramaVillagerInfo(ListArgument[0], ParseInt(ListArgument[1]), ParseInt(ListArgument[2]) != 0,
                        ParseFloat(ListArgument[3]));
                    Georama.ListVillager.Add(ActiveVillager);
                }
                else if (Command == "TALK_ROT" && ListArgument.Count >= 1 && ActiveVillager != null)
                {
                    ActiveVillager.IsTalkTurnKept = ParseInt(ListArgument[0]) != 0;
                }
                else if (Command == "TALK_DIR" && ListArgument.Count >= 1 && ActiveVillager != null)
                {
                    ActiveVillager.IsTalkFromAnySide = ParseInt(ListArgument[0]) != 0;
                }
                else if (Command == "TALK_EVENT" && ListArgument.Count >= 2 && ActiveVillager != null)
                {
                    ActiveVillager.TalkEvent = ParseInt(ListArgument[0]);
                    ActiveVillager.TalkLevel = ParseInt(ListArgument[1]);
                }
                else if (Command == "TIME_TABLE_NO" && ListArgument.Count >= 1)
                {
                    TimeTableNumber = ParseInt(ListArgument[0]);
                }
                else if (Command == "TIME_TABLE" && ListArgument.Count >= 1)
                {
                    // Only the first week's rows are read by the game (time_tables[0]).
                    int Period = ParseInt(ListArgument[0]);
                    if (TimeTableNumber == 0 && Period >= 0 && Period < GeoramaMapInfo.PeriodCount)
                    {
                        Georama.ArrayTimeTable[Period].Clear();
                        for (int T = 1; T < ListArgument.Count; ++T)
                        {
                            Georama.ArrayTimeTable[Period].Add(ParseInt(ListArgument[T]));
                        }
                    }
                }
                else if (Command == "PEOPLE_LIST")
                {
                    for (int P = 0; P < ListArgument.Count; ++P)
                    {
                        int Villager = ParseInt(ListArgument[P]);
                        if (Villager >= 0)
                        {
                            Georama.ListPeople.Add(Villager);
                        }
                    }
                }
                else if (Command == "MOTION_PARTS" && ListArgument.Count >= 7 && ListMotionPart.Count < MaximumMotionPartCount)
                {
                    // CommandMOTION_PARTS; an interior's also gives a scale (LoadData in edit_in).
                    Vector3 MotionPartScale = Vector3.One;
                    if (ListArgument.Count >= 10)
                    {
                        MotionPartScale = ParseVector(ListArgument, 7);
                    }

                    ListMotionPart.Add(new DungeonMotionPart(ListArgument[0], ParseVector(ListArgument, 1), ParseVector(ListArgument, 4), MotionPartScale));
                }
                else if (Command == "WIND" && ListArgument.Count >= 4)
                {
                    WindDirection = ParseVector(ListArgument, 0);
                    WindVelocity = ParseFloat(ListArgument[3]);
                }
                else if (Command == "PROJECTION" && ListArgument.Count >= 1)
                {
                    Projection = ParseFloat(ListArgument[0]);
                }
                else if (System.Array.IndexOf(ArrayTownPartCommand, Command) >= 0 && ListArgument.Count >= 1)
                {
                    CurrentTownPart = ParseInt(ListArgument[0]);
                    MapJumpPlot = CurrentTownPart;
                    ActiveMapJump = null;
                    string PlotPartName = string.Empty;
                    if (ListArgument.Count >= 2)
                    {
                        PlotPartName = ListArgument[1];
                    }

                    Georama.DefinePlot(CurrentTownPart, PlotPartName, ArrayTownPartSubtype[System.Array.IndexOf(ArrayTownPartCommand, Command)]);
                }
                else if (Command == "PARTS_INFO" && ListArgument.Count >= PartsInfoArgumentCount && CurrentTownPart >= 0
                    && CurrentTownPart < GeoramaMapInfo.PlotCount)
                {
                    Georama.ArrayPlotShape[CurrentTownPart] = GeoramaShape.Parse(ParseInt(ListArgument[0]), ParseInt(ListArgument[1]), ListArgument[2]);
                }
                else if (Command == "ROAD" && ListArgument.Count >= 2)
                {
                    Georama.SetRoadPiece(ParseInt(ListArgument[0]), ListArgument[1]);
                }
                else if (Command == "RIVER" && ListArgument.Count >= 2)
                {
                    Georama.SetRiverPiece(ParseInt(ListArgument[0]), ListArgument[1]);
                }
                else if (Command == "EDITAREA" && ListArgument.Count >= EditAreaArgumentCount && Georama.ListArea.Count < GeoramaMapInfo.AreaCount)
                {
                    Georama.ListArea.Add(new GeoramaAreaInfo(ListArgument[1], ParseInt(ListArgument[2]), ParseInt(ListArgument[3]), ParseFloat(ListArgument[4]),
                        ParseFloat(ListArgument[5]), new Vector3(ParseFloat(ListArgument[6]), ParseFloat(ListArgument[7]), ParseFloat(ListArgument[8]))));
                }
                else if (Command == "EDITAREA_RECT" && ListArgument.Count >= EditAreaRectArgumentCount
                    && Georama.ListCursorRect.Count < GeoramaMapInfo.CursorRectLimit)
                {
                    // CommandEDITAREA_RECT: the two corners, sorted (VectorMaxMin).
                    Vector3 FirstCorner = ParseVector(ListArgument, 0);
                    Vector3 SecondCorner = ParseVector(ListArgument, 3);
                    Georama.ListCursorRect.Add(new BoundingBox(Vector3.Min(FirstCorner, SecondCorner), Vector3.Max(FirstCorner, SecondCorner)));
                }
                else if (Command == "WATER_SURFACE" && ListArgument.Count >= WaterSurfaceArgumentCount)
                {
                    ActiveWaterSurface = ReadWaterSurface(ListArgument, CurrentTownPart);
                    ListWaterSurface.Add(ActiveWaterSurface);
                }
                else if (Command == "WATER_SHAKE" && ActiveWaterSurface != null && ListArgument.Count >= 4)
                {
                    ActiveWaterSurface.AddRipple(ParseInt(ListArgument[0]), ParseInt(ListArgument[1]), ParseFloat(ListArgument[2]), ParseFloat(ListArgument[3]));
                }
                else if (Command == "MINIMAP_IMG" && ListArgument.Count >= 1)
                {
                    MiniMapName = Path.GetFileNameWithoutExtension(ListArgument[0]);
                }
                else if (Command == "PT_DRAW_FLAG" && ActivePart != null && ListArgument.Count >= 2 && !ParseSwitch(ListArgument[1]))
                {
                    ListPartHiddenObjectName[ListPart.Count - 1].Add(ListArgument[0]);
                }
                else if (Command == "DOF" && ListArgument.Count >= 7)
                {
                    DepthOfField.Set(ParseInt(ListArgument[2]), ParseFloat(ListArgument[3]), ParseFloat(ListArgument[4]), ParseInt(ListArgument[5]),
                        ParseInt(ListArgument[6]));
                }
                else if (Command == "BG_COL" && ListArgument.Count >= 3)
                {
                    ActivePreset.BackgroundColor = new Vector3(ParseFloat(ListArgument[0]), ParseFloat(ListArgument[1]), ParseFloat(ListArgument[2]));
                    BackgroundColor = new Color(ActivePreset.BackgroundColor / FullColor);
                }
                else if (Command == "FOG" && ListArgument.Count >= 7)
                {
                    HasFog = true;
                    FogNear = ParseFloat(ListArgument[0]);
                    FogFar = ParseFloat(ListArgument[1]);
                    FogColor = new Vector3(ParseFloat(ListArgument[2]), ParseFloat(ListArgument[3]), ParseFloat(ListArgument[4])) / FullFog;
                    FogFarAmount = ParseFloat(ListArgument[5]);
                    FogNearAmount = ParseFloat(ListArgument[6]);
                    ActivePreset.FogNear = FogNear;
                    ActivePreset.FogFar = FogFar;
                    ActivePreset.FogColor = FogColor * FullFog;
                    ActivePreset.FogFarAmount = FogFarAmount;
                    ActivePreset.FogNearAmount = FogNearAmount;
                }
            }

            if (HasLightPresets && !IsTimeStopped)
            {
                for (int P = 0; P < LightPresetCount; ++P)
                {
                    ArrayLightPreset[P].ArrayLightDirection[0] = ArrayDefaultLightDirection[P];
                }
            }
        }

        /// <summary>
        /// ConvertTime's inverse (_GET_CLOCK): the hour of the day (0 to 24) of the town clock.
        /// </summary>
        public static float GetHour(float Clock)
        {
            float Hour = Clock * HoursPerPreset + ClockStartHour;
            if (Hour >= DayHours)
            {
                Hour -= DayHours;
            }

            return Hour;
        }

        /// <summary>
        /// ConvertTime: an hour of the day (0 to 24) as the town clock, 0 at 10:00 and one step for each two hours.
        /// </summary>
        public static float ConvertTime(float Hour)
        {
            Hour -= ClockStartHour;
            if (Hour < 0f)
            {
                Hour += DayHours;
            }

            return Hour / HoursPerPreset;
        }

        /// <summary>
        /// EdGetTime: the hour of the clock (0 to 12 from 10:00): day from 9:00 to 15:00, evening to 21:00, night to 3:00, morning to 9:00.
        /// </summary>
        public static int GetTimePeriod(float Clock)
        {
            if (DungeonSceneFunction.CheckTime(Clock, DayStartClock, EveningStartClock))
            {
                return DayPeriod;
            }

            if (DungeonSceneFunction.CheckTime(Clock, EveningStartClock, NightStartClock))
            {
                return EveningPeriod;
            }

            if (DungeonSceneFunction.CheckTime(Clock, NightStartClock, MorningStartClock))
            {
                return NightPeriod;
            }

            return MorningPeriod;
        }

        /// <summary>
        /// EdAmbientPlay: the sound set's ambient sequence for the hour, one behind the periods (0 morning, 1 day, 2 evening, 3 night). A map whose
        /// clock stands is at 10:00, by day.
        /// </summary>
        public int GetAmbientTrack()
        {
            float Hour = Clock;
            if (IsTimeStopped)
            {
                Hour = 0f;
            }

            return (GetTimePeriod(Hour) + 1) % PeriodCount;
        }

        /// <summary>
        /// EdSetClock (the scripts' _SET_CLOCK): the clock set to that hour, refused out of 0 to 24, and the lights set for it.
        /// </summary>
        public void SetClock(float Hour)
        {
            if (Hour < 0f || !(Hour <= DayHours))
            {
                return;
            }

            Clock = ConvertTime(Hour);
            ApplyClock();
        }

        /// <summary>
        /// EdSetLightParam: the light presets on each side of the clock blended by how near it is to each (a stopped clock keeps its preset):
        /// the background and sky back colours, the fog (its colour cut to whole steps as MGSetFogParm takes bytes), the ambient light and the
        /// lights' colours and directions, the directions normalized again. Nothing for a map without presets.
        /// </summary>
        public void ApplyClock()
        {
            if (!HasLightPresets)
            {
                return;
            }

            int Current = (int)Clock;
            int Next = Current + 1;
            if (IsTimeStopped)
            {
                Next = Current;
            }

            float CurrentWeight = Next - Clock;
            float NextWeight = 1f - CurrentWeight;
            if (Next >= LightPresetCount)
            {
                Next = 0;
            }

            DungeonLightPreset CurrentPreset = ArrayLightPreset[MathHelper.Clamp(Current, 0, LightPresetCount - 1)];
            DungeonLightPreset NextPreset = ArrayLightPreset[Next];

            BackgroundColor = new Color((CurrentPreset.BackgroundColor * CurrentWeight + NextPreset.BackgroundColor * NextWeight) / FullColor);
            BackgroundColor2 = new Color((CurrentPreset.BackgroundColor2 * CurrentWeight + NextPreset.BackgroundColor2 * NextWeight) / FullColor);
            HasFog = true;
            FogNear = CurrentPreset.FogNear * CurrentWeight + NextPreset.FogNear * NextWeight;
            FogFar = CurrentPreset.FogFar * CurrentWeight + NextPreset.FogFar * NextWeight;
            Vector3 BlendedFogColor = CurrentPreset.FogColor * CurrentWeight + NextPreset.FogColor * NextWeight;
            FogColor = new Vector3((int)BlendedFogColor.X, (int)BlendedFogColor.Y, (int)BlendedFogColor.Z) / FullFog;
            FogFarAmount = CurrentPreset.FogFarAmount * CurrentWeight + NextPreset.FogFarAmount * NextWeight;
            FogNearAmount = CurrentPreset.FogNearAmount * CurrentWeight + NextPreset.FogNearAmount * NextWeight;
            Lighting.Ambient = CurrentPreset.Ambient * CurrentWeight + NextPreset.Ambient * NextWeight;

            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                Vector3 Direction = CurrentPreset.ArrayLightDirection[L] * CurrentWeight + NextPreset.ArrayLightDirection[L] * NextWeight;
                if (Direction.LengthSquared() > 0f)
                {
                    Direction.Normalize();
                }

                Lighting.ArrayLightDirection[L] = Direction;
                Lighting.ArrayLightColor[L] = CurrentPreset.ArrayLightColor[L] * CurrentWeight + NextPreset.ArrayLightColor[L] * NextWeight;
            }
        }

        /// <summary>
        /// EdDrawSky's layer: the SKY layer of the clock's six hours (0 to 3), the first at all hours for a stopped clock.
        /// </summary>
        public int GetSkyIndex()
        {
            if (IsTimeStopped)
            {
                return 0;
            }

            return MathHelper.Clamp((int)(Clock / 3f), 0, SkyCount - 2);
        }

        public List<DungeonPartModel> GetPart(int PartNumber)
        {
            if (PartNumber < 0 || PartNumber >= ListPart.Count)
            {
                return new List<DungeonPartModel>();
            }

            return ListPart[PartNumber];
        }

        /// <summary>
        /// Quarter turns of a part's collision mesh: BaseTurn, then the PT_COLS turn, with the game's wrap (a turn past 3 loses 3).
        /// A random floor turns it from its cell's direction, a fixed map from the turn of the part's first model.
        /// </summary>
        public int GetCollisionQuarterTurns(int PartNumber, int BaseTurn)
        {
            return GetWrappedQuarterTurns(BaseTurn + ListPartCollisionTurn[PartNumber]);
        }

        /// <summary>
        /// Quarter turns of a part's camera mesh: BaseTurn, then the PT_CAM turn, wrapped the same way (autoCamTrial).
        /// </summary>
        public int GetCameraQuarterTurns(int PartNumber, int BaseTurn)
        {
            return GetWrappedQuarterTurns(BaseTurn + ListPartCameraTurn[PartNumber]);
        }

        /// <summary>
        /// The fog of the FOG line on the effect, or none. The game fades by 1/z between its two depths (fog_a + fog_b / z, MGSetFogParm);
        /// Core's fog is linear in the depth, so the fog here takes the game's amounts at the near and far depths exactly and is lighter
        /// between them (by 0.13 of the way at most for the cave's 380 to 650).
        /// </summary>
        public void ApplyFog(AlphaTestEffect ModelEffect, bool IsFogged)
        {
            float LinearStart;
            float LinearEnd;
            if (!IsFogged || !HasFog || !GetLinearFog(FogNear * FogDepthScale, FogFar * FogDepthScale, FogNearAmount, FogFarAmount,
                out LinearStart, out LinearEnd))
            {
                ModelEffect.FogEnabled = false;
                return;
            }

            ModelEffect.FogEnabled = true;
            ModelEffect.FogStart = LinearStart;
            ModelEffect.FogEnd = LinearEnd;
            ModelEffect.FogColor = FogColor;
        }

        /// <summary>
        /// The linear fog, clear at Start and only fog at End, whose share of fog matches the game's at Near and Far. False when the fog
        /// does not thicken with the depth.
        /// </summary>
        public static bool GetLinearFog(float Near, float Far, float NearAmount, float FarAmount, out float Start, out float End)
        {
            float NearShare = 1f - NearAmount / FullFog;
            float FarShare = 1f - FarAmount / FullFog;
            Start = 0f;
            End = 0f;
            if (Far <= Near || FarShare <= NearShare)
            {
                return false;
            }

            float ShareStep = (FarShare - NearShare) / (Far - Near);
            Start = Near - NearShare / ShareStep;
            End = Start + 1f / ShareStep;
            return true;
        }

        private static int GetWrappedQuarterTurns(int QuarterTurns)
        {
            if (QuarterTurns > 3)
            {
                QuarterTurns -= 3;
            }

            return QuarterTurns;
        }

        /// <summary>
        /// The cfg's lines without their comments and blank lines, a line that starts with a quote or a number put on the one before (the
        /// game's reader takes a command's values across lines).
        /// </summary>
        /// <summary>
        /// CommandWATER_SURFACE: name, rows, columns, the two corners, the offset, the wave speed, damping, height scale and distortion, the
        /// colour and the three follow axes.
        /// </summary>
        private static DungeonWaterSurfaceInfo ReadWaterSurface(List<string> ListArgument, int CurrentTownPart)
        {
            Vector3 CornerA = new Vector3(ParseFloat(ListArgument[3]), ParseFloat(ListArgument[4]), ParseFloat(ListArgument[5]));
            Vector3 CornerB = new Vector3(ParseFloat(ListArgument[6]), ParseFloat(ListArgument[7]), ParseFloat(ListArgument[8]));
            Vector3 Offset = new Vector3(ParseFloat(ListArgument[9]), ParseFloat(ListArgument[10]), ParseFloat(ListArgument[11]));
            Vector4 RippleParameters = new Vector4(ParseFloat(ListArgument[12]), ParseFloat(ListArgument[13]), ParseFloat(ListArgument[14]),
                ParseFloat(ListArgument[15]));
            Vector3 Color = new Vector3(ParseInt(ListArgument[16]), ParseInt(ListArgument[17]), ParseInt(ListArgument[18]));
            bool[] ArrayFollow = new bool[] { ParseInt(ListArgument[19]) != 0, ParseInt(ListArgument[20]) != 0, ParseInt(ListArgument[21]) != 0 };
            return new DungeonWaterSurfaceInfo(ListArgument[0], ParseInt(ListArgument[1]), ParseInt(ListArgument[2]), CornerA, CornerB, Offset,
                RippleParameters, Color, ArrayFollow, CurrentTownPart);
        }

        /// <summary>
        /// The surfaces EdLoadMap builds: the first four with rows.
        /// </summary>
        public List<DungeonWaterSurfaceInfo> GetBuiltWaterSurfaces()
        {
            List<DungeonWaterSurfaceInfo> ListBuilt = new List<DungeonWaterSurfaceInfo>();
            for (int W = 0; W < ListWaterSurface.Count && W < MaximumWaterSurfaceCount; ++W)
            {
                if (ListWaterSurface[W].Rows <= 0)
                {
                    break;
                }

                ListBuilt.Add(ListWaterSurface[W]);
            }

            return ListBuilt;
        }

        private static List<string> ReadLines(string ConfigPath)
        {
            List<string> ListLine = new List<string>();
            foreach (string ActiveLine in File.ReadAllLines(ConfigPath, LatinText.Encoding))
            {
                string Line = RemoveComment(ActiveLine).Trim();
                if (Line.Length == 0)
                {
                    continue;
                }

                if (ListLine.Count > 0 && IsContinuation(Line))
                {
                    string Previous = ListLine[ListLine.Count - 1];
                    if (!Previous.EndsWith(","))
                    {
                        Previous += ",";
                    }

                    ListLine[ListLine.Count - 1] = Previous + " " + Line;
                    continue;
                }

                ListLine.Add(Line);
            }

            return ListLine;
        }

        private static bool IsContinuation(string Line)
        {
            char First = Line[0];
            return First == '"' || char.IsDigit(First) || First == '-' || First == '+' || First == '.';
        }

        /// <summary>
        /// An OBJ_ANIME line under a SKY line: property, mode, frame, first values, step, last values. Only the linear rotation the skies use
        /// is kept.
        /// </summary>
        private void AddSkyTurn(List<string> ListArgument, int SkyIndex)
        {
            if (ParseInt(ListArgument[0]) != ObjectAnimationRotation || ParseInt(ListArgument[1]) != ObjectAnimationLinear)
            {
                return;
            }

            Vector3 Start = new Vector3(ParseFloat(ListArgument[3]), ParseFloat(ListArgument[4]), ParseFloat(ListArgument[5]));
            Vector3 Step = new Vector3(ParseFloat(ListArgument[6]), ParseFloat(ListArgument[7]), ParseFloat(ListArgument[8]));
            ListSkyTurn.Add(new DungeonSkyTurn(SkyIndex, ListArgument[2], Start, Step));
        }

        private static string RemoveComment(string Line)
        {
            int CommentIndex = Line.IndexOf("//");
            if (CommentIndex >= 0)
            {
                return Line.Substring(0, CommentIndex);
            }

            return Line;
        }

        private static string GetCommand(string Line)
        {
            int End = 0;
            while (End < Line.Length && !char.IsWhiteSpace(Line[End]))
            {
                ++End;
            }

            return Line.Substring(0, End);
        }

        private static List<string> GetArguments(string Text)
        {
            List<string> ListArgument = new List<string>();

            foreach (string ActivePiece in Text.Split(','))
            {
                // A quoted name with the next number after it and no comma (Norune's PEOPLE2 "p08a" 0, 1, 0.3) is two arguments, as the
                // game's reader stops a string at its closing quote.
                string Piece = ActivePiece.Trim();
                int CloseQuote = -1;
                if (Piece.Length > 1 && Piece[0] == '"')
                {
                    CloseQuote = Piece.IndexOf('"', 1);
                }

                if (CloseQuote > 0 && CloseQuote < Piece.Length - 1)
                {
                    ListArgument.Add(Piece.Substring(1, CloseQuote - 1));
                    ListArgument.Add(Piece.Substring(CloseQuote + 1).Trim());
                    continue;
                }

                ListArgument.Add(Piece.Trim('"'));
            }

            return ListArgument;
        }

        /// <summary>
        /// The command as the lighting mode reads it: a front floor skips the URA_ lines, a back floor reads them as the plain ones and skips
        /// those (an empty command matches nothing).
        /// </summary>
        private static string GetLightingCommand(string Command, bool IsBackFloor)
        {
            if (Command.StartsWith(BackFloorPrefix))
            {
                if (IsBackFloor)
                {
                    return Command.Substring(BackFloorPrefix.Length);
                }

                return string.Empty;
            }

            if (IsBackFloor && System.Array.IndexOf(ArrayLightingCommand, Command) >= 0)
            {
                return string.Empty;
            }

            return Command;
        }

        /// <summary>
        /// A PT_NPC line: file, number, place, turn in degrees, ON or OFF, motion. A number out of 0 to 3 or already taken is passed over.
        /// </summary>
        private void AddNpc(List<string> ListArgument, int PartNumber)
        {
            int NpcNumber = ParseInt(ListArgument[1]);
            if (NpcNumber < 0 || NpcNumber >= DungeonPartNpc.NpcCount)
            {
                return;
            }

            foreach (DungeonPartNpc ActiveNpc in ListNpc)
            {
                if (ActiveNpc.NpcNumber == NpcNumber)
                {
                    return;
                }
            }

            Vector3 Position = new Vector3(ParseFloat(ListArgument[2]), ParseFloat(ListArgument[3]), ParseFloat(ListArgument[4]));
            Vector3 Rotation = new Vector3(DungeonPartNpc.GetTurn(ParseFloat(ListArgument[5])), DungeonPartNpc.GetTurn(ParseFloat(ListArgument[6])),
                DungeonPartNpc.GetTurn(ParseFloat(ListArgument[7])));
            ListNpc.Add(new DungeonPartNpc(ListArgument[0], NpcNumber, PartNumber, Position, Rotation, ParseSwitch(ListArgument[8]), ParseInt(ListArgument[9])));
        }

        /// <summary>
        /// Three numbers of a line from First on, as X, Y and Z.
        /// </summary>
        /// <summary>
        /// The MAPJUMP list of the part a MAPJUMP follows (a plot, the last BUILD or the last GROUND), or null.
        /// </summary>
        private List<DungeonMapJump> GetMapJumpList(int MapJumpPlot)
        {
            if (MapJumpPlot == MapJumpOnBuild && Georama.ListBuildMapJump.Count > 0)
            {
                return Georama.ListBuildMapJump[Georama.ListBuildMapJump.Count - 1];
            }

            if (MapJumpPlot == MapJumpOnGround && ListGroundMapJump.Count > 0)
            {
                return ListGroundMapJump[ListGroundMapJump.Count - 1];
            }

            if (MapJumpPlot >= 0 && MapJumpPlot < GeoramaMapInfo.PlotCount)
            {
                return Georama.ArrayPlotMapJump[MapJumpPlot];
            }

            return null;
        }

        /// <summary>
        /// The house's interior as the part's first MAPJUMP names it.
        /// </summary>
        private void SetFirstInterior(int MapJumpPlot, string MapName)
        {
            if (MapJumpPlot == MapJumpOnBuild && Georama.ListBuildInterior.Count > 0)
            {
                Georama.ListBuildInterior[Georama.ListBuildInterior.Count - 1] = MapName;
            }
            else if (MapJumpPlot == MapJumpOnGround && ListGroundInterior.Count > 0)
            {
                ListGroundInterior[ListGroundInterior.Count - 1] = MapName;
            }
            else if (MapJumpPlot >= 0 && MapJumpPlot < GeoramaMapInfo.PlotCount)
            {
                Georama.ArrayPlotInterior[MapJumpPlot] = MapName;
            }
        }

        private static Vector3 ParseVector(List<string> ListArgument, int First)
        {
            return new Vector3(ParseFloat(ListArgument[First]), ParseFloat(ListArgument[First + 1]), ParseFloat(ListArgument[First + 2]));
        }

        /// <summary>
        /// A number as atof reads it: its longest numeric start, so the Moon Sea's spring "-2.45.0" is -2.45; 0 when none.
        /// </summary>
        public static float ParseFloat(string Text)
        {
            float Value;
            for (int Length = Text.Length; Length > 0; --Length)
            {
                if (float.TryParse(Text.Substring(0, Length), NumberStyles.Float, CultureInfo.InvariantCulture, out Value))
                {
                    return Value;
                }
            }

            return 0f;
        }

        /// <summary>
        /// ON and OFF, as the cfg reader takes them, or a number.
        /// </summary>
        private static bool ParseSwitch(string Text)
        {
            if (Text == "ON")
            {
                return true;
            }

            if (Text == "OFF")
            {
                return false;
            }

            return ParseInt(Text) != 0;
        }

        private static int ParseInt(string Text)
        {
            int Value;
            int.TryParse(Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out Value);
            return Value;
        }
    }
}
