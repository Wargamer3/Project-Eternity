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
        private const int EventBookItemArgument = 4;
        private const int EventDoorProgramArgument = 5;
        private const string BookKind = "book";
        private const int EventTargetArgument = 6;
        private const int EventConfirmArgument = 7;
        private const int EventItemArgument = 8;
        private const string PlaceKind = "pos";
        private const string FlareKind = "flare";
        private const string HouseDoorKind = "ed_door";
        private const int EventFirstArgument = 3;
        private const string DoorKind = "door";
        private const string CloseDoorKind = "close_door";
        private const string TreasureKind = "t_box";
        private const string LadderBottomKind = "lddr_b";
        private const string LadderTopKind = "lddr_t";
        private const string DistrictSeparator = "@";

        /// <summary>
        /// The kinds of boxes that Confirm always starts.
        /// </summary>
        private static readonly string[] ArrayConfirmKind = { "door", "ed_door", "close_door", "t_box", BookKind };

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
        /// LENS_FLARE: the sun's glare shows over a map with a sky, unless it says otherwise.
        /// </summary>
        public bool HasLensFlare;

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
        /// The map's own point lights, which its events show and move.
        /// </summary>
        public readonly List<GridMapPointLight> ListPointLight;

        /// <summary>
        /// The fires and the flares of the map itself.
        /// </summary>
        public readonly List<GridMapFire> ListFire;

        /// <summary>
        /// The walls and the zones of the map's .cfg that leave out the parts no one sees.
        /// </summary>
        public readonly List<GridMapOcclusion> ListOcclusion;
        public readonly List<GridMapHiddenZone> ListHiddenZone;

        /// <summary>
        /// The cameras that stay in their place (CAMERA_INFO), as in a house of the town.
        /// </summary>
        public readonly List<GridFixedCamera> ListFixedCamera;

        /// <summary>
        /// CScene::GetFixCameraPos looks for the character this far over its feet.
        /// </summary>
        private const float FixedCameraRise = 1f;
        private const float FixedCameraReach = 10f;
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

        /// <summary>
        /// The hour the map shows, which its lamps and its fires follow.
        /// </summary>
        public float ShownHour { get; private set; }
        private int LightSetCount;
        private bool HasClock;
        private bool HasSun;

        /// <summary>
        /// TIME_CFADE: the picture dissolves into the next one when the light set of the hour changes.
        /// </summary>
        public bool IsHourCrossfaded;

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
            ShownHour = NoonHour;
            LightSetCount = 0;
            HasClock = false;
            HasSun = false;
            IsHourCrossfaded = false;
            HasSky = false;
            HasLensFlare = true;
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
            ListPointLight = new List<GridMapPointLight>();
            ListFire = new List<GridMapFire>();
            ListOcclusion = new List<GridMapOcclusion>();
            ListHiddenZone = new List<GridMapHiddenZone>();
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
            ReadEvent.IsClosedDoor = Kind == CloseDoorKind;
            ReadEvent.IsDoor = ReadEvent.IsHouseDoor || Kind == DoorKind || ReadEvent.IsClosedDoor;
            ReadEvent.IsLadderBottom = Kind == LadderBottomKind;
            ReadEvent.IsLadderTop = Kind == LadderTopKind;
            ReadEvent.FirstArgument = EventStatement.GetInteger(EventFirstArgument);
            ReadEvent.SecondArgument = EventStatement.GetInteger(EventDoorSoundArgument);
            ReadEvent.LadderHeight = EventStatement.GetNumber(EventFirstArgument);
            ReadEvent.IsTreasureBox = Kind == TreasureKind;
            ReadEvent.ItemNumber = EventStatement.GetInteger(EventFirstArgument);
            ReadEvent.ItemCount = Math.Max(1, EventStatement.GetInteger(EventDoorSoundArgument));
            ReadEvent.IsBook = Kind == BookKind;
            if (ReadEvent.IsBook)
            {
                ReadEvent.BookText = EventStatement.GetInteger(EventFirstArgument);
                ReadEvent.ItemNumber = EventStatement.GetInteger(EventBookItemArgument);
            }

            ReadEvent.Target = EventStatement.GetText(EventTargetArgument);
            ReadEvent.DoorSound = EventStatement.GetInteger(EventDoorSoundArgument);
            if (Kind == DoorKind)
            {
                ReadEvent.DoorProgram = EventStatement.GetInteger(EventDoorProgramArgument);
            }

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
            GridMapSubject ActiveSubject = null;
            GridFixedCamera ActiveFixedCamera = null;
            string PointName = string.Empty;
            string PointKind = string.Empty;
            int PointFlag = 0;
            float PointStartHour = 0f;
            float PointEndHour = 0f;
            bool IsPointShown = false;
            GridMapPointLight ActivePointLight = null;
            GridMapFire ActiveFire = null;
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

                    case "TIME_CFADE":
                        NewScript.IsHourCrossfaded = ActiveStatement.GetInteger(0) != 0;
                        break;

                    case "SKY_INFO":
                        NewScript.HasSky = ActiveStatement.GetInteger(0) != 0;
                        NewScript.SkyHeight = ActiveStatement.GetNumber(1);
                        NewScript.SunAngle = MathHelper.ToRadians(ActiveStatement.GetNumber(2));
                        break;

                    case "LENS_FLARE":
                        NewScript.HasLensFlare = ActiveStatement.GetInteger(0) != 0;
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

                    case "OCCLUSION_PLANE":
                        NewScript.ListOcclusion.Add(new GridMapOcclusion(new Vector3[]
                        {
                            ReadVector(ActiveStatement), ReadVector(ActiveStatement, 3), ReadVector(ActiveStatement, 6), ReadVector(ActiveStatement, 9),
                        }));
                        break;

                    case "DRAW_OFF_RECT":
                        NewScript.ListHiddenZone.Add(new GridMapHiddenZone(new BoundingBox(ReadVector(ActiveStatement), ReadVector(ActiveStatement, 3)),
                            new BoundingBox(ReadVector(ActiveStatement, 6), ReadVector(ActiveStatement, 9))));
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

                    case "LIGHT_FLAG":
                        if (ActiveTemplate != null)
                        {
                            ActiveTemplate.IsLit = ActiveStatement.GetInteger(0) == 0;
                            ActiveTemplate.IsLitByLamps = ActiveStatement.GetInteger(1) == 0;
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

                    case "PARTS_GROUP":
                        if (ActivePlacedPart != null)
                        {
                            ActivePlacedPart.GroupName = ActiveStatement.GetText(0);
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

                    case "FIX_CAMERA_OFF_GROUP":
                        if (ActiveFixedCamera != null && ActiveStatement.GetText(1) != string.Empty)
                        {
                            ActiveFixedCamera.ListHiddenGroup.Add(ActiveStatement.GetText(1));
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
                        ActiveSubject = null;
                        PointName = string.Empty;
                        PointKind = ActiveStatement.GetText(0);
                        IsPointShown = ActiveStatement.GetInteger(1) != 0;
                        PointStartHour = 0f;
                        PointEndHour = 0f;
                        ActivePointLight = null;
                        ActiveFire = null;
                        break;

                    case "FUNC_PLIGHT_DATA":
                        ActivePointLight = new GridMapPointLight(PointName, IsPointShown, PointStartHour, PointEndHour, ActiveStatement);
                        if (ActiveTemplate != null)
                        {
                            ActiveTemplate.ListPointLight.Add(ActivePointLight);
                        }
                        else if (ActivePointLight.LightMode == GridMapPointLight.LightModes.Point)
                        {
                            NewScript.ListPointLight.Add(ActivePointLight);
                        }

                        break;

                    case "FUNC_FIRE_DATA":
                        ActiveFire = new GridMapFire(PointName, PointKind == FlareKind, IsPointShown, PointStartHour, PointEndHour, ActiveStatement);
                        if (ActiveTemplate != null)
                        {
                            ActiveTemplate.ListFire.Add(ActiveFire);
                        }
                        else
                        {
                            NewScript.ListFire.Add(ActiveFire);
                        }

                        break;

                    case "FUNC_NAME":
                        PointName = ActiveStatement.GetText(0);
                        break;

                    case "FUNC_FLAG":
                        PointFlag = ActiveStatement.GetInteger(0);
                        PointStartHour = ActiveStatement.GetNumber(2);
                        PointEndHour = ActiveStatement.GetNumber(3);
                        break;

                    case "FUNC_SOUND_DATA":
                        ActiveSound = new GridMapSound(ActiveStatement.GetInteger(0), ActiveStatement.GetNumber(1), ActiveStatement.GetNumber(2));
                        break;

                    case "FUNC_INVENT_DATA":
                        if (IsPointShown && ActiveTemplate != null)
                        {
                            ActiveSubject = new GridMapSubject(ActiveStatement);
                            ActiveTemplate.ListSubject.Add(ActiveSubject);
                        }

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
                        string AnimatedTemplateName = string.Empty;
                        if (ActiveTemplate != null)
                        {
                            AnimatedTemplateName = ActiveTemplate.Name;
                        }

                        NewScript.ListAnimation.Add(new GridMapAnimation(ActiveStatement, AnimatedTemplateName));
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
                        else if (ActiveSubject != null)
                        {
                            ActiveSubject.Position = ReadVector(ActiveStatement);
                            ActiveSubject.Rotation = ReadVector(ActiveStatement, 3);
                            ActiveSubject.Scale = ReadVector(ActiveStatement, 6);
                        }
                        else if (ActiveSound != null)
                        {
                            ActiveSound.Position = ReadVector(ActiveStatement);
                        }
                        else if (ActivePointLight != null)
                        {
                            ActivePointLight.Position = ReadVector(ActiveStatement);
                        }
                        else if (ActiveFire != null)
                        {
                            ActiveFire.Position = ReadVector(ActiveStatement);
                            ActiveFire.Scale = ReadVector(ActiveStatement, 6);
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
        /// The map's point light of that name, or null.
        /// </summary>
        public GridMapPointLight GetPointLight(string LightName)
        {
            foreach (GridMapPointLight ActiveLight in ListPointLight)
            {
                if (ActiveLight.Name == LightName)
                {
                    return ActiveLight;
                }
            }

            return null;
        }

        /// <summary>
        /// GetNowTime: the hour the map shows at that of the clock, its own when it does not follow it.
        /// </summary>
        public float GetShownHour(float Hour)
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
        public void SetHour(float Hour)
        {
            ShownHour = GetShownHour(Hour);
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
                float NextShare = GetNextSetShare(GetShownHour(Hour));
                GridMapLight NextLight;
                if (NextShare > 0f && DicLightBySet.TryGetValue((LightSet + 1) % LightSetCount, out NextLight))
                {
                    Light = HourLight.CreateBlend(NextLight, NextShare);
                }

                Light.SetSun(GetShownHour(Hour));
            }
        }

        /// <summary>
        /// GetTimeLightingRatio: the last hour of a set turns it into the next one.
        /// </summary>
        private float GetNextSetShare(float Hour)
        {
            float SetHours = (float)HoursPerDay / LightSetCount;
            float HoursLeft = SetHours - (Hour - DayHour + HoursPerDay) % SetHours;
            if (LightSetCount == DayBandCount)
            {
                HoursLeft = GetBandEnd(Hour) - Hour;
                if (HoursLeft < 0f)
                {
                    HoursLeft += HoursPerDay;
                }
            }

            return Math.Max(0f, 1f - HoursLeft);
        }

        private int GetBandEnd(float Hour)
        {
            switch (GetHourSet(Hour))
            {
                case 0:
                    return EveningHour;

                case 1:
                    return NightHour;

                case 2:
                    return MorningHour;

                default:
                    return DayHour;
            }
        }

        /// <summary>
        /// _SET_ACTIVE_LIGHT.
        /// </summary>
        public void SetActiveLightSet(int NewLightSet, float Hour)
        {
            ActiveLightSet = NewLightSet;
            SetHour(Hour);
        }

        /// <summary>
        /// GetNowTimeLightBand: four sets are the day, the evening, the night and the morning; any other number of them shares out the day evenly.
        /// </summary>
        public int GetHourSet(float Hour)
        {
            if (LightSetCount != DayBandCount)
            {
                return (int)((Hour - DayHour + HoursPerDay) % HoursPerDay * LightSetCount / HoursPerDay);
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
        /// The parts of an added map, which CMap::CreateMap reads before the map's own: a part both have is the added map's (CMap::GetParts takes the first).
        /// </summary>
        public void AddTemplates(GridMapScript AddedMap)
        {
            foreach (KeyValuePair<string, GridMapTemplate> AddedTemplate in AddedMap.DicTemplateByName)
            {
                DicTemplateByName[AddedTemplate.Key] = AddedTemplate.Value;
            }
        }

        /// <summary>
        /// A map shown together with this one: its parts where it places them, its event boxes, sounds and moving frames. What has the name of something this
        /// map has already is known by its district too.
        /// </summary>
        public void AddDistrict(GridMapScript District, string DistrictName)
        {
            Dictionary<string, string> DicTemplateName = new Dictionary<string, string>();
            foreach (KeyValuePair<string, GridMapTemplate> DistrictTemplate in District.DicTemplateByName)
            {
                string TemplateName = DistrictTemplate.Key;
                if (DicTemplateByName.ContainsKey(TemplateName))
                {
                    TemplateName += DistrictSeparator + DistrictName;
                }

                DicTemplateByName.Add(TemplateName, DistrictTemplate.Value);
                DicTemplateName.Add(DistrictTemplate.Key, TemplateName);
            }

            Dictionary<string, string> DicPartName = new Dictionary<string, string>();
            foreach (GridMapPlacedPart DistrictPart in District.ListPlacedPart)
            {
                string PartName = DistrictPart.Name;
                if (HasPlacedPart(PartName))
                {
                    PartName += DistrictSeparator + DistrictName;
                }

                string TemplateName;
                if (!DicTemplateName.TryGetValue(DistrictPart.TemplateName, out TemplateName))
                {
                    TemplateName = DistrictPart.TemplateName;
                }

                DicPartName[DistrictPart.Name] = PartName;
                ListPlacedPart.Add(new GridMapPlacedPart(DistrictPart, PartName, TemplateName, DistrictName));
            }

            foreach (GridMapAnimation DistrictAnimation in District.ListAnimation)
            {
                Dictionary<string, string> DicAnimatedName = DicPartName;
                if (DistrictAnimation.IsOfTemplate)
                {
                    DicAnimatedName = DicTemplateName;
                }

                string AnimatedName;
                if (DicAnimatedName.TryGetValue(DistrictAnimation.PartName, out AnimatedName))
                {
                    ListAnimation.Add(new GridMapAnimation(DistrictAnimation, AnimatedName, DistrictAnimation.IsOfTemplate));
                }
            }

            ListMapEvent.AddRange(District.ListMapEvent);
            ListMapSound.AddRange(District.ListMapSound);
            ListPoint.AddRange(District.ListPoint);
            ListPointLight.AddRange(District.ListPointLight);
            ListFire.AddRange(District.ListFire);
        }

        private bool HasPlacedPart(string PartName)
        {
            foreach (GridMapPlacedPart ActivePart in ListPlacedPart)
            {
                if (ActivePart.Name == PartName)
                {
                    return true;
                }
            }

            return false;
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
        /// CMap::FixCameraPartsOnOff: whether a group of parts is in the way of the fixed camera the view is from.
        /// </summary>
        public bool IsGroupHidden(string GroupName, Vector3 CameraPosition)
        {
            foreach (GridFixedCamera ActiveCamera in ListFixedCamera)
            {
                if (Vector3.Distance(ActiveCamera.Position, CameraPosition) < FixedCameraReach)
                {
                    return ActiveCamera.ListHiddenGroup.Contains(GroupName);
                }
            }

            return false;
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
