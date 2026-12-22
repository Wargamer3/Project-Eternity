using System.Collections.Generic;
using System.ComponentModel;
using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A race track of the scenery, read from its JSON object in the scenery's PE_race_tracks and kept with it: every edit goes into the JSON at once,
    /// so that saving the scenery keeps it. The objects the race uses are read by type, each list in the order its links and choices name it by;
    /// track guides, which have no links, are read for their meshes, and beacons and cameras stay in the JSON only. A setting the track does not store reads as the default the maps had before.
    /// The JSON keeps glTF's axes, Unreal's (X, Z, Y); the objects are in simulation axes, which hold Unreal's coordinates.
    /// </summary>
    public class RaceTrackLayout
    {
        private const int DefaultNumberOfLaps = 1;
        private const float DefaultStandardExpectedLapTime = 60f;
        private const float DefaultExpertExpectedLapTime = 55f;
        private const float DefaultMasterExpectedLapTime = 52f;
        private const float DefaultTopMasterExpectedLapTime = 50f;
        private const float DefaultMasterExpectedRaceTime = 80f;
        /// <summary>
        /// Width of each side of a new link that has no link of its start to copy, in simulation units.
        /// </summary>
        private const float DefaultLinkWidth = 2000f;
        /// <summary>
        /// The native reach specs start and end this far below a weapon gate, on every Fatal Inertia track, in simulation units.
        /// </summary>
        private const float WeaponGateAnchorDrop = 200f;
        private const string LapsField = "laps";
        private const string LapTimesField = "expectedLapTimes";
        private const string MasterExpectedRaceTimeField = "masterExpectedTrackTime";
        private const string MiniMapImageField = "miniMapImage";
        private const string MapOriginField = "mapOrigin";
        private const string MapSizeField = "mapSize";
        private const string MapScaleField = "mapScale";

        public readonly JsonObject TrackContent;
        public readonly List<RaceTrackObject> ListCheckpoint;
        public readonly List<RaceTrackObject> ListWeaponGate;
        public readonly List<RaceTrackObject> ListPathNode;
        public readonly List<RaceTrackObject> ListRepairBay;
        public readonly List<RaceTrackObject> ListPlayerStart;
        public readonly List<RaceTrackObject> ListTrackGuide;

        public RaceTrackLayout(JsonObject TrackContent)
        {
            this.TrackContent = TrackContent;

            ListCheckpoint = ReadObjects(RaceTrackObject.ObjectTypes.Checkpoint);
            ListWeaponGate = ReadObjects(RaceTrackObject.ObjectTypes.WeaponGate);
            ListPathNode = ReadObjects(RaceTrackObject.ObjectTypes.PathNode);
            ListRepairBay = ReadObjects(RaceTrackObject.ObjectTypes.RepairBay);
            ListPlayerStart = ReadObjects(RaceTrackObject.ObjectTypes.PlayerStart);
            ListTrackGuide = ReadObjects(RaceTrackObject.ObjectTypes.TrackGuide);

            ReadLinksAndChoices(ListCheckpoint);
            ReadLinksAndChoices(ListWeaponGate);
            ReadLinksAndChoices(ListPathNode);
            ReadLinksAndChoices(ListRepairBay);
            ReadLinksAndChoices(ListPlayerStart);
        }

        /// <summary>
        /// A glTF vector of the scenery, in Unreal's coordinates, on the simulation axes.
        /// </summary>
        public static Vector3 ReadSimulationVector(JsonArray ArrayValue)
        {
            return new Vector3(ArrayValue[0].GetValue<float>(), ArrayValue[2].GetValue<float>(), ArrayValue[1].GetValue<float>());
        }

        public bool HasMiniMapImage()
        {
            return TrackContent.ContainsKey(MiniMapImageField);
        }

        /// <summary>
        /// The glTF image of the track's radar map picture.
        /// </summary>
        public int GetMiniMapImage()
        {
            return TrackContent[MiniMapImageField].GetValue<int>();
        }

        /// <summary>
        /// The track's top left corner on its radar map picture, in shares of the picture.
        /// </summary>
        public Vector2 GetMapOrigin()
        {
            return ReadPictureVector(MapOriginField, Vector2.Zero);
        }

        /// <summary>
        /// The track's size on its radar map picture, in shares of the picture.
        /// </summary>
        public Vector2 GetMapSize()
        {
            return ReadPictureVector(MapSizeField, Vector2.One);
        }

        /// <summary>
        /// How much of the radar area the picture covers, about the area's center.
        /// </summary>
        public float GetMapScale()
        {
            if (!TrackContent.ContainsKey(MapScaleField))
            {
                return 1f;
            }

            return TrackContent[MapScaleField].GetValue<float>();
        }

        private Vector2 ReadPictureVector(string FieldName, Vector2 DefaultValue)
        {
            if (!TrackContent.ContainsKey(FieldName))
            {
                return DefaultValue;
            }

            JsonArray ArrayValue = TrackContent[FieldName].AsArray();
            return new Vector2(ArrayValue[0].GetValue<float>(), ArrayValue[1].GetValue<float>());
        }

        /// <summary>
        /// A simulation vector as the scenery's glTF axes hold it.
        /// </summary>
        public static JsonArray CreateSceneVector(Vector3 SimulationVector)
        {
            JsonArray ArrayValue = new JsonArray();
            ArrayValue.Add(SimulationVector.X);
            ArrayValue.Add(SimulationVector.Z);
            ArrayValue.Add(SimulationVector.Y);

            return ArrayValue;
        }

        /// <summary>
        /// The track's objects of the types the race uses, checkpoints first.
        /// </summary>
        public List<RaceTrackObject> GetAllObjects()
        {
            List<RaceTrackObject> ListTrackObject = new List<RaceTrackObject>();
            ListTrackObject.AddRange(ListCheckpoint);
            ListTrackObject.AddRange(ListWeaponGate);
            ListTrackObject.AddRange(ListPathNode);
            ListTrackObject.AddRange(ListRepairBay);
            ListTrackObject.AddRange(ListPlayerStart);

            return ListTrackObject;
        }

        /// <summary>
        /// Adds an object of the type at the end of its list, unlinked, with the fields an object of its type already on the track stores,
        /// or the base ones when it has none.
        /// </summary>
        public RaceTrackObject AddObject(RaceTrackObject.ObjectTypes ObjectType, Vector3 Location)
        {
            string ArrayName = GetArrayName(ObjectType);
            if (!TrackContent.ContainsKey(ArrayName))
            {
                TrackContent[ArrayName] = new JsonArray();
            }

            JsonArray ArrayObject = TrackContent[ArrayName].AsArray();
            JsonObject ObjectContent = new JsonObject();
            if (ArrayObject.Count > 0)
            {
                ObjectContent = JsonNode.Parse(ArrayObject[0].ToJsonString()).AsObject();
            }

            ObjectContent["links"] = new JsonArray();
            ObjectContent["reverseLinks"] = new JsonArray();
            ObjectContent["choices"] = new JsonArray();
            ObjectContent["location"] = CreateSceneVector(Location);
            ObjectContent["rotation"] = new JsonArray(0, 0, 0);
            ObjectContent["scale"] = 1f;
            ArrayObject.Add(ObjectContent);

            List<RaceTrackObject> ListObject = GetObjectList(ObjectType);
            RaceTrackObject NewObject = new RaceTrackObject(ObjectType, ListObject.Count, ObjectContent);
            ListObject.Add(NewObject);

            return NewObject;
        }

        /// <summary>
        /// Removes the object with its links, the links reaching it and the choices toward it. Every reference of the track to an object after it
        /// in its type's list moves down one place, and a reference to it goes away, or becomes -1 for a choice's jump reset point.
        /// </summary>
        public void RemoveObject(RaceTrackObject RemovedObject)
        {
            foreach (RaceTrackLink IncomingLink in new List<RaceTrackLink>(RemovedObject.ListIncomingLink))
            {
                RemoveLink(IncomingLink);
            }

            foreach (RaceTrackLink LeavingLink in new List<RaceTrackLink>(RemovedObject.ListLink))
            {
                RemoveLink(LeavingLink);
            }

            List<RaceTrackObject> ListObject = GetObjectList(RemovedObject.ObjectType);
            ListObject.Remove(RemovedObject);
            TrackContent[GetArrayName(RemovedObject.ObjectType)].AsArray().Remove(RemovedObject.ObjectContent);

            string TypeName = GetTypeName(RemovedObject.ObjectType);
            foreach (RaceTrackObject OtherObject in GetAllObjects())
            {
                RemoveReferences(OtherObject.ObjectContent, TypeName, RemovedObject.ObjectIndex);
                foreach (RaceTrackChoice ActiveChoice in new List<RaceTrackChoice>(OtherObject.ListChoice))
                {
                    if (ActiveChoice.Destination == RemovedObject)
                    {
                        OtherObject.ListChoice.Remove(ActiveChoice);
                    }
                }
            }

            for (int O = 0; O < ListObject.Count; ++O)
            {
                ListObject[O].ObjectIndex = O;
            }

            if (RemovedObject.ObjectType == RaceTrackObject.ObjectTypes.Checkpoint)
            {
                ShiftChoiceCheckpoints(RemovedObject.ObjectIndex);
            }
        }

        /// <summary>
        /// The choices keep their checkpoint, or take the one after it when it was removed.
        /// </summary>
        private void ShiftChoiceCheckpoints(int RemovedIndex)
        {
            foreach (RaceTrackObject ChoosingObject in GetAllObjects())
            {
                if (ChoosingObject.ListChoice.Count == 0)
                {
                    continue;
                }

                RaceTrackChoice FirstChoice = ChoosingObject.ListChoice[0];
                if (FirstChoice.CheckpointIndex > RemovedIndex)
                {
                    FirstChoice.CheckpointIndex = FirstChoice.CheckpointIndex - 1;
                }
                else if (FirstChoice.CheckpointIndex == ListCheckpoint.Count)
                {
                    FirstChoice.CheckpointIndex = 0;
                }
            }
        }

        /// <summary>
        /// Links the start to the end, as wide as the start's first link or the default width, and records the start among the end's reverse links.
        /// An existing link is returned as it is.
        /// </summary>
        public RaceTrackLink AddLink(RaceTrackObject StartObject, RaceTrackObject EndObject)
        {
            RaceTrackLink ExistingLink = StartObject.GetLinkTo(EndObject);
            if (ExistingLink != null)
            {
                return ExistingLink;
            }

            float StartLeftWidth = DefaultLinkWidth;
            float StartRightWidth = DefaultLinkWidth;
            if (StartObject.ListLink.Count > 0)
            {
                StartLeftWidth = StartObject.ListLink[0].StartLeftWidth;
                StartRightWidth = StartObject.ListLink[0].StartRightWidth;
            }

            JsonObject LinkContent = new JsonObject();
            LinkContent["start"] = StartObject.ObjectIndex;
            LinkContent["end"] = EndObject.ObjectIndex;
            LinkContent["distance"] = 0;
            LinkContent["perpendicular"] = CreateSceneVector(Vector3.Zero);
            LinkContent["span"] = CreateSceneVector(Vector3.Zero);
            LinkContent["direction"] = CreateSceneVector(Vector3.Zero);
            LinkContent["startLeftWidth"] = StartLeftWidth;
            LinkContent["startRightWidth"] = StartRightWidth;
            LinkContent["endLeftWidth"] = StartLeftWidth;
            LinkContent["endRightWidth"] = StartRightWidth;
            LinkContent["overlaps"] = new JsonArray();
            LinkContent["startType"] = GetTypeName(StartObject.ObjectType);
            LinkContent["endType"] = GetTypeName(EndObject.ObjectType);
            StartObject.ObjectContent["links"].AsArray().Add(LinkContent);

            RaceTrackLink NewLink = new RaceTrackLink(StartObject, EndObject, LinkContent);
            NewLink.SetSpan(GetLinkAnchor(EndObject) - GetLinkAnchor(StartObject));
            StartObject.ListLink.Add(NewLink);
            EndObject.ListIncomingLink.Add(NewLink);

            JsonObject ReverseLink = new JsonObject();
            ReverseLink["type"] = GetTypeName(StartObject.ObjectType);
            ReverseLink["index"] = StartObject.ObjectIndex;
            EndObject.ObjectContent["reverseLinks"].AsArray().Add(ReverseLink);

            return NewLink;
        }

        /// <summary>
        /// Where the native reach specs start and end at the object.
        /// </summary>
        private static Vector3 GetLinkAnchor(RaceTrackObject LinkedObject)
        {
            if (LinkedObject.ObjectType == RaceTrackObject.ObjectTypes.WeaponGate)
            {
                return LinkedObject.Location - new Vector3(0f, 0f, WeaponGateAnchorDrop);
            }

            return LinkedObject.Location;
        }

        /// <summary>
        /// Removes the link, the start from the end's reverse links, and the start's choices toward the end.
        /// </summary>
        public void RemoveLink(RaceTrackLink RemovedLink)
        {
            RaceTrackObject StartObject = RemovedLink.StartObject;
            RaceTrackObject EndObject = RemovedLink.EndObject;
            StartObject.ListLink.Remove(RemovedLink);
            EndObject.ListIncomingLink.Remove(RemovedLink);
            StartObject.ObjectContent["links"].AsArray().Remove(RemovedLink.LinkContent);

            JsonArray ArrayReverseLink = EndObject.ObjectContent["reverseLinks"].AsArray();
            string StartTypeName = GetTypeName(StartObject.ObjectType);
            for (int R = ArrayReverseLink.Count - 1; R >= 0; --R)
            {
                if (ArrayReverseLink[R]["type"].GetValue<string>() == StartTypeName && ArrayReverseLink[R]["index"].GetValue<int>() == StartObject.ObjectIndex)
                {
                    ArrayReverseLink.RemoveAt(R);
                }
            }

            foreach (RaceTrackChoice ActiveChoice in new List<RaceTrackChoice>(StartObject.ListChoice))
            {
                if (ActiveChoice.Destination == EndObject)
                {
                    StartObject.ListChoice.Remove(ActiveChoice);
                    StartObject.ObjectContent["choices"].AsArray().Remove(ActiveChoice.ChoiceContent);
                }
            }
        }

        /// <summary>
        /// Lets the bots at the link's start take the link, as often as a choice of weight 1, on their way to the checkpoint of the start's other choices,
        /// or else to the one ahead of it.
        /// </summary>
        public void AddChoice(RaceTrackLink ChosenLink)
        {
            RaceTrackObject StartObject = ChosenLink.StartObject;
            int CheckpointIndex = GetChoiceCheckpointIndex(StartObject);

            JsonObject ChoiceContent = new JsonObject();
            ChoiceContent["to"] = ChosenLink.EndObject.ObjectIndex;
            ChoiceContent["toType"] = GetTypeName(ChosenLink.EndObject.ObjectType);
            ChoiceContent["weight"] = 1;
            ChoiceContent["checkpoint"] = CheckpointIndex;
            ChoiceContent["costToCheckpoint"] = 0f;
            ChoiceContent["jump"] = false;
            ChoiceContent["narrowJump"] = false;
            ChoiceContent["jumpResetPoint"] = -1;
            ChoiceContent["jumpResetPointType"] = GetTypeName(StartObject.ObjectType);
            StartObject.ObjectContent["choices"].AsArray().Add(ChoiceContent);

            StartObject.ListChoice.Add(new RaceTrackChoice(StartObject, ChosenLink.EndObject, ChoiceContent));
        }

        public void RemoveChoice(RaceTrackChoice RemovedChoice)
        {
            RemovedChoice.StartObject.ListChoice.Remove(RemovedChoice);
            RemovedChoice.StartObject.ObjectContent["choices"].AsArray().Remove(RemovedChoice.ChoiceContent);
        }

        /// <summary>
        /// The checkpoint a new choice of the object is for, or -1 when no checkpoint is ahead of the object.
        /// </summary>
        public int GetChoiceCheckpointIndex(RaceTrackObject ChoosingObject)
        {
            if (ChoosingObject.ListChoice.Count > 0)
            {
                return ChoosingObject.ListChoice[0].CheckpointIndex;
            }

            return GetCheckpointIndexAhead(ChoosingObject);
        }

        /// <summary>
        /// The checkpoint the ships at the object head for: the first from the start grid, the next one from a checkpoint, and elsewhere the one
        /// the object is the least detour to from the checkpoint before it. -1 when the object is on the way to none.
        /// </summary>
        public int GetCheckpointIndexAhead(RaceTrackObject PassedObject)
        {
            if (ListCheckpoint.Count == 0)
            {
                return -1;
            }

            if (PassedObject.ObjectType == RaceTrackObject.ObjectTypes.PlayerStart)
            {
                return 0;
            }

            if (PassedObject.ObjectType == RaceTrackObject.ObjectTypes.Checkpoint)
            {
                return (PassedObject.ObjectIndex + 1) % ListCheckpoint.Count;
            }

            int NearestCheckpointIndex = -1;
            float LeastDetour = float.MaxValue;
            Dictionary<RaceTrackObject, float> DicCostToPassedObject = GetCostsToObject(PassedObject);
            for (int C = 0; C < ListCheckpoint.Count; ++C)
            {
                RaceTrackObject PreviousCheckpoint = ListCheckpoint[(C + ListCheckpoint.Count - 1) % ListCheckpoint.Count];
                Dictionary<RaceTrackObject, float> DicCostToCheckpoint = GetCostsToObject(ListCheckpoint[C]);
                if (!DicCostToPassedObject.ContainsKey(PreviousCheckpoint) || !DicCostToCheckpoint.ContainsKey(PassedObject))
                {
                    continue;
                }

                float Detour = DicCostToPassedObject[PreviousCheckpoint] + DicCostToCheckpoint[PassedObject] - DicCostToCheckpoint[PreviousCheckpoint];
                if (Detour < LeastDetour)
                {
                    LeastDetour = Detour;
                    NearestCheckpointIndex = C;
                }
            }

            return NearestCheckpointIndex;
        }

        /// <summary>
        /// Dijkstra over the links walked backward from the target, each as long as the straight line between its objects.
        /// Objects that never reach the target are left out.
        /// </summary>
        public Dictionary<RaceTrackObject, float> GetCostsToObject(RaceTrackObject TargetObject)
        {
            Dictionary<RaceTrackObject, float> DicCostByObject = new Dictionary<RaceTrackObject, float>();
            List<RaceTrackObject> ListOpenObject = new List<RaceTrackObject>();
            DicCostByObject.Add(TargetObject, 0f);
            ListOpenObject.Add(TargetObject);

            while (ListOpenObject.Count > 0)
            {
                RaceTrackObject NearestObject = ListOpenObject[0];
                foreach (RaceTrackObject OpenObject in ListOpenObject)
                {
                    if (DicCostByObject[OpenObject] < DicCostByObject[NearestObject])
                    {
                        NearestObject = OpenObject;
                    }
                }

                ListOpenObject.Remove(NearestObject);
                foreach (RaceTrackLink LinkToNearest in NearestObject.ListIncomingLink)
                {
                    RaceTrackObject StartObject = LinkToNearest.StartObject;
                    float Cost = DicCostByObject[NearestObject] + LinkToNearest.GetLength();
                    if (!DicCostByObject.ContainsKey(StartObject))
                    {
                        DicCostByObject.Add(StartObject, Cost);
                        ListOpenObject.Add(StartObject);
                    }
                    else if (Cost < DicCostByObject[StartObject])
                    {
                        DicCostByObject[StartObject] = Cost;
                    }
                }
            }

            return DicCostByObject;
        }

        /// <summary>
        /// Every place an object's JSON names an object by type and index: its links' ends, their overlaps' ends, its reverse links,
        /// its choices' destinations and jump reset points. An entry naming the removed object goes away, a jump reset point becomes -1,
        /// and an index after it moves down one place. A link's start is its owner, which the removal of the owner takes away.
        /// </summary>
        private static void RemoveReferences(JsonObject ObjectContent, string TypeName, int RemovedIndex)
        {
            JsonArray ArrayLink = ObjectContent["links"].AsArray();
            for (int L = ArrayLink.Count - 1; L >= 0; --L)
            {
                JsonObject LinkContent = ArrayLink[L].AsObject();
                if (ShiftReference(LinkContent, "endType", "end", TypeName, RemovedIndex))
                {
                    ArrayLink.RemoveAt(L);
                    continue;
                }

                ShiftReference(LinkContent, "startType", "start", TypeName, RemovedIndex);
                JsonArray ArrayOverlap = LinkContent["overlaps"].AsArray();
                for (int O = ArrayOverlap.Count - 1; O >= 0; --O)
                {
                    JsonObject OverlapContent = ArrayOverlap[O].AsObject();
                    bool IsStartRemoved = ShiftReference(OverlapContent, "startType", "start", TypeName, RemovedIndex);
                    bool IsEndRemoved = ShiftReference(OverlapContent, "endType", "end", TypeName, RemovedIndex);
                    if (IsStartRemoved || IsEndRemoved)
                    {
                        ArrayOverlap.RemoveAt(O);
                    }
                }
            }

            JsonArray ArrayReverseLink = ObjectContent["reverseLinks"].AsArray();
            for (int R = ArrayReverseLink.Count - 1; R >= 0; --R)
            {
                if (ShiftReference(ArrayReverseLink[R].AsObject(), "type", "index", TypeName, RemovedIndex))
                {
                    ArrayReverseLink.RemoveAt(R);
                }
            }

            JsonArray ArrayChoice = ObjectContent["choices"].AsArray();
            for (int C = ArrayChoice.Count - 1; C >= 0; --C)
            {
                JsonObject ChoiceContent = ArrayChoice[C].AsObject();
                if (ShiftReference(ChoiceContent, "jumpResetPointType", "jumpResetPoint", TypeName, RemovedIndex))
                {
                    ChoiceContent["jumpResetPoint"] = -1;
                }

                if (ShiftReference(ChoiceContent, "toType", "to", TypeName, RemovedIndex))
                {
                    ArrayChoice.RemoveAt(C);
                }
            }
        }

        /// <summary>
        /// Moves the index down one place when it names an object after the removed one, and tells whether it names the removed one.
        /// </summary>
        private static bool ShiftReference(JsonObject Owner, string TypeField, string IndexField, string TypeName, int RemovedIndex)
        {
            if (!Owner.ContainsKey(TypeField) || Owner[TypeField].GetValue<string>() != TypeName)
            {
                return false;
            }

            int ReferencedIndex = Owner[IndexField].GetValue<int>();
            if (ReferencedIndex > RemovedIndex)
            {
                Owner[IndexField] = ReferencedIndex - 1;
            }

            return ReferencedIndex == RemovedIndex;
        }

        private List<RaceTrackObject> ReadObjects(RaceTrackObject.ObjectTypes ObjectType)
        {
            List<RaceTrackObject> ListObject = new List<RaceTrackObject>();
            string ArrayName = GetArrayName(ObjectType);
            if (!TrackContent.ContainsKey(ArrayName))
            {
                return ListObject;
            }

            JsonArray ArrayObject = TrackContent[ArrayName].AsArray();
            for (int O = 0; O < ArrayObject.Count; ++O)
            {
                ListObject.Add(new RaceTrackObject(ObjectType, O, ArrayObject[O].AsObject()));
            }

            return ListObject;
        }

        private void ReadLinksAndChoices(List<RaceTrackObject> ListObject)
        {
            foreach (RaceTrackObject StartObject in ListObject)
            {
                foreach (JsonNode LinkContent in StartObject.ObjectContent["links"].AsArray())
                {
                    RaceTrackObject EndObject = GetObject(LinkContent["endType"].GetValue<string>(), LinkContent["end"].GetValue<int>());
                    RaceTrackLink NewLink = new RaceTrackLink(StartObject, EndObject, LinkContent.AsObject());
                    StartObject.ListLink.Add(NewLink);
                    EndObject.ListIncomingLink.Add(NewLink);
                }

                foreach (JsonNode ChoiceContent in StartObject.ObjectContent["choices"].AsArray())
                {
                    RaceTrackObject Destination = GetObject(ChoiceContent["toType"].GetValue<string>(), ChoiceContent["to"].GetValue<int>());
                    StartObject.ListChoice.Add(new RaceTrackChoice(StartObject, Destination, ChoiceContent.AsObject()));
                }
            }
        }

        /// <summary>
        /// The object a link or choice names by its type's name and its place in that type's list.
        /// </summary>
        private RaceTrackObject GetObject(string TypeName, int ObjectIndex)
        {
            switch (TypeName)
            {
                case "checkpoint":
                    return ListCheckpoint[ObjectIndex];

                case "weaponGate":
                    return ListWeaponGate[ObjectIndex];

                case "pathNode":
                    return ListPathNode[ObjectIndex];

                case "repairBay":
                    return ListRepairBay[ObjectIndex];

                default:
                    return ListPlayerStart[ObjectIndex];
            }
        }

        private List<RaceTrackObject> GetObjectList(RaceTrackObject.ObjectTypes ObjectType)
        {
            switch (ObjectType)
            {
                case RaceTrackObject.ObjectTypes.Checkpoint:
                    return ListCheckpoint;

                case RaceTrackObject.ObjectTypes.WeaponGate:
                    return ListWeaponGate;

                case RaceTrackObject.ObjectTypes.PathNode:
                    return ListPathNode;

                case RaceTrackObject.ObjectTypes.RepairBay:
                    return ListRepairBay;

                default:
                    return ListPlayerStart;
            }
        }

        /// <summary>
        /// The name links and choices give the type.
        /// </summary>
        public static string GetTypeName(RaceTrackObject.ObjectTypes ObjectType)
        {
            switch (ObjectType)
            {
                case RaceTrackObject.ObjectTypes.Checkpoint:
                    return "checkpoint";

                case RaceTrackObject.ObjectTypes.WeaponGate:
                    return "weaponGate";

                case RaceTrackObject.ObjectTypes.TrackGuide:
                    return "trackGuide";

                case RaceTrackObject.ObjectTypes.PathNode:
                    return "pathNode";

                case RaceTrackObject.ObjectTypes.RepairBay:
                    return "repairBay";

                case RaceTrackObject.ObjectTypes.Beacon:
                    return "beacon";

                case RaceTrackObject.ObjectTypes.PlayerStart:
                    return "playerStart";

                default:
                    return "camera";
            }
        }

        /// <summary>
        /// The name the editor shows the object by: its type and its place in its type's list.
        /// </summary>
        public static string GetObjectName(RaceTrackObject NamedObject)
        {
            return GetTypeName(NamedObject.ObjectType) + " " + NamedObject.ObjectIndex;
        }

        private static string GetArrayName(RaceTrackObject.ObjectTypes ObjectType)
        {
            return GetTypeName(ObjectType) + "s";
        }

        private float GetLapTime(string MemberName, float DefaultLapTime)
        {
            if (!TrackContent.ContainsKey(LapTimesField) || !TrackContent[LapTimesField].AsObject().ContainsKey(MemberName))
            {
                return DefaultLapTime;
            }

            return TrackContent[LapTimesField][MemberName].GetValue<float>();
        }

        private void SetLapTime(string MemberName, float LapTime)
        {
            if (!TrackContent.ContainsKey(LapTimesField))
            {
                TrackContent[LapTimesField] = new JsonObject();
            }

            TrackContent[LapTimesField][MemberName] = LapTime;
        }

        #region Properties

        [Category("Race"),
        Description("Laps a ship completes to finish the race."),
        DefaultValue(DefaultNumberOfLaps)]
        public int NumberOfLaps
        {
            get
            {
                if (!TrackContent.ContainsKey(LapsField))
                {
                    return DefaultNumberOfLaps;
                }

                return TrackContent[LapsField].GetValue<int>();
            }
            set
            {
                TrackContent[LapsField] = value;
            }
        }

        [Category("Bots"),
        Description("Seconds per lap the best bot aims for on Standard difficulty. Beginner bots take 20% longer."),
        DefaultValue(DefaultStandardExpectedLapTime)]
        public float StandardExpectedLapTime
        {
            get
            {
                return GetLapTime("standard", DefaultStandardExpectedLapTime);
            }
            set
            {
                SetLapTime("standard", value);
            }
        }

        [Category("Bots"),
        Description("Seconds per lap the best bot aims for on Expert difficulty."),
        DefaultValue(DefaultExpertExpectedLapTime)]
        public float ExpertExpectedLapTime
        {
            get
            {
                return GetLapTime("expert", DefaultExpertExpectedLapTime);
            }
            set
            {
                SetLapTime("expert", value);
            }
        }

        [Category("Bots"),
        Description("Seconds per lap the best bot aims for on Master difficulty."),
        DefaultValue(DefaultMasterExpectedLapTime)]
        public float MasterExpectedLapTime
        {
            get
            {
                return GetLapTime("master", DefaultMasterExpectedLapTime);
            }
            set
            {
                SetLapTime("master", value);
            }
        }

        [Category("Bots"),
        Description("Seconds per lap the best bot aims for on Top Master difficulty."),
        DefaultValue(DefaultTopMasterExpectedLapTime)]
        public float TopMasterExpectedLapTime
        {
            get
            {
                return GetLapTime("topMaster", DefaultTopMasterExpectedLapTime);
            }
            set
            {
                SetLapTime("topMaster", value);
            }
        }

        [Category("Bots"),
        Description("Seconds a Master bot takes for the whole race. When the race ends, a bot that has not finished is given a time predicted from it, longer on lower difficulties."),
        DefaultValue(DefaultMasterExpectedRaceTime)]
        public float MasterExpectedRaceTime
        {
            get
            {
                if (!TrackContent.ContainsKey(MasterExpectedRaceTimeField))
                {
                    return DefaultMasterExpectedRaceTime;
                }

                return TrackContent[MasterExpectedRaceTimeField].GetValue<float>();
            }
            set
            {
                TrackContent[MasterExpectedRaceTimeField] = value;
            }
        }

        #endregion
    }
}
