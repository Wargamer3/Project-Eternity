using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A row of the Logic page's list: an area, a node, a node type to add, a name to give a setting, a step of the trace, a town or a group, or a group's member.
    sealed class LogicRow
    {
        internal enum Kinds { Area, Node, Choice, OfferedName, Trace, Group, Member }

        internal readonly Kinds Kind;
        internal readonly int Index;

        internal LogicRow(Kinds Kind, int Index)
        {
            this.Kind = Kind;
            this.Index = Index;
        }
    }

    // The Logic page: the areas that logic events watch, drawn on the ground in the Areas view, and the graph of events, conditions
    // and actions, shown as a canvas over the view in the Graph view. Settings are edited in the right panel. The Groups view holds what
    // the towns and the other groups think of the household, saved with the towns. Every change is one undoable edit.
    // The logic runs in play and in Play here. While the editor is open it runs only during a test run,
    // which puts back the doors, weather, characters, reputations and variables it changed when it stops. The trace lists the steps of the runs.
    sealed class LogicPage
    {
        internal enum Views { Areas, Graph, Groups }
        internal enum Commands
        {
            AddNode, Rectangle, Circle, Move, Reshape, Rename, LowestFloorDown, LowestFloorUp, HighestFloorDown, HighestFloorUp, DeleteArea, UnlinkNode, DeleteNode, Test, Trace, Role, Team,
            AddGroup, RenameGroup, GroupPoints, AddMember, RemoveMember, DeleteGroup
        }
        internal enum Picks { None, Door, Person, Point, Member }
        // What the open text prompt asks for.
        enum Prompts { AreaName, Setting, GroupName, GroupPoints }

        // The rings around what a node names stand clear of a character's body.
        const float RingRadius = PhysicsManager.CharacterRadius * 1.5f;

        readonly WorldEditHistory History;
        readonly EditorTextPrompt TextPrompt;
        internal readonly LogicAreaTool AreaTool;
        internal readonly ReputationGroupTool GroupTool;
        readonly List<LogicNodeChoice> ListNodeChoice;
        // The names the list offers for the picked setting. Empty while it shows the areas and the nodes.
        readonly List<string> ListOfferedName;
        // The name of the town or the group, or the id of the member, that each row of the Groups view stands for.
        readonly List<string> ListGroupRowKey;
        internal readonly List<LogicRow> ListRows;
        internal WorldLogic Logic;
        internal Views View;
        internal bool Adding;
        internal Picks Pick;
        internal int SelectedArea;
        internal int SelectedNode;
        internal int LinkSourceNode;
        internal int LinkSourceOutput;
        internal int ListedRevision;
        internal int ListedTraceRevision;
        int ListedReputationRevision;
        internal bool ShowsTrace;
        // The history revision the test run started at. Any edit stops the run.
        int TestRevision;
        internal Point Scroll;
        internal string Hint;
        int PickedProperty;
        int DraggedNode;
        bool Panning;
        bool Dragged;
        Point DragStart;
        Point DragOrigin;
        byte[] ArrayBeforeDrag;
        Task<string> PendingText;
        int PendingProperty;
        Prompts PendingPrompt;

        internal LogicPage(WorldEditHistory History, EditorTextPrompt TextPrompt)
        {
            this.History = History;
            this.TextPrompt = TextPrompt;
            AreaTool = new LogicAreaTool();
            GroupTool = new ReputationGroupTool(History);
            ListNodeChoice = new List<LogicNodeChoice>();
            ListOfferedName = new List<string>();
            ListGroupRowKey = new List<string>();
            ListRows = new List<LogicRow>();
            SelectedArea = -1;
            SelectedNode = -1;
            DraggedNode = -1;
            Cancel();
        }

        internal void Open(WorldLogic Logic)
        {
            this.Logic = Logic;
            Reconcile();
            Cancel();
        }

        internal void Cancel()
        {
            AreaTool.Cancel();
            Adding = false;
            StopOffering();
            Pick = Picks.None;
            LinkSourceNode = -1;
            LinkSourceOutput = -1;
            DraggedNode = -1;
            Panning = false;
            Hint = "Draw areas in the Areas view. Add events, conditions and actions with + Node, then link an output to an input in the Graph view.";
        }

        internal bool IsBusy()
        {
            return Adding || ListOfferedName.Count > 0 || Pick != Picks.None || LinkSourceNode >= 0 || AreaTool.Mode != LogicAreaTool.Modes.Select;
        }

        // Areas and nodes picked by index stay valid after an undo reads the logic back, as long as they still exist.
        internal void Reconcile()
        {
            if (SelectedArea >= Logic.ListArea.Count)
            {
                SelectedArea = -1;
            }
            if (SelectedNode >= Logic.ListMapScript.Count)
            {
                SelectedNode = -1;
            }
            if (LinkSourceNode >= Logic.ListMapScript.Count)
            {
                LinkSourceNode = -1;
            }
            GroupTool.Reconcile();
        }

        internal bool PicksGround()
        {
            return View == Views.Areas && Pick == Picks.None;
        }

        internal bool PicksPerson()
        {
            return Pick == Picks.Person || Pick == Picks.Member;
        }

        internal bool NeedsRows()
        {
            return ListedRevision != Logic.Revision || (ShowsTrace && ListedTraceRevision != Logic.TraceRevision)
                || (View == Views.Groups && ListedReputationRevision != GroupTool.GetReputations().Revision);
        }

        internal void AddRows(List<string> ListLabels, string Search)
        {
            ListedRevision = Logic.Revision;
            ListedTraceRevision = Logic.TraceRevision;
            ListedReputationRevision = GroupTool.GetReputations().Revision;
            ListRows.Clear();
            if (Adding)
            {
                for (int C = 0; C < ListNodeChoice.Count; C++)
                {
                    AddRow(ListLabels, ListNodeChoice[C].GetLabel(), LogicRow.Kinds.Choice, C, Search);
                }
                return;
            }
            if (ListOfferedName.Count > 0)
            {
                for (int O = 0; O < ListOfferedName.Count; O++)
                {
                    AddRow(ListLabels, ListOfferedName[O], LogicRow.Kinds.OfferedName, O, Search);
                }
                return;
            }
            if (ShowsTrace)
            {
                for (int T = Logic.ListTrace.Count - 1; T >= 0; T--)
                {
                    AddRow(ListLabels, Logic.ListTrace[T].Text, LogicRow.Kinds.Trace, T, Search);
                }
                return;
            }
            if (View == Views.Groups)
            {
                AddGroupRows(ListLabels, Search);
                return;
            }
            for (int A = 0; A < Logic.ListArea.Count; A++)
            {
                AddRow(ListLabels, "Area / " + Logic.ListArea[A].Name, LogicRow.Kinds.Area, A, Search);
            }
            for (int N = 0; N < Logic.ListMapScript.Count; N++)
            {
                AddRow(ListLabels, (N + 1) + ". " + LogicGraph.GetNodeLabel(Logic.ListMapScript[N]), LogicRow.Kinds.Node, N, Search);
            }
        }

        // The towns and the groups, with the members of the picked group under it.
        void AddGroupRows(List<string> ListLabels, string Search)
        {
            ListGroupRowKey.Clear();
            foreach (string GroupName in GroupTool.GetReputations().GetNames())
            {
                AddRow(ListLabels, GroupName + ": " + GroupTool.GetReputations().GetScore(GroupName).GetLabel(), LogicRow.Kinds.Group, ListGroupRowKey.Count, Search);
                ListGroupRowKey.Add(GroupName);
                if (GroupName != GroupTool.SelectedName || !GroupTool.HasGroupSelected())
                {
                    continue;
                }
                foreach (string MemberId in GroupTool.GetGroup().ListMemberId)
                {
                    AddRow(ListLabels, "   " + ReputationGroupTool.GetMemberName(MemberId), LogicRow.Kinds.Member, ListGroupRowKey.Count, Search);
                    ListGroupRowKey.Add(MemberId);
                }
            }
        }

        void AddRow(List<string> ListLabels, string Label, LogicRow.Kinds Kind, int Index, string Search)
        {
            if (Label.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                ListLabels.Add(Label);
                ListRows.Add(new LogicRow(Kind, Index));
            }
        }

        internal int GetSelectedRow()
        {
            for (int R = 0; R < ListRows.Count; R++)
            {
                if ((ListRows[R].Kind == LogicRow.Kinds.Area && ListRows[R].Index == SelectedArea && View == Views.Areas)
                    || (ListRows[R].Kind == LogicRow.Kinds.Node && ListRows[R].Index == SelectedNode && View == Views.Graph)
                    || (ListRows[R].Kind == LogicRow.Kinds.Group && GroupTool.SelectedMemberId.Length == 0 && ListGroupRowKey[ListRows[R].Index] == GroupTool.SelectedName)
                    || (ListRows[R].Kind == LogicRow.Kinds.Member && ListGroupRowKey[ListRows[R].Index] == GroupTool.SelectedMemberId))
                {
                    return R;
                }
            }
            return -1;
        }

        internal string Choose(int Row, Point CanvasCenter)
        {
            LogicRow ChosenRow = ListRows[Row];
            if (ChosenRow.Kind == LogicRow.Kinds.Area)
            {
                SelectedArea = ChosenRow.Index;
                View = Views.Areas;
                return "Selected area " + Logic.ListArea[SelectedArea].Name + ".";
            }
            if (ChosenRow.Kind == LogicRow.Kinds.Group)
            {
                Pick = Picks.None;
                GroupTool.Select(ListGroupRowKey[ChosenRow.Index]);
                ListedRevision = -1;
                return string.Empty;
            }
            if (ChosenRow.Kind == LogicRow.Kinds.Member)
            {
                GroupTool.SelectedMemberId = ListGroupRowKey[ChosenRow.Index];
                return string.Empty;
            }
            if (ChosenRow.Kind == LogicRow.Kinds.Node)
            {
                SelectNode(ChosenRow.Index);
                View = Views.Graph;
                return GetNodeHint();
            }
            if (ChosenRow.Kind == LogicRow.Kinds.Trace)
            {
                LogicTraceEntry Step = Logic.ListTrace[ChosenRow.Index];
                if (Step.NodeIndex < 0 || Step.NodeIndex >= Logic.ListMapScript.Count)
                {
                    return "That node no longer exists.";
                }
                SelectNode(Step.NodeIndex);
                View = Views.Graph;
                return Step.Text;
            }
            if (ChosenRow.Kind == LogicRow.Kinds.OfferedName)
            {
                return SetOfferedName(ListOfferedName[ChosenRow.Index]);
            }
            LogicNodeChoice Choice = ListNodeChoice[ChosenRow.Index];
            int Stagger = (Logic.ListMapScript.Count % 4) * 12;
            Point Position = new Point(CanvasCenter.X + Scroll.X - LogicGraph.NodeWidth / 2 + Stagger, CanvasCenter.Y + Scroll.Y - 40 + Stagger);
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            LogicGraph.AddNode(Logic, Choice, Position);
            Commit("add " + Choice.Name, ArrayBefore);
            Adding = false;
            View = Views.Graph;
            SelectNode(Logic.ListMapScript.Count - 1);
            return "Added " + Choice.Name + ". " + GetNodeHint();
        }

        // Shows a node in the Graph view, scrolled so that it sits near the top left of the canvas.
        internal void ShowNode(int NodeIndex)
        {
            Cancel();
            ShowsTrace = false;
            SelectNode(NodeIndex);
            View = Views.Graph;
            MapScript Script = Logic.ListMapScript[NodeIndex];
            Scroll = new Point(Script.ScriptSize.X - 40, Script.ScriptSize.Y - 40);
        }

        void SelectNode(int NodeIndex)
        {
            SelectedNode = NodeIndex;
            LinkSourceNode = -1;
            Pick = Picks.None;
            StopOffering();
        }

        string GetNodeHint()
        {
            return "Click an output, then an input, to link nodes. Drag a node's title to move it.";
        }

        internal string Activate(EditorButton Button, int Floor, Point PointerUnits)
        {
            switch (Button.Control)
            {
                case EditorControls.LogicView:
                    View = Enum.GetValues<Views>()[Button.Value];
                    ShowsTrace = ShowsTrace && View != Views.Groups;
                    Cancel();
                    if (View == Views.Groups)
                    {
                        return "Each town and each group has its own opinion of the household. Favors and disservices change it.";
                    }
                    return string.Empty;

                case EditorControls.LogicCommand:
                    return RunCommand(Enum.GetValues<Commands>()[Button.Value], Floor);

                case EditorControls.LogicProperty:
                    return EditProperty(Button.Value);

                case EditorControls.LogicNode:
                    return PressNode(Button.Value, PointerUnits);

                case EditorControls.LogicOutput:
                    LinkSourceNode = Button.Value / LogicGraph.MaxPorts;
                    LinkSourceOutput = Button.Value % LogicGraph.MaxPorts;
                    SelectedNode = LinkSourceNode;
                    return "Click the input this output runs. Esc cancels.";

                default:
                    return LinkTo(Button.Value / LogicGraph.MaxPorts, Button.Value % LogicGraph.MaxPorts);
            }
        }

        string PressNode(int NodeIndex, Point PointerUnits)
        {
            SelectNode(NodeIndex);
            DraggedNode = NodeIndex;
            Dragged = false;
            DragOrigin = new Point(Logic.ListMapScript[NodeIndex].ScriptSize.X, Logic.ListMapScript[NodeIndex].ScriptSize.Y);
            ArrayBeforeDrag = WorldLogicEdit.Save(Logic);
            DragStart = PointerUnits;
            return GetNodeHint();
        }

        string LinkTo(int TargetNode, int InputIndex)
        {
            if (LinkSourceNode < 0)
            {
                return "Click an output first, then this input.";
            }
            MapScript SourceScript = Logic.ListMapScript[LinkSourceNode];
            if (TargetNode == LinkSourceNode)
            {
                return "A node cannot run itself.";
            }
            if (LogicGraph.HasLink(SourceScript, LinkSourceOutput, TargetNode, InputIndex))
            {
                LinkSourceNode = -1;
                return "These ports are already linked.";
            }
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            SourceScript.ArrayEvents[LinkSourceOutput].Add(new EventInfo(TargetNode, InputIndex));
            Commit("link logic nodes", ArrayBefore);
            string Linked = "Linked " + SourceScript.Name + " to " + Logic.ListMapScript[TargetNode].Name + ".";
            LinkSourceNode = -1;
            return Linked;
        }

        string RunCommand(Commands Command, int Floor)
        {
            switch (Command)
            {
                case Commands.AddNode:
                    Adding = !Adding;
                    StopOffering();
                    if (Adding)
                    {
                        Logic.LoadNodeTypes();
                        LogicGraph.AddChoices(Logic, ListNodeChoice);
                        return "Choose the event, condition or action to add in the list.";
                    }
                    return string.Empty;

                case Commands.Rectangle:
                    View = Views.Areas;
                    AreaTool.Mode = LogicAreaTool.Modes.Rectangle;
                    return "Drag from one corner of the area to the opposite corner. Esc cancels.";

                case Commands.Circle:
                    View = Views.Areas;
                    AreaTool.Mode = LogicAreaTool.Modes.Circle;
                    return "Drag from the center of the area to its edge. Esc cancels.";

                case Commands.Move:
                    AreaTool.Mode = LogicAreaTool.Modes.Move;
                    return "Click the new center of the area. Esc cancels.";

                case Commands.Reshape:
                    AreaTool.Mode = LogicAreaTool.Modes.Reshape;
                    return "Redraw the boundary. Drag opposite corners, or from the circle center to its edge.";

                case Commands.Rename:
                    PendingPrompt = Prompts.AreaName;
                    PendingText = TextPrompt.Show("Rename area", "Events that name this area follow the new name.", Logic.ListArea[SelectedArea].Name);
                    return string.Empty;

                case Commands.LowestFloorDown:
                    return ChangeFloors(-1, 0);

                case Commands.LowestFloorUp:
                    return ChangeFloors(1, 0);

                case Commands.HighestFloorDown:
                    return ChangeFloors(0, -1);

                case Commands.HighestFloorUp:
                    return ChangeFloors(0, 1);

                case Commands.DeleteArea:
                    return DeleteArea();

                case Commands.Role:
                    return ChangeRole();

                case Commands.Team:
                    return ChangeTeam();

                case Commands.UnlinkNode:
                    return UnlinkNode();

                case Commands.Test:
                    return ToggleTest(History.Revision);

                case Commands.Trace:
                    ShowsTrace = !ShowsTrace;
                    Adding = false;
                    return string.Empty;

                case Commands.DeleteNode:
                    return DeleteNode();

                default:
                    return RunGroupCommand(Command);
            }
        }

        // A test run is over before the points change, so stopping it does not undo the edit.
        string RunGroupCommand(Commands Command)
        {
            StopTest();
            switch (Command)
            {
                case Commands.AddGroup:
                    return GroupTool.AddGroup();

                case Commands.RenameGroup:
                    PendingPrompt = Prompts.GroupName;
                    PendingText = TextPrompt.Show("Rename group", "Nodes that name this group follow the new name.", GroupTool.SelectedName);
                    return string.Empty;

                case Commands.GroupPoints:
                    PendingPrompt = Prompts.GroupPoints;
                    PendingText = TextPrompt.ShowNumber("Reputation points", "What " + GroupTool.SelectedName + " thinks of the household, from " + ReputationTable.LowestPoints + " to "
                        + ReputationTable.HighestPoints + ".", GroupTool.GetScore().Points.ToString());
                    return string.Empty;

                case Commands.AddMember:
                    if (Pick == Picks.Member)
                    {
                        Pick = Picks.None;
                        return string.Empty;
                    }
                    Pick = Picks.Member;
                    return "Click the residents who belong to " + GroupTool.SelectedName + ". Esc stops.";

                case Commands.RemoveMember:
                    return GroupTool.RemoveMember();

                default:
                    return GroupTool.DeleteGroup();
            }
        }

        string ToggleTest(int HistoryRevision)
        {
            if (Logic.IsTesting())
            {
                Logic.StopTest();
                return "Stopped the test. The doors, weather, characters, reputations and variables it changed are back.";
            }
            Logic.StartTest();
            TestRevision = HistoryRevision;
            ShowsTrace = true;
            return "Testing: the logic runs as when the world starts. Any edit, Save or leaving the page stops it.";
        }

        // Stops a running test after an edit, so it never runs a graph it did not start with. Gives the message to show, or empty.
        internal string CheckTest(int HistoryRevision)
        {
            if (Logic.IsTesting() && HistoryRevision != TestRevision)
            {
                Logic.StopTest();
                return "An edit stopped the test and put the world back.";
            }
            return string.Empty;
        }

        internal void StopTest()
        {
            if (Logic != null && Logic.IsTesting())
            {
                Logic.StopTest();
            }
        }

        string ChangeFloors(int LowestStep, int HighestStep)
        {
            WorldArea Area = Logic.ListArea[SelectedArea];
            int Lowest = Area.LowestFloor + LowestStep;
            int Highest = Area.HighestFloor + HighestStep;
            if (Lowest < 0 || Lowest > Highest)
            {
                return "The lowest floor must stay at or under the highest one.";
            }
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            Area.LowestFloor = Lowest;
            Area.HighestFloor = Highest;
            Commit("area floors", ArrayBefore);
            return Logic.ListArea[SelectedArea].Name + " covers " + GetFloorsLabel(Logic.ListArea[SelectedArea]) + ".";
        }

        // None, then a team's base, then an outpost of an Outpost match.
        string ChangeRole()
        {
            WorldArea Area = Logic.ListArea[SelectedArea];
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            if (Area.Role == WorldArea.Roles.None)
            {
                Area.Role = WorldArea.Roles.Base;
                Area.Team = ArenaTeam.ArrayTeamName[0];
            }
            else if (Area.Role == WorldArea.Roles.Base)
            {
                Area.Role = WorldArea.Roles.Outpost;
                Area.Team = string.Empty;
            }
            else
            {
                Area.Role = WorldArea.Roles.None;
                Area.Team = string.Empty;
            }
            Commit("area role", ArrayBefore);
            return Area.Name + " is now " + GetRoleLabel(Area) + ".";
        }

        string ChangeTeam()
        {
            WorldArea Area = Logic.ListArea[SelectedArea];
            if (Area.Role != WorldArea.Roles.Base)
            {
                return "Only a base belongs to a team.";
            }
            int TeamIndex = System.Array.IndexOf(ArenaTeam.ArrayTeamName, Area.Team);
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            Area.Team = ArenaTeam.ArrayTeamName[(TeamIndex + 1) % ArenaTeam.ArrayTeamName.Length];
            Commit("area team", ArrayBefore);
            return Area.Name + " is now " + GetRoleLabel(Area) + ".";
        }

        internal static string GetRoleLabel(WorldArea Area)
        {
            if (Area.Role == WorldArea.Roles.Base)
            {
                return "the " + Area.Team + " base";
            }
            if (Area.Role == WorldArea.Roles.Outpost)
            {
                return "an outpost";
            }
            return "a plain area";
        }

        internal static string GetFloorsLabel(WorldArea Area)
        {
            if (Area.LowestFloor == Area.HighestFloor)
            {
                return "floor " + (Area.LowestFloor + 1);
            }
            return "floors " + (Area.LowestFloor + 1) + " to " + (Area.HighestFloor + 1);
        }

        string DeleteArea()
        {
            string Name = Logic.ListArea[SelectedArea].Name;
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            Logic.ListArea.RemoveAt(SelectedArea);
            Commit("delete area", ArrayBefore);
            SelectedArea = -1;
            return "Deleted area " + Name + ". Events that name it no longer fire.";
        }

        internal string DeleteSelected()
        {
            if (View == Views.Graph && SelectedNode >= 0)
            {
                return DeleteNode();
            }
            if (View == Views.Areas && SelectedArea >= 0)
            {
                return DeleteArea();
            }
            if (View == Views.Groups && GroupTool.SelectedMemberId.Length > 0)
            {
                return RunGroupCommand(Commands.RemoveMember);
            }
            if (View == Views.Groups && GroupTool.HasGroupSelected())
            {
                return RunGroupCommand(Commands.DeleteGroup);
            }
            return string.Empty;
        }

        string UnlinkNode()
        {
            MapScript Script = Logic.ListMapScript[SelectedNode];
            if (LogicGraph.CountLinks(Script) == 0)
            {
                return "This node's outputs are not linked.";
            }
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            foreach (List<EventInfo> ListLink in Logic.ListMapScript[SelectedNode].ArrayEvents)
            {
                ListLink.Clear();
            }
            Commit("unlink logic node", ArrayBefore);
            return "Removed the links of " + Script.Name + "'s outputs.";
        }

        string DeleteNode()
        {
            string Name = Logic.ListMapScript[SelectedNode].Name;
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            LogicGraph.DeleteNode(Logic, SelectedNode);
            Commit("delete logic node", ArrayBefore);
            SelectedNode = -1;
            return "Deleted " + Name + " and its links.";
        }

        // A switch or a list setting changes in place; an area setting moves to the next area; a scene, an answer, a signal or an item is picked in the
        // page's list; a door or a person is picked in the world; text and numbers open the text prompt.
        string EditProperty(int PropertyIndex)
        {
            MapScript Script = Logic.ListMapScript[SelectedNode];
            PropertyDescriptor Property = LogicGraph.GetProperties(Script)[PropertyIndex];
            Type ValueType = Property.PropertyType;
            object Value = Property.GetValue(Script);
            if (ValueType == typeof(bool))
            {
                return ChangeProperty(Script, Property, !true.Equals(Value));
            }
            if (ValueType.IsEnum)
            {
                Array ArrayValues = Enum.GetValues(ValueType);
                return ChangeProperty(Script, Property, ArrayValues.GetValue((Array.IndexOf(ArrayValues, Value) + 1) % ArrayValues.Length));
            }
            if (ValueType == typeof(WorldAreaName))
            {
                if (Logic.ListArea.Count == 0)
                {
                    return "Draw an area first in the Areas view.";
                }
                int Next = 0;
                for (int A = 0; A < Logic.ListArea.Count; A++)
                {
                    if (Logic.ListArea[A].Name == Value.ToString())
                    {
                        Next = (A + 1) % Logic.ListArea.Count;
                    }
                }
                return ChangeProperty(Script, Property, new WorldAreaName(Logic.ListArea[Next].Name));
            }
            if (ValueType == typeof(LogicListedName))
            {
                Adding = false;
                StopOffering();
                ListOfferedName.AddRange(LogicGraph.GetListedNameSetting(Script, Property).GetOfferedNames());
                if (ListOfferedName.Count == 0)
                {
                    return "Nothing to list. " + Property.Description;
                }
                PickedProperty = PropertyIndex;
                return "Click a name in the list, or type to search it. Esc cancels.";
            }
            if (ValueType == typeof(WorldDoorReference) || ValueType == typeof(WorldPersonReference) || ValueType == typeof(WorldPointReference))
            {
                PickedProperty = PropertyIndex;
                View = Views.Areas;
                if (ValueType == typeof(WorldDoorReference))
                {
                    Pick = Picks.Door;
                    return "Click a door leaf in the world. Esc cancels.";
                }
                if (ValueType == typeof(WorldPointReference))
                {
                    Pick = Picks.Point;
                    return "Click the ground or a building floor to walk to. Esc cancels.";
                }
                Pick = Picks.Person;
                return "Click a character in the world. Esc cancels.";
            }
            PendingPrompt = Prompts.Setting;
            PendingProperty = PropertyIndex;
            if (ValueType == typeof(int))
            {
                PendingText = TextPrompt.ShowNumber(Property.DisplayName, Property.Description, Value.ToString());
            }
            else
            {
                PendingText = TextPrompt.Show(Property.DisplayName, Property.Description, Value.ToString());
            }
            return string.Empty;
        }

        void StopOffering()
        {
            ListOfferedName.Clear();
            ListedRevision = -1;
        }

        string SetOfferedName(string OfferedName)
        {
            MapScript Script = Logic.ListMapScript[SelectedNode];
            PropertyDescriptor Property = LogicGraph.GetProperties(Script)[PickedProperty];
            LogicListedName.Sources Source = LogicGraph.GetListedNameSetting(Script, Property).Source;
            StopOffering();
            return ChangeProperty(Script, Property, new LogicListedName(Source, OfferedName));
        }

        string ChangeProperty(MapScript Script, PropertyDescriptor Property, object NewValue)
        {
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            Property.SetValue(Script, NewValue);
            Commit("logic setting", ArrayBefore);
            return Property.DisplayName + ": " + Property.Description;
        }

        internal bool IsAsking()
        {
            return PendingText != null;
        }

        // Once the player answered the text prompt, applies the name, the points or the setting. Message is empty when they cancelled.
        internal bool HasAnswered(out string Message)
        {
            Message = string.Empty;
            if (!PendingText.IsCompleted)
            {
                return false;
            }
            string Answer = PendingText.GetAwaiter().GetResult();
            PendingText = null;
            if (Answer == null)
            {
                return true;
            }
            Answer = Answer.Trim();
            switch (PendingPrompt)
            {
                case Prompts.AreaName:
                    Message = RenameArea(Answer);
                    return true;

                case Prompts.GroupName:
                    Message = GroupTool.Rename(Answer, Logic);
                    return true;

                case Prompts.GroupPoints:
                    int Points;
                    if (!int.TryParse(Answer, out Points))
                    {
                        Message = "Type a whole number.";
                        return true;
                    }
                    Message = GroupTool.SetPoints(Points);
                    return true;

                default:
                    Message = AnswerSetting(Answer);
                    return true;
            }
        }

        string AnswerSetting(string Answer)
        {
            MapScript Script = Logic.ListMapScript[SelectedNode];
            PropertyDescriptor Property = LogicGraph.GetProperties(Script)[PendingProperty];
            if (Property.PropertyType == typeof(int))
            {
                int Number;
                if (!int.TryParse(Answer, out Number))
                {
                    return "Type a whole number.";
                }
                return ChangeProperty(Script, Property, Number);
            }
            return ChangeProperty(Script, Property, Answer);
        }

        string RenameArea(string NewName)
        {
            string OldName = Logic.ListArea[SelectedArea].Name;
            if (NewName.Length == 0 || NewName == OldName)
            {
                return string.Empty;
            }
            if (Logic.GetArea(NewName) != null)
            {
                return "Another area is already named " + NewName + ".";
            }
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            Logic.ListArea[SelectedArea].Name = NewName;
            LogicGraph.RenameArea(Logic, OldName, NewName);
            Commit("rename area", ArrayBefore);
            return "Renamed " + OldName + " to " + NewName + ".";
        }

        // A click in the view: a pick in the world, an area tool, or a click on the empty canvas.
        internal string Press(bool HasHit, ChunkSurfaceHit Hit, PlayerCharacter HoverPerson, Point PointerUnits)
        {
            if (Pick == Picks.Door)
            {
                if (!HasHit || Hit.Furniture == null || Hit.Furniture.Kind != BoxKind.DoorLeaf)
                {
                    return "That is not a door leaf. Click a door, or Esc to cancel.";
                }
                return SetPicked(WorldDoorReference.From(Hit.Furniture, Hit.Chunk));
            }
            if (Pick == Picks.Point)
            {
                if (!HasHit || Hit.Furniture != null || Hit.Normal.Y < .5f)
                {
                    return "Pick a walkable surface, or Esc to cancel.";
                }
                return SetPicked(WorldPointReference.From(Hit));
            }
            if (Pick == Picks.Person)
            {
                if (HoverPerson == null)
                {
                    return "Click a character, or Esc to cancel.";
                }
                return SetPicked(WorldPersonReference.From(HoverPerson));
            }
            if (Pick == Picks.Member)
            {
                if (HoverPerson == null)
                {
                    return "Click a resident, or Esc to stop.";
                }
                return GroupTool.AddMember(HoverPerson);
            }
            if (View == Views.Groups)
            {
                return string.Empty;
            }
            if (View == Views.Graph)
            {
                SelectedNode = -1;
                LinkSourceNode = -1;
                Panning = true;
                DragStart = PointerUnits;
                DragOrigin = Scroll;
                return string.Empty;
            }
            if (!HasHit)
            {
                return string.Empty;
            }
            if (AreaTool.Mode == LogicAreaTool.Modes.Select)
            {
                SelectedArea = AreaTool.GetAreaAtPointer(Logic.ListArea);
                return string.Empty;
            }
            if (AreaTool.Mode == LogicAreaTool.Modes.Move)
            {
                return MoveArea();
            }
            AreaTool.StartDrawing();
            return string.Empty;
        }

        string SetPicked(object PickedValue)
        {
            MapScript Script = Logic.ListMapScript[SelectedNode];
            PropertyDescriptor Property = LogicGraph.GetProperties(Script)[PickedProperty];
            Pick = Picks.None;
            View = Views.Graph;
            return ChangeProperty(Script, Property, PickedValue);
        }

        string MoveArea()
        {
            WorldArea Area = Logic.ListArea[SelectedArea];
            Vector2 Center = AreaTool.GetPointer();
            if (Area.Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Rectangle)
            {
                Center -= Area.Shape.Size * .5f;
            }
            AreaTool.Cancel();
            if (Center == Area.Shape.Position)
            {
                return string.Empty;
            }
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            Area.Shape.Position = Center;
            Commit("move area", ArrayBefore);
            return "Moved " + Logic.ListArea[SelectedArea].Name + ".";
        }

        // Drags the pressed node or pans the canvas while the button is held, and commits a moved node when it is let go.
        internal void Drag(bool Down, Point PointerUnits)
        {
            if (Panning)
            {
                Scroll = new Point(DragOrigin.X - (PointerUnits.X - DragStart.X), DragOrigin.Y - (PointerUnits.Y - DragStart.Y));
                Panning = Down;
                return;
            }
            if (DraggedNode < 0)
            {
                return;
            }
            MapScript Script = Logic.ListMapScript[DraggedNode];
            if (Down)
            {
                Point Shift = new Point(PointerUnits.X - DragStart.X, PointerUnits.Y - DragStart.Y);
                Dragged = Dragged || Math.Abs(Shift.X) + Math.Abs(Shift.Y) > 3;
                if (Dragged)
                {
                    Script.ScriptSize.X = DragOrigin.X + Shift.X;
                    Script.ScriptSize.Y = DragOrigin.Y + Shift.Y;
                }
                return;
            }
            DraggedNode = -1;
            if (Dragged)
            {
                Commit("move logic node", ArrayBeforeDrag);
            }
        }

        // Ends an area drawn on the ground: a new area, or the selected one redrawn.
        internal string Release(bool OnGround, int Floor)
        {
            if (!AreaTool.IsDrawing())
            {
                return string.Empty;
            }
            AreaTool.StopDrawing();
            if (!OnGround)
            {
                return string.Empty;
            }
            ZoneShape.ZoneShapeTypes ReshapedType = ZoneShape.ZoneShapeTypes.Rectangle;
            if (AreaTool.Mode == LogicAreaTool.Modes.Reshape)
            {
                ReshapedType = Logic.ListArea[SelectedArea].Shape.ZoneShapeType;
            }
            ZoneShape Shape = AreaTool.GetOutline(ReshapedType);
            if (Forecast.AreaOf(Shape, 0f, 0f) < 1f)
            {
                return "The area is too small. Drag farther.";
            }
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            if (AreaTool.Mode == LogicAreaTool.Modes.Reshape)
            {
                Logic.ListArea[SelectedArea].Shape = Shape;
                AreaTool.Cancel();
                Commit("reshape area", ArrayBefore);
                return "Redrew " + Logic.ListArea[SelectedArea].Name + ".";
            }
            int Number = Logic.ListArea.Count + 1;
            while (Logic.GetArea("Area " + Number) != null)
            {
                Number++;
            }
            WorldArea NewArea = new WorldArea("Area " + Number, Shape);
            NewArea.LowestFloor = Math.Max(0, Floor);
            NewArea.HighestFloor = NewArea.LowestFloor;
            Logic.ListArea.Add(NewArea);
            AreaTool.Cancel();
            Commit("add area", ArrayBefore);
            SelectedArea = Logic.ListArea.Count - 1;
            return "Added " + NewArea.Name + ". Rename it, then name it in an Enter area or Leave area event.";
        }

        void Commit(string Label, byte[] ArrayBefore)
        {
            WorldLogicEdit.Commit(Label, Logic, ArrayBefore, History);
            ListedRevision = -1;
        }

        internal string GetDetails()
        {
            if (View == Views.Graph && SelectedNode >= 0)
            {
                return LogicGraph.GetNodeLabel(Logic.ListMapScript[SelectedNode]);
            }
            if (View == Views.Areas && SelectedArea >= 0)
            {
                return Logic.ListArea[SelectedArea].Name + ", " + GetFloorsLabel(Logic.ListArea[SelectedArea]);
            }
            if (View == Views.Groups && GroupTool.HasSelection())
            {
                return GroupTool.SelectedName + ": " + GroupTool.GetScore().GetLabel();
            }
            return "World logic";
        }

        internal string GetLocation()
        {
            return Logic.ListArea.Count + " areas, " + Logic.ListMapScript.Count + " nodes";
        }

        // In the Areas view: the areas, and rings on the door, the character and the destination the selected node names. In the Groups view: rings on the members.
        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens)
        {
            if (this.View == Views.Groups)
            {
                GroupTool.Draw(Batch, Pane, View, Lens, Logic);
            }
            if (this.View != Views.Areas)
            {
                return;
            }
            AreaTool.Draw(Batch, Pane, View, Lens, Logic.ListArea, SelectedArea);
            if (SelectedNode < 0)
            {
                return;
            }
            MapScript Script = Logic.ListMapScript[SelectedNode];
            foreach (PropertyDescriptor Property in LogicGraph.GetProperties(Script))
            {
                if (Property.PropertyType == typeof(WorldDoorReference))
                {
                    MapInfo DoorChunk;
                    FurnitureItem Leaf = LogicGraph.GetDoorSetting(Script, Property).FindLoadedLeaf(out DoorChunk);
                    if (Leaf != null)
                    {
                        Vector3 LeafPoint = ChunkOrigin.ModelWorld(ChunkOrigin.PieceToChunk(DoorChunk, Leaf, Leaf.Position), ChunkOrigin.Shift(DoorChunk));
                        GroundOutline.DrawRing(Batch, Pane, View, Lens, LeafPoint, RingRadius, Color.Orange);
                    }
                }
                else if (Property.PropertyType == typeof(WorldPersonReference))
                {
                    PlayerCharacter Person = Logic.FindLoadedPerson(LogicGraph.GetPersonSetting(Script, Property));
                    if (Person != null)
                    {
                        Vector3 Feet = ChunkOrigin.ModelWorld(Person.Position, ChunkOrigin.Shift(Person.SharedMapContex.CurrentMapInfo));
                        GroundOutline.DrawRing(Batch, Pane, View, Lens, Feet, RingRadius, Color.Cyan);
                    }
                }
                else if (Property.PropertyType == typeof(WorldPointReference))
                {
                    WorldPointReference Destination = LogicGraph.GetPointSetting(Script, Property);
                    MapInfo PointChunk = Destination.GetLoadedChunk();
                    if (PointChunk != null)
                    {
                        GroundOutline.DrawRing(Batch, Pane, View, Lens, ChunkOrigin.ModelWorld(Destination.Position, ChunkOrigin.Shift(PointChunk)), RingRadius, Color.Gold);
                    }
                }
            }
        }
    }
}
