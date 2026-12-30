using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The world's gameplay logic: the named areas and the graph of events, conditions and actions that the world editor wires.
    // The game fires an event by name; the event runs the conditions and actions linked to its output, which read the context
    // below (who set it off, in which area, chunk, hour or door) the way Battle Map scripts read the active squad. Variables are named
    // numbers, 0 until something sets them. Those of the world are saved with it, those of a player with the character.
    public class WorldLogic
    {
        public enum VariableOwners { World, Player }

        // What a scene counts its positions from: the building the player stands in, or the middle of the area that set it off.
        public enum SceneOrigins { Building, Area }

        public const string EventWorldStart = "World start";
        public const string EventEnterArea = "Enter area";
        public const string EventLeaveArea = "Leave area";
        public const string EventHourReached = "Hour reached";
        public const string EventDoorOpened = "Door opened";
        public const string EventDoorClosed = "Door closed";
        public const string EventSceneSignal = "Scene signal";
        public const string EventInformationGathered = "Information gathered";
        public const string ErrandGoal = "Logic errand";
        public const int TraceLimit = 200;

        public readonly List<WorldArea> ListArea;
        public List<MapScript> ListMapScript;
        public List<MapEvent> ListMapEvent;
        public readonly Dictionary<string, MapEvent> DicMapEvent;
        public Dictionary<string, MapCondition> DicMapCondition;
        public Dictionary<string, MapTrigger> DicMapTrigger;
        // The core, visual novel and world cutscene scripts the cutscenes of Play cutscene are read with.
        public Dictionary<string, CutsceneScript> DicCutsceneScript;
        // Raised by every change to the areas or the graph, so editor lists know to rebuild.
        public int Revision;

        public NavMapGameManager Manager;
        public PlayerCharacter EventCharacter;
        public WorldArea EventArea;
        public MapInfo EventChunk;
        public int EventHour;
        public FurnitureItem EventDoorLeaf;
        public FurnitureItem EventOtherDoorLeaf;
        public string EventSignal;
        // The town someone asked around in, and the subject.
        public string EventTown;
        public string EventTopic;
        // The variables of the world.
        public readonly Dictionary<string, int> DicValueByVariable;
        // The latest steps of the runs, oldest first. TraceRevision rises with each step, so lists know to rebuild.
        public readonly List<LogicTraceEntry> ListTrace;
        public int TraceRevision;
        // What a test run in the world editor changed, or null outside a test run.
        public LogicTestRecord TestRecord;
        // The character who set off the event that started the playing cutscene, for its steps that name the event character.
        public PlayerCharacter CutsceneCharacter;

        readonly AreaPresence Presence;
        readonly List<LogicDoorChange> ListDoorChange;
        readonly List<LogicDoorChange> ListFiredDoorChange;
        bool Started;
        // Set while the admin is open: the next frame takes the hour and who stands where without firing events.
        bool Resync;
        int LastHour;

        public WorldLogic()
        {
            ListArea = new List<WorldArea>();
            ListMapScript = new List<MapScript>();
            ListMapEvent = new List<MapEvent>();
            DicMapEvent = new Dictionary<string, MapEvent>();
            DicMapEvent.Add(EventWorldStart, new WorldEvent(EventWorldStart, new string[] { "Started" }));
            DicMapEvent.Add(EventEnterArea, new AreaEvent(this, EventEnterArea, "Entered"));
            DicMapEvent.Add(EventLeaveArea, new AreaEvent(this, EventLeaveArea, "Left"));
            DicMapEvent.Add(EventHourReached, new HourEvent(this));
            DicMapEvent.Add(EventDoorOpened, new DoorEvent(this, EventDoorOpened, "Opened"));
            DicMapEvent.Add(EventDoorClosed, new DoorEvent(this, EventDoorClosed, "Closed"));
            DicMapEvent.Add(EventSceneSignal, new SceneSignalEvent(this));
            DicMapEvent.Add(EventInformationGathered, new InformationEvent(this));
            DicValueByVariable = new Dictionary<string, int>();
            ListTrace = new List<LogicTraceEntry>();
            TestRecord = null;
            Presence = new AreaPresence();
            ListDoorChange = new List<LogicDoorChange>();
            ListFiredDoorChange = new List<LogicDoorChange>();
            EventHour = -1;
            EventSignal = string.Empty;
            EventTown = string.Empty;
            EventTopic = string.Empty;
        }

        // The conditions and actions of the Scripts plugins, loaded the first time the graph is read or edited.
        public void LoadNodeTypes()
        {
            if (DicMapCondition != null)
            {
                return;
            }
            DicMapCondition = MapScript.LoadConditions<WorldCondition>(this);
            DicMapTrigger = MapScript.LoadTriggers<WorldTrigger>(this);
        }

        // The core, visual novel and world cutscene scripts, loaded the first time a cutscene plays.
        void LoadCutsceneScripts()
        {
            if (DicCutsceneScript != null)
            {
                return;
            }
            DicCutsceneScript = new Dictionary<string, CutsceneScript>();
            AddCutsceneScripts(new ScriptingScriptHolder().GetNameAndContent());
            AddCutsceneScripts(new VisualNovelCutsceneScriptHolder().GetNameAndContent());
            foreach (CutsceneScript WorldScript in CutsceneScriptHolder.LoadAllScripts(typeof(LifeSimCutsceneScriptHolder), this).Values)
            {
                DicCutsceneScript.Add(WorldScript.Name, WorldScript);
            }
        }

        void AddCutsceneScripts(KeyValuePair<string, List<CutsceneScript>> HolderScripts)
        {
            foreach (CutsceneScript HolderScript in HolderScripts.Value)
            {
                DicCutsceneScript.Add(HolderScript.Name, HolderScript);
            }
        }

        // Pushes the cutscene over the world, which keeps running under it. Refuses when the world is not running or the file
        // Content/Cutscenes/<path>.pec does not exist.
        public bool StartCutscene(string CutscenePath, OnCutsceneEndedDelegate OnCutsceneEnded, out string Refusal)
        {
            Refusal = string.Empty;
            if (Manager == null)
            {
                Refusal = "The world is not running.";
                return false;
            }
            if (!File.Exists("Content/Cutscenes/" + CutscenePath + ".pec"))
            {
                Refusal = "The cutscene " + CutscenePath + " does not exist.";
                return false;
            }
            LoadCutsceneScripts();
            CutsceneCharacter = EventCharacter;
            Manager.PushScreen(new Cutscene(OnCutsceneEnded, CutscenePath, DicCutsceneScript));
            return true;
        }

        // Plays the scene of the run for the player who set off the event, over the world, which keeps running. The run tells the graph when it starts, ends
        // or closes because someone in it is away. Refuses when that player can't watch it now or when there is nowhere to play it.
        public bool OpenScene(LogicSceneRun SceneRun, SceneOrigins SceneOrigin, out string Refusal)
        {
            PlayerOverseer WatchingPlayer = GetPlayerControlling(SceneRun.WatchingCharacter);
            if (WatchingPlayer == null)
            {
                Refusal = "No player controls who set this off.";
                return false;
            }

            MapInfo WatchingChunk = SceneRun.WatchingCharacter.SharedMapContex.CurrentMapInfo;
            BuildingZone Lot = BuildingZones.At(WatchingChunk, SceneRun.WatchingCharacter.Position.X, SceneRun.WatchingCharacter.Position.Y);
            SceneAnchor Anchor;
            if (SceneOrigin == SceneOrigins.Area)
            {
                if (EventArea == null)
                {
                    Refusal = "No area set this off.";
                    return false;
                }
                Anchor = SceneAnchor.FromArea(EventArea);
            }
            else
            {
                if (Lot == null)
                {
                    Refusal = SceneRun.WatchingCharacter.Name + " is not in a building.";
                    return false;
                }
                Anchor = SceneAnchor.FromLot(Lot);
            }

            return PlayScene(WatchingPlayer, SceneRun, Lot, Anchor, out Refusal);
        }

        // Lot: the building whose workers the scene names, or null outside of one. Anchor: what the scene counts its positions from.
        public bool PlayScene(PlayerOverseer WatchingPlayer, SceneRun SceneRun, BuildingZone Lot, SceneAnchor Anchor, out string Refusal)
        {
            if (!WatchingPlayer.IsPlayingInWorld())
            {
                Refusal = "The player is in a menu.";
                return false;
            }
            if (!SceneCatalog.HasFile(SceneRun.SceneName))
            {
                Refusal = "The scene " + SceneRun.SceneName + " does not exist.";
                return false;
            }

            Refusal = string.Empty;
            WatchingPlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelPlayScene(WatchingPlayer, Manager, WatchingPlayer.ActionHolder, SceneRun, Lot, Anchor));
            return true;
        }

        // The player whose view follows the character now, or null.
        PlayerOverseer GetPlayerControlling(PlayerCharacter Person)
        {
            if (Person == null)
            {
                return null;
            }
            foreach (PlayerOverseer LocalPlayer in Manager.ListLocalPlayer)
            {
                if (LocalPlayer.Session.InformationCharacter == Person)
                {
                    return LocalPlayer;
                }
            }
            return null;
        }

        // Binds the logic to the running game and fires World start again on the next simulated frame.
        public void Start(NavMapGameManager Manager)
        {
            this.Manager = Manager;
            Started = false;
            Resync = false;
            Presence.Clear();
            ListDoorChange.Clear();
        }

        // Runs the logic while the world editor is open as in a new world that just started, with its variables at 0, keeping what it changes.
        public void StartTest()
        {
            TestRecord = new LogicTestRecord(DicValueByVariable, Started);
            DicValueByVariable.Clear();
            Started = false;
            Resync = false;
            Presence.Clear();
            ListDoorChange.Clear();
            ListTrace.Clear();
            TraceRevision++;
        }

        // Puts back the doors, weather, characters, reputations and variables of the test run, then pauses with the admin.
        public void StopTest()
        {
            TestRecord.Restore(this);
            Started = TestRecord.KeptStarted;
            TestRecord = null;
            Pause();
        }

        public bool IsTesting()
        {
            return TestRecord != null;
        }

        // Whether a test run sent the character, so their idle goals wait until it stops.
        public bool HoldsForTest(PlayerCharacter Person)
        {
            return TestRecord != null && TestRecord.Holds(Person);
        }

        // Called before a run changes the story of the character.
        public void KeepStoryForTest(PlayerCharacter StoryCharacter)
        {
            if (TestRecord != null)
            {
                TestRecord.KeepStory(StoryCharacter);
            }
        }

        // Called before a run changes what a town or a group thinks of the household.
        public void KeepReputationForTest(ReputationScore Score)
        {
            if (TestRecord != null)
            {
                TestRecord.KeepReputation(Score);
            }
        }

        public void KeepDoorForTest(MapInfo Chunk, FurnitureItem Leaf)
        {
            if (TestRecord != null)
            {
                TestRecord.KeepDoor(Chunk, Leaf);
            }
        }

        // Runs while the admin is open instead of Update, so edits and admin playtests do not fire events.
        public void Pause()
        {
            Resync = true;
            ListDoorChange.Clear();
        }

        public void Update(List<MapInfo> ListUpdatedMap, HashSet<MapInfo> SetSimulatedChunk, double Hour)
        {
            int WholeHour = Convert.ToInt32(Math.Floor(Hour)) % 24;
            if (!Started)
            {
                Started = true;
                Resync = false;
                LastHour = WholeHour;
                FireEvent(EventWorldStart, null, null, null);
            }
            if (Resync)
            {
                Resync = false;
                LastHour = WholeHour;
                Presence.Update(this, ListUpdatedMap, SetSimulatedChunk, false);
                return;
            }

            int CrossedHours = (WholeHour - LastHour + 24) % 24;
            for (int H = 1; H <= CrossedHours; H++)
            {
                FireHour((LastHour + H) % 24);
            }
            LastHour = WholeHour;

            ListFiredDoorChange.Clear();
            ListFiredDoorChange.AddRange(ListDoorChange);
            ListDoorChange.Clear();
            foreach (LogicDoorChange FiredChange in ListFiredDoorChange)
            {
                FireDoorChange(FiredChange);
            }

            Presence.Update(this, ListUpdatedMap, SetSimulatedChunk, true);
        }

        // Keeps a door that swung this frame for Door opened or Door closed on the next update.
        public void QueueDoorChange(PlayerCharacter Person, MapInfo Chunk, FurnitureItem Leaf, FurnitureItem OtherLeaf, bool Open)
        {
            ListDoorChange.Add(new LogicDoorChange(Person, Chunk, Leaf, OtherLeaf, Open));
        }

        void FireHour(int ReachedHour)
        {
            EventHour = ReachedHour;
            FireEvent(EventHourReached, null, null, null);
            EventHour = -1;
        }

        void FireDoorChange(LogicDoorChange FiredChange)
        {
            EventDoorLeaf = FiredChange.Leaf;
            EventOtherDoorLeaf = FiredChange.OtherLeaf;
            if (FiredChange.Open)
            {
                FireEvent(EventDoorOpened, FiredChange.Person, null, FiredChange.Chunk);
            }
            else
            {
                FireEvent(EventDoorClosed, FiredChange.Person, null, FiredChange.Chunk);
            }
            EventDoorLeaf = null;
            EventOtherDoorLeaf = null;
        }

        public void FireSceneSignal(string SignalName, PlayerCharacter WatchingCharacter, WorldArea Area, MapInfo Chunk)
        {
            EventSignal = SignalName;
            FireEvent(EventSceneSignal, WatchingCharacter, Area, Chunk);
            EventSignal = string.Empty;
        }

        // The people of a chunk that goes to sleep stop counting as inside, without firing Leave area.
        public void FireInformationGathered(PlayerCharacter Asker, string Topic, bool IsTrue)
        {
            EventTown = TownLife.Book.Towns[TownLife.GetTownAround(Asker)].Name;
            EventTopic = Topic;
            EventCharacter = Asker;
            EventChunk = Asker.SharedMapContex.CurrentMapInfo;
            if (IsTrue)
            {
                UpdateMapEvent(EventInformationGathered, 0);
            }
            else
            {
                UpdateMapEvent(EventInformationGathered, 1);
            }

            EventTown = string.Empty;
            EventTopic = string.Empty;
            EventCharacter = null;
            EventChunk = null;
        }

        public void ForgetChunk(MapInfo SleepingChunk)
        {
            Presence.ForgetChunk(SleepingChunk);
        }

        public void FireEvent(string EventName, PlayerCharacter Person, WorldArea Area, MapInfo Chunk)
        {
            EventCharacter = Person;
            EventArea = Area;
            EventChunk = Chunk;
            UpdateMapEvent(EventName, 0);
            EventCharacter = null;
            EventArea = null;
            EventChunk = null;
        }

        public void UpdateMapEvent(string EventType, int Index)
        {
            for (int E = ListMapEvent.Count - 1; E >= 0; --E)
            {
                if (ListMapEvent[E].Name != EventType || !ListMapEvent[E].IsValid())
                {
                    continue;
                }

                ExecuteFollowingScripts(ListMapEvent[E], Index);
            }
        }

        // Continues through the output and writes the step to the trace.
        public void ExecuteFollowingScripts(MapScript InputScript, int Index)
        {
            AddTrace(InputScript, Index, string.Empty);
            RunLinks(InputScript, Index);
        }

        // Continues through the output later, such as when a cutscene ends, with the context of the event that started the step.
        public void ExecuteFollowingScriptsFor(PlayerCharacter Person, WorldArea Area, MapInfo Chunk, MapScript InputScript, int Index)
        {
            EventCharacter = Person;
            EventArea = Area;
            EventChunk = Chunk;
            ExecuteFollowingScripts(InputScript, Index);
            EventCharacter = null;
            EventArea = null;
            EventChunk = null;
        }

        // Continues through a refusal output and writes why to the trace.
        public void ExecuteRefusedScripts(MapScript InputScript, int Index, string Refusal)
        {
            AddTrace(InputScript, Index, Refusal);
            RunLinks(InputScript, Index);
        }

        // Continues through a refusal output later, such as when someone a scene needs is away, with the context of the event that started the step.
        public void ExecuteRefusedScriptsFor(PlayerCharacter Person, WorldArea Area, MapInfo Chunk, MapScript InputScript, int Index, string Refusal)
        {
            EventCharacter = Person;
            EventArea = Area;
            EventChunk = Chunk;
            ExecuteRefusedScripts(InputScript, Index, Refusal);
            EventCharacter = null;
            EventArea = null;
            EventChunk = null;
        }

        void RunLinks(MapScript InputScript, int Index)
        {
            foreach (EventInfo ActiveLink in InputScript.ArrayEvents[Index])
            {
                MapScript LinkedScript = ListMapScript[ActiveLink.LinkedScriptIndex];
                if (LinkedScript.MapScriptType == MapScriptTypes.Condition || LinkedScript.MapScriptType == MapScriptTypes.Trigger)
                {
                    LinkedScript.Update(ActiveLink.LinkedScriptTriggerIndex);
                }
            }
        }

        void AddTrace(MapScript InputScript, int Index, string Refusal)
        {
            int NodeIndex = ListMapScript.IndexOf(InputScript);
            string Text = GetClockText() + (NodeIndex + 1) + ". " + InputScript.Name + " > " + InputScript.ArrayNameCondition[Index];
            if (EventCharacter != null)
            {
                Text += " (" + EventCharacter.Name + ")";
            }
            if (Refusal.Length > 0)
            {
                Text += ": " + Refusal;
            }
            if (ListTrace.Count == TraceLimit)
            {
                ListTrace.RemoveAt(0);
            }
            ListTrace.Add(new LogicTraceEntry(NodeIndex, Text));
            TraceRevision++;
        }

        string GetClockText()
        {
            if (Manager == null)
            {
                return string.Empty;
            }
            int Minutes = Convert.ToInt32(Math.Floor(Manager.Clock.Hour * 60d));
            return (Minutes / 60).ToString("00") + ":" + (Minutes % 60).ToString("00") + " ";
        }

        public WorldArea GetArea(string AreaName)
        {
            foreach (WorldArea ActiveArea in ListArea)
            {
                if (ActiveArea.Name == AreaName)
                {
                    return ActiveArea;
                }
            }
            return null;
        }

        public double GetHour()
        {
            return Manager.Clock.Hour;
        }

        public bool IsPlayer(PlayerCharacter Person)
        {
            foreach (PlayerOverseer LocalPlayer in Manager.ListLocalPlayer)
            {
                if (LocalPlayer.ListControlledCharacter.Contains(Person))
                {
                    return true;
                }
            }
            return false;
        }

        // The key a saved reference uses for this person: town/<id> or character/<guid>.
        public static string GetPersonKey(PlayerCharacter Person)
        {
            return PlaytestStart.Key(Person);
        }

        public void SetGlobalWeather(WorldWeather.Presets Preset)
        {
            if (TestRecord != null)
            {
                TestRecord.KeepWeather(Manager.Clock.Weather.Override);
            }
            Manager.Clock.Weather.Override = WorldWeather.PeriodFor(System.Convert.ToInt32(Preset));
        }

        // Whether the event can read and set these variables: those of a player need one who set it off.
        public bool HasVariables(VariableOwners VariableOwner)
        {
            return VariableOwner == VariableOwners.World || IsEventFromPlayer();
        }

        public bool IsEventFromPlayer()
        {
            return EventCharacter != null && IsPlayer(EventCharacter);
        }

        Dictionary<string, int> GetVariables(VariableOwners VariableOwner)
        {
            if (VariableOwner == VariableOwners.Player)
            {
                return EventCharacter.Story.DicValueByVariable;
            }
            return DicValueByVariable;
        }

        public int GetVariable(VariableOwners VariableOwner, string VariableName)
        {
            int Value;
            if (GetVariables(VariableOwner).TryGetValue(VariableName, out Value))
            {
                return Value;
            }
            return 0;
        }

        public void SetVariable(VariableOwners VariableOwner, string VariableName, int Value)
        {
            if (VariableOwner == VariableOwners.Player)
            {
                KeepStoryForTest(EventCharacter);
            }
            GetVariables(VariableOwner)[VariableName] = Value;
        }

        // A loaded character with the saved key, or null.
        public PlayerCharacter FindLoadedPerson(WorldPersonReference Person)
        {
            foreach (MapInfo LoadedChunk in WorldStream.ByCoord.Values)
            {
                foreach (PlayerCharacter LoadedPerson in LoadedChunk.People)
                {
                    if (Person.IsPerson(LoadedPerson))
                    {
                        return LoadedPerson;
                    }
                }
            }
            return null;
        }

        // Interrupts what the character is doing to walk to the point, then lets them return to their plans.
        public bool SendPerson(PlayerCharacter Walker, WorldPointReference Destination, out string Refusal)
        {
            Refusal = string.Empty;
            MapInfo TargetChunk = Destination.GetLoadedChunk();
            if (TargetChunk == null)
            {
                Refusal = "The point is not loaded.";
                return false;
            }
            if (IsPlayer(Walker))
            {
                Refusal = "Players walk where they want.";
                return false;
            }
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!CharacterJourney.AppendTravelSteps(Walker, TargetChunk, Destination.Position, ListSteps, null, null, false) || ListSteps.Count == 0)
            {
                Refusal = Walker.Name + " has no path to the point.";
                return false;
            }
            AIObjective Errand = new AIObjective();
            Errand.GoalName = ErrandGoal;
            Errand.HasFixedPlan = true;
            Errand.ListRemainingStep = StanceSequence.Splice(Walker.Movement.CurrentPose, ListSteps);
            if (TestRecord != null)
            {
                TestRecord.KeepErrand(new LogicErrand(Walker, Errand));
            }
            Walker.Orders.PushShortTerm(Errand);
            Errand.ListRemainingStep[0].OnStarted();
            return true;
        }

        public void AddMessage(string Message)
        {
            if (EventCharacter != null)
            {
                EventCharacter.Logs.AddLog(Message);
            }
        }

        public void Read(BinaryReader BR)
        {
            ListArea.Clear();
            int AreaCount = BR.ReadInt32();
            for (int A = 0; A < AreaCount; A++)
            {
                ListArea.Add(new WorldArea(BR));
            }
            int ScriptCount = BR.ReadInt32();
            BR.BaseStream.Seek(-4, SeekOrigin.Current);
            if (ScriptCount > 0)
            {
                LoadNodeTypes();
            }
            List<MapEvent> ListReadEvent;
            ListMapScript = MapScript.LoadMapScripts(BR, DicMapEvent, DicMapCondition, DicMapTrigger, out ListReadEvent);
            ListMapEvent = ListReadEvent;
            Presence.Clear();
            Revision++;
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(ListArea.Count);
            foreach (WorldArea ActiveArea in ListArea)
            {
                ActiveArea.Write(BW);
            }
            MapScript.SaveMapScripts(BW, ListMapScript);
        }

        // Apart from Read and Write, which the undo of the world editor compares: the values are not an edit.
        public void ReadVariables(BinaryReader BR)
        {
            int VariableCount = BR.ReadInt32();
            for (int V = 0; V < VariableCount; V++)
            {
                DicValueByVariable.Add(BR.ReadString(), BR.ReadInt32());
            }
        }

        // A save during a test run writes the values from before it.
        public void WriteVariables(BinaryWriter BW)
        {
            Dictionary<string, int> DicSavedValueByVariable = DicValueByVariable;
            if (TestRecord != null)
            {
                DicSavedValueByVariable = TestRecord.DicKeptValueByVariable;
            }
            BW.Write(DicSavedValueByVariable.Count);
            foreach (KeyValuePair<string, int> SavedVariable in DicSavedValueByVariable)
            {
                BW.Write(SavedVariable.Key);
                BW.Write(SavedVariable.Value);
            }
        }
    }
}
