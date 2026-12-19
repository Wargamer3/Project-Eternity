using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The world's gameplay logic: the named areas and the graph of events, conditions and actions that the world editor wires.
    // The game fires an event by name; the event runs the conditions and actions linked to its output, which read the context
    // below (who set it off, in which area, chunk, hour or door) the way Battle Map scripts read the active squad. Variables are named
    // numbers that start at 0 when the world starts; they are not saved.
    public class WorldLogic
    {
        public const string EventWorldStart = "World start";
        public const string EventEnterArea = "Enter area";
        public const string EventLeaveArea = "Leave area";
        public const string EventHourReached = "Hour reached";
        public const string EventDoorOpened = "Door opened";
        public const string EventDoorClosed = "Door closed";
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
            DicValueByVariable = new Dictionary<string, int>();
            ListTrace = new List<LogicTraceEntry>();
            TestRecord = null;
            Presence = new AreaPresence();
            ListDoorChange = new List<LogicDoorChange>();
            ListFiredDoorChange = new List<LogicDoorChange>();
            EventHour = -1;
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

        // Binds the logic to the running game, clears the variables and fires World start again on the next simulated frame.
        public void Start(NavMapGameManager Manager)
        {
            this.Manager = Manager;
            Started = false;
            Resync = false;
            Presence.Clear();
            ListDoorChange.Clear();
            DicValueByVariable.Clear();
        }

        // Runs the logic while the world editor is open as if the world had just started, keeping what it changes.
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

        // Puts back the doors, weather, characters and variables of the test run, then pauses with the admin.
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

        // The people of a chunk that goes to sleep stop counting as inside, without firing Leave area.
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

        public int GetVariable(string VariableName)
        {
            int Value;
            if (DicValueByVariable.TryGetValue(VariableName, out Value))
            {
                return Value;
            }
            return 0;
        }

        public void SetVariable(string VariableName, int Value)
        {
            DicValueByVariable[VariableName] = Value;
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
    }
}
