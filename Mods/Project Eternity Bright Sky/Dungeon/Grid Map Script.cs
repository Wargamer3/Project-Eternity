using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The parts of a Dark Cloud 2 map file that a dungeon floor needs: its texture and model packs (IMG, PCP) and its PARTS templates with
    /// their event boxes (FUNC_EVENT_DATA), sound sources (FUNC_SOUND_DATA) and healing springs, and its light sets.
    /// A floor's library map, such as map/d/d01/f01/d01f01.map, holds a template for every part the parts table names; the floor generator
    /// chooses which template each grid cell places. The first template of a name wins, as CMap::SearchParts finds it.
    /// </summary>
    public class GridMapScript
    {
        /// <summary>
        /// The point of a healing spring (CHealingPoint).
        /// </summary>
        private const string HealingPointName = "kaifuku";
        private const int MapEventNumberArgument = 2;
        private const int EventDoorSoundArgument = 4;
        private const int EventTargetArgument = 6;
        private const int EventConfirmArgument = 7;
        private const int EventItemArgument = 8;
        private const string PlaceKind = "pos";
        private const string HouseDoorKind = "ed_door";
        private const int EventFirstArgument = 3;
        private const string DoorKind = "door";
        private const string CloseDoorKind = "close_door";
        private const string TreasureKind = "t_box";
        private const string LadderBottomKind = "lddr_b";
        private const string LadderTopKind = "lddr_t";

        /// <summary>
        /// The kinds of boxes that Confirm always starts.
        /// </summary>
        private static readonly string[] ArrayConfirmKind = { "door", "ed_door", "close_door", "t_box", "book" };

        public readonly List<string> ListTexturePack;
        public readonly List<string> ListModelPack;
        public readonly Dictionary<string, GridMapTemplate> DicTemplateByName;

        /// <summary>
        /// DEF_FOOT: the step sounds of ground whose polygon gives none (map_info.def_foot).
        /// </summary>
        public int DefaultFootSound;

        /// <summary>
        /// CHARA_POS: where the character enters a finished map.
        /// </summary>
        public Vector3 StartPosition;

        /// <summary>
        /// The light the map is shown in: its active light set, or the one of the hour in a map that follows the clock (TIME_FLAG).
        /// </summary>
        public GridMapLight Light;

        /// <summary>
        /// SKY_INFO: the game's sky stands around the map.
        /// </summary>
        public bool HasSky;

        /// <summary>
        /// The parts a finished map places (MAP_PARTS), such as a boss room's; a floor's library map has none.
        /// </summary>
        public readonly List<GridMapPlacedPart> ListPlacedPart;

        /// <summary>
        /// The moving frames (FUNC_ANIME_DATA), and the event boxes and sounds that belong to the map itself and to no part of it.
        /// </summary>
        public readonly List<GridMapAnimation> ListAnimation;
        public readonly List<GridMapEvent> ListMapEvent;
        public readonly List<GridMapSound> ListMapSound;

        /// <summary>
        /// The map's own named places.
        /// </summary>
        public readonly List<GridMapPoint> ListPoint;

        /// <summary>
        /// The cameras that stay in their place (CAMERA_INFO), as in a house of the town.
        /// </summary>
        public readonly List<GridFixedCamera> ListFixedCamera;

        /// <summary>
        /// CScene::GetFixCameraPos looks for the character this far over its feet.
        /// </summary>
        private const float FixedCameraRise = 1f;
        private const int HoursPerDay = 24;

        /// <summary>
        /// The day's first hour, from which the light sets share out the clock.
        /// </summary>
        private const int NoFixedHour = -1;
        private const int NoonHour = 12;
        private const int DayHour = 9;
        private const int DayBandCount = 4;
        private const int EveningHour = 17;
        private const int NightHour = 21;
        private const int MorningHour = 6;

        private readonly Dictionary<int, GridMapLight> DicLightBySet;
        private int ActiveLightSet;
        private int LightSetCount;
        private bool HasClock;
        private bool HasSun;

        /// <summary>
        /// TIME_FLAG's last part: the only hour of a map without a clock, or NoFixedHour.
        /// </summary>
        private int FixedHour;

        /// <summary>
        /// SKY_INFO: the height of the horizon, and how far the sun's way is turned about the map.
        /// </summary>
        public float SkyHeight;
        public float SunAngle;

        public GridMapScript()
        {
            DicLightBySet = new Dictionary<int, GridMapLight>();
            ActiveLightSet = 0;
            LightSetCount = 0;
            HasClock = false;
            HasSun = false;
            HasSky = false;
            FixedHour = NoFixedHour;
            SkyHeight = 0f;
            SunAngle = 0f;
            ListTexturePack = new List<string>();
            ListModelPack = new List<string>();
            DicTemplateByName = new Dictionary<string, GridMapTemplate>();
            DefaultFootSound = 0;
            StartPosition = Vector3.Zero;
            Light = new GridMapLight();
            ListPlacedPart = new List<GridMapPlacedPart>();
            ListAnimation = new List<GridMapAnimation>();
            ListMapEvent = new List<GridMapEvent>();
            ListMapSound = new List<GridMapSound>();
            ListPoint = new List<GridMapPoint>();
            ListFixedCamera = new List<GridFixedCamera>();
        }

        /// <summary>
        /// A map file (FUNC_EVENT_DATA "door", type, number).
        /// </summary>
        public static GridMapScript Parse(string Text)
        {
            return Parse(Text, MapEventNumberArgument);
        }

        /// <summary>
        /// The event boxes of a map's own .cfg, which give their number first (FUNC_EVENT_DATA number, "check").
        /// </summary>
        public static GridMapScript ParseEvents(string Text)
        {
            return Parse(Text, 0);
        }

        /// <summary>
        /// mapFUNC_EVENT_DATA(kind, event_no, program, three numbers, target, action, item): how a map file's box starts.
        /// </summary>
        private static void ReadEventStart(GridMapEvent ReadEvent, GridMapStatement EventStatement)
        {
            string Kind = EventStatement.GetText(0);
            ReadEvent.IsMarked = EventStatement.GetInteger(1) > 0;
            ReadEvent.IsHouseDoor = Kind == HouseDoorKind;
            ReadEvent.IsDoor = ReadEvent.IsHouseDoor || Kind == DoorKind || Kind == CloseDoorKind;
            ReadEvent.IsLadderBottom = Kind == LadderBottomKind;
            ReadEvent.IsLadderTop = Kind == LadderTopKind;
            ReadEvent.LadderHeight = EventStatement.GetNumber(EventFirstArgument);
            ReadEvent.IsTreasureBox = Kind == TreasureKind;
            ReadEvent.ItemNumber = EventStatement.GetInteger(EventFirstArgument);
            ReadEvent.ItemCount = Math.Max(1, EventStatement.GetInteger(EventDoorSoundArgument));
            ReadEvent.Target = EventStatement.GetText(EventTargetArgument);
            ReadEvent.DoorSound = EventStatement.GetInteger(EventDoorSoundArgument);
            ReadEvent.IsConfirmStarted = Array.IndexOf(ArrayConfirmKind, Kind) >= 0 || EventStatement.GetInteger(EventConfirmArgument) != 0;
            ReadEvent.IsItemStarted = EventStatement.GetInteger(EventItemArgument) != 0;
        }

        /// <summary>
        /// cfgFUNC_EVENT_DATA(program, mode): how a box of a map's own .cfg starts.
        /// </summary>
        private static void ReadOwnEventStart(GridMapEvent ReadEvent, GridMapStatement EventStatement)
        {
            string Mode = EventStatement.GetText(1);
            ReadEvent.IsMarked = Mode == "check" || Mode == "item" || Mode == "invent";
            ReadEvent.IsConfirmStarted = Mode == "check" || Mode == "action" || Mode == "invent";
            ReadEvent.IsItemStarted = Mode == "item";
        }

        private static GridMapScript Parse(string Text, int EventNumberArgument)
        {
            GridMapScript NewScript = new GridMapScript();
            GridMapTemplate ActiveTemplate = null;
            GridMapPiece ActivePiece = null;
            GridMapPlacedPart ActivePlacedPart = null;
            GridMapEvent ActiveEvent = null;
            GridMapSound ActiveSound = null;
            GridFixedCamera ActiveFixedCamera = null;
            string PointName = string.Empty;
            string PointKind = string.Empty;
            int PointFlag = 0;
            GridMapLight ActiveLight = null;
            GridMapStatement CharacterLight = null;
            List<string> ListStack = new List<string>();

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(Text))
            {
                ActiveStatement.PushArguments(ListStack);
                switch (ActiveStatement.Tag)
                {
                    case "ACTIVE_LIGHT_SET":
                        NewScript.ActiveLightSet = ActiveStatement.GetInteger(0);
                        break;

                    case "LIGHT_SET":
                        ActiveLight = new GridMapLight();
                        NewScript.DicLightBySet[ActiveStatement.GetInteger(0)] = ActiveLight;
                        break;

                    case "LIGHT_SET_END":
                        ActiveLight = null;
                        break;

                    case "TIME_LIGHT_NUM":
                        NewScript.LightSetCount = ActiveStatement.GetInteger(0);
                        break;

                    case "TIME_FLAG":
                        NewScript.HasClock = ActiveStatement.GetInteger(0) != 0;
                        NewScript.HasSun = ActiveStatement.GetInteger(1) != 0;
                        if (ActiveStatement.GetInteger(3) != 0)
                        {
                            NewScript.FixedHour = ActiveStatement.GetInteger(2) % HoursPerDay;
                        }

                        break;

                    case "SKY_INFO":
                        NewScript.HasSky = ActiveStatement.GetInteger(0) != 0;
                        NewScript.SkyHeight = ActiveStatement.GetNumber(1);
                        NewScript.SunAngle = MathHelper.ToRadians(ActiveStatement.GetNumber(2));
                        break;

                    case "BGCOLOR":
                    case "BGCOLOR2":
                    case "AMBIENT":
                    case "LIGHT":
                    case "PLIGHT":
                    case "FOG_ENABLE":
                    case "FOG":
                        if (ActiveLight != null)
                        {
                            ActiveLight.Read(ActiveStatement);
                        }
                        break;

                    case "CHARA_LIGHT_ADJUST":
                        CharacterLight = ActiveStatement;
                        break;

                    case "IMG":
                        NewScript.ListTexturePack.Add(ActiveStatement.GetText(0));
                        break;

                    case "PCP":
                        NewScript.ListModelPack.Add(ActiveStatement.GetText(0));
                        break;

                    case "DEF_FOOT":
                        NewScript.DefaultFootSound = ActiveStatement.GetInteger(0);
                        break;

                    case "CHARA_POS":
                        NewScript.StartPosition = new Vector3(ActiveStatement.GetNumber(0), ActiveStatement.GetNumber(1), ActiveStatement.GetNumber(2));
                        break;

                    case "PARTS":
                        ActiveTemplate = new GridMapTemplate(ActiveStatement.GetText(0));
                        if (!NewScript.DicTemplateByName.ContainsKey(ActiveTemplate.Name))
                        {
                            NewScript.DicTemplateByName.Add(ActiveTemplate.Name, ActiveTemplate);
                        }
                        break;

                    case "MOVE_FLAG":
                        if (ActiveTemplate != null)
                        {
                            ActiveTemplate.MoveFlag = ReadMoveFlag(ActiveStatement);
                        }
                        break;

                    case "MAP_PARTS":
                        ActivePlacedPart = new GridMapPlacedPart(ActiveStatement.GetText(0), ActiveStatement.GetInteger(1) != 0);
                        NewScript.ListPlacedPart.Add(ActivePlacedPart);
                        break;

                    case "PARTS_NAME":
                        if (ActivePlacedPart != null)
                        {
                            ActivePlacedPart.TemplateName = ActiveStatement.GetText(0);
                        }
                        break;

                    case "PARTS_POS":
                        if (ActivePlacedPart != null)
                        {
                            ActivePlacedPart.Position = ReadVector(ActiveStatement);
                        }
                        break;

                    case "PARTS_ROT":
                        if (ActivePlacedPart != null)
                        {
                            ActivePlacedPart.Rotation = ReadVector(ActiveStatement);
                        }
                        break;

                    case "PARTS_SCALE":
                        if (ActivePlacedPart != null)
                        {
                            ActivePlacedPart.Scale = ReadVector(ActiveStatement);
                        }
                        break;

                    case "PARTS_END":
                        ActiveTemplate = null;
                        break;

                    case "PIECE":
                        ActivePiece = new GridMapPiece(ActiveStatement.GetText(0), ActiveStatement.ListArgument.Count < 2 || ActiveStatement.GetNumber(1) != 0f);
                        if (ActiveTemplate != null)
                        {
                            ActiveTemplate.ListPiece.Add(ActivePiece);
                        }
                        break;

                    case "PIECE_NAME":
                        if (ActivePiece != null)
                        {
                            ActivePiece.Name = ActiveStatement.GetText(0);
                        }
                        break;

                    case "PIECE_POS":
                        if (ActivePiece != null)
                        {
                            ActivePiece.Position = ReadVector(ActiveStatement);
                        }
                        break;

                    case "PIECE_ROT":
                        if (ActivePiece != null)
                        {
                            ActivePiece.Rotation = ReadVector(ActiveStatement);
                        }
                        break;

                    case "PIECE_SCALE":
                        if (ActivePiece != null)
                        {
                            ActivePiece.Scale = ReadVector(ActiveStatement);
                        }
                        break;

                    case "PIECE_COL_TYPE":
                        if (ActivePiece != null)
                        {
                            ActivePiece.CollisionType = ActiveStatement.GetInteger(0);
                        }
                        break;

                    case "PIECE_TIME":
                        if (ActivePiece != null)
                        {
                            ActivePiece.StartHour = ActiveStatement.GetInteger(0);
                            ActivePiece.EndHour = ActiveStatement.GetInteger(1);
                        }
                        break;

                    case "PIECE_MATERIAL":
                        if (ActivePiece != null)
                        {
                            Vector3 MaterialColor = new Vector3(ActiveStatement.GetNumber(2), ActiveStatement.GetNumber(3), ActiveStatement.GetNumber(4));
                            ActivePiece.ListMaterial.Add(new GridPieceMaterial(ActiveStatement.GetText(0), ActiveStatement.GetInteger(1), MaterialColor,
                                ActiveStatement.GetInteger(6)));
                        }
                        break;

                    case "PIECE_END":
                        ActivePiece = null;
                        break;

                    case "FIX_CAMERA":
                        ActiveFixedCamera = new GridFixedCamera();
                        NewScript.ListFixedCamera.Add(ActiveFixedCamera);
                        break;

                    case "FIX_CAMERA_POS":
                        if (ActiveFixedCamera != null)
                        {
                            ActiveFixedCamera.Position = ReadVector(ActiveStatement);
                        }
                        break;

                    case "FIX_CAMERA_RECT":
                        if (ActiveFixedCamera != null && ActiveStatement.ListArgument.Count >= 16)
                        {
                            ActiveFixedCamera.AddBox(new BoundingBox(ReadVector(ActiveStatement, 1), ReadVector(ActiveStatement, 4)), ReadVector(ActiveStatement, 7),
                                ReadVector(ActiveStatement, 10), ReadVector(ActiveStatement, 13));
                        }
                        break;

                    case "FIX_CAMERA_END":
                        ActiveFixedCamera = null;
                        break;

                    case "FUNC_DATA":
                        ActiveEvent = null;
                        ActiveSound = null;
                        PointName = string.Empty;
                        PointKind = ActiveStatement.GetText(0);
                        break;

                    case "FUNC_NAME":
                        PointName = ActiveStatement.GetText(0);
                        break;

                    case "FUNC_FLAG":
                        PointFlag = ActiveStatement.GetInteger(0);
                        break;

                    case "FUNC_SOUND_DATA":
                        ActiveSound = new GridMapSound(ActiveStatement.GetInteger(0), ActiveStatement.GetNumber(1), ActiveStatement.GetNumber(2));
                        break;

                    case "FUNC_EVENT_DATA":
                        ActiveEvent = new GridMapEvent(ActiveStatement.GetInteger(EventNumberArgument));
                        ActiveEvent.Name = PointName;
                        ActiveEvent.Flag = PointFlag;
                        if (EventNumberArgument == MapEventNumberArgument)
                        {
                            ReadEventStart(ActiveEvent, ActiveStatement);
                        }
                        else
                        {
                            ReadOwnEventStart(ActiveEvent, ActiveStatement);
                        }

                        break;

                    case "FUNC_ANIME_DATA":
                        NewScript.ListAnimation.Add(new GridMapAnimation(ActiveStatement));
                        break;

                    case "FUNC_POS":
                        if (ActiveEvent != null)
                        {
                            ActiveStatement.AddLeftArguments(ListStack);
                            ActiveEvent.Position = new Vector3(ActiveStatement.GetNumber(0), ActiveStatement.GetNumber(1), ActiveStatement.GetNumber(2));
                            ActiveEvent.Rotation = new Vector3(ActiveStatement.GetNumber(3), ActiveStatement.GetNumber(4), ActiveStatement.GetNumber(5));
                            ActiveEvent.Scale = new Vector3(ActiveStatement.GetNumber(6), ActiveStatement.GetNumber(7), ActiveStatement.GetNumber(8));
                            if (EventNumberArgument == MapEventNumberArgument)
                            {
                                ActiveEvent.Fit();
                            }
                        }
                        else if (ActiveSound != null)
                        {
                            ActiveSound.Position = ReadVector(ActiveStatement);
                        }
                        else if (PointName == HealingPointName && ActiveTemplate != null)
                        {
                            ActiveTemplate.ListHealingPoint.Add(ReadVector(ActiveStatement));
                        }
                        else if (PointKind == PlaceKind && ActiveTemplate == null)
                        {
                            NewScript.ListPoint.Add(new GridMapPoint(PointName, ReadVector(ActiveStatement), ReadVector(ActiveStatement, 3)));
                        }
                        else if (PointKind == PlaceKind)
                        {
                            ActiveTemplate.ListPoint.Add(new GridMapPoint(PointName, ReadVector(ActiveStatement), ReadVector(ActiveStatement, 3)));
                        }
                        break;

                    case "FUNC_DATA_END":
                        if (ActiveEvent != null && ActiveTemplate != null)
                        {
                            ActiveTemplate.ListEvent.Add(ActiveEvent);
                        }
                        else if (ActiveSound != null && ActiveTemplate != null)
                        {
                            ActiveTemplate.ListSound.Add(ActiveSound);
                        }
                        else if (ActiveEvent != null)
                        {
                            NewScript.ListMapEvent.Add(ActiveEvent);
                        }
                        else if (ActiveSound != null)
                        {
                            NewScript.ListMapSound.Add(ActiveSound);
                        }

                        ActiveEvent = null;
                        ActiveSound = null;
                        PointName = string.Empty;
                        break;
                }
            }

            if (CharacterLight != null)
            {
                foreach (GridMapLight SetLight in NewScript.DicLightBySet.Values)
                {
                    SetLight.CharacterLightRate = CharacterLight.GetNumber(1);
                    SetLight.CharacterAmbientRate = CharacterLight.GetNumber(2);
                    SetLight.CharacterMinimumRate = CharacterLight.GetNumber(3);
                }
            }

            NewScript.SetHour(GridFloor.DefaultHour);
            return NewScript;
        }

        /// <summary>
        /// The map's place of that name, or null.
        /// </summary>
        public GridMapPoint GetPoint(string PointName)
        {
            foreach (GridMapPoint ActivePoint in ListPoint)
            {
                if (ActivePoint.Name == PointName)
                {
                    return ActivePoint;
                }
            }

            return null;
        }

        /// <summary>
        /// GetNowTime: the hour the map shows at that of the clock, its own when it does not follow it.
        /// </summary>
        public int GetShownHour(int Hour)
        {
            if (HasClock)
            {
                return Hour;
            }

            if (FixedHour != NoFixedHour)
            {
                return FixedHour;
            }

            return NoonHour;
        }

        /// <summary>
        /// GetLightInfo: a map that follows the clock or has an hour of its own takes the light set of the hour, unless its active one is out of the hours'
        /// sets; any other keeps its active one.
        /// </summary>
        public void SetHour(int Hour)
        {
            int LightSet = ActiveLightSet;
            bool IsSetOfHour = (HasClock || FixedHour != NoFixedHour) && ActiveLightSet < LightSetCount;
            if (IsSetOfHour)
            {
                LightSet = GetHourSet(GetShownHour(Hour));
            }

            GridMapLight HourLight;
            if (!DicLightBySet.TryGetValue(LightSet, out HourLight))
            {
                return;
            }

            Light = HourLight;
            if (HasSun && IsSetOfHour)
            {
                Light.SetSun(GetShownHour(Hour));
            }
        }

        /// <summary>
        /// _SET_ACTIVE_LIGHT.
        /// </summary>
        public void SetActiveLightSet(int NewLightSet, int Hour)
        {
            ActiveLightSet = NewLightSet;
            SetHour(Hour);
        }

        /// <summary>
        /// Four sets are the day, the evening, the night and the morning; any other number of them shares out the day evenly.
        /// </summary>
        private int GetHourSet(int Hour)
        {
            if (LightSetCount != DayBandCount)
            {
                return (Hour - DayHour + HoursPerDay) % HoursPerDay * LightSetCount / HoursPerDay;
            }

            if (Hour >= DayHour && Hour < EveningHour)
            {
                return 0;
            }

            if (Hour >= EveningHour && Hour < NightHour)
            {
                return 1;
            }

            if (Hour >= MorningHour && Hour < DayHour)
            {
                return 3;
            }

            return 2;
        }

        /// <summary>
        /// The parts of an added map: the ones this map lacks (GetAddMapPath's files share the map's part list).
        /// </summary>
        public void AddTemplates(GridMapScript AddedMap)
        {
            foreach (KeyValuePair<string, GridMapTemplate> AddedTemplate in AddedMap.DicTemplateByName)
            {
                if (!DicTemplateByName.ContainsKey(AddedTemplate.Key))
                {
                    DicTemplateByName.Add(AddedTemplate.Key, AddedTemplate.Value);
                }
            }
        }

        /// <summary>
        /// mapMOVE_FLAG: negative X, negative Z, positive X, positive Z, each a wall when not 0.
        /// </summary>
        private static int ReadMoveFlag(GridMapStatement ActiveStatement)
        {
            int[] ArrayWall = { GridMapTemplate.WallNegativeX, GridMapTemplate.WallNegativeZ, GridMapTemplate.WallPositiveX, GridMapTemplate.WallPositiveZ };
            int MoveFlag = 0;
            for (int W = 0; W < ArrayWall.Length && W < ActiveStatement.ListArgument.Count; ++W)
            {
                if (ActiveStatement.GetInteger(W) != 0)
                {
                    MoveFlag |= ArrayWall[W];
                }
            }

            return MoveFlag;
        }

        public GridMapTemplate GetTemplate(string Name)
        {
            GridMapTemplate FoundTemplate;
            if (DicTemplateByName.TryGetValue(Name, out FoundTemplate))
            {
                return FoundTemplate;
            }

            return null;
        }

        /// <summary>
        /// CScene::GetFixCameraPos: the camera that shows a character with its feet at FootPosition, or null where the camera follows it.
        /// </summary>
        public GridFixedCamera GetFixedCamera(Vector3 FootPosition)
        {
            Vector3 Point = FootPosition + new Vector3(0f, FixedCameraRise, 0f);
            GridFixedCamera FoundCamera = null;
            foreach (GridFixedCamera ActiveCamera in ListFixedCamera)
            {
                if (ActiveCamera.IsForWholeMap)
                {
                    FoundCamera = ActiveCamera;
                }
            }

            foreach (GridFixedCamera ActiveCamera in ListFixedCamera)
            {
                if (ActiveCamera.Contains(Point))
                {
                    FoundCamera = ActiveCamera;
                }
            }

            return FoundCamera;
        }

        private static Vector3 ReadVector(GridMapStatement ActiveStatement)
        {
            return ReadVector(ActiveStatement, 0);
        }

        private static Vector3 ReadVector(GridMapStatement ActiveStatement, int FirstArgument)
        {
            return new Vector3(ActiveStatement.GetNumber(FirstArgument), ActiveStatement.GetNumber(FirstArgument + 1), ActiveStatement.GetNumber(FirstArgument + 2));
        }
    }
}
