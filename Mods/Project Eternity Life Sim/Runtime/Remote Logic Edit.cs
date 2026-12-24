using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Text;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The logic of the world while the lines of a /logic/edit request change it, one after the other:
    //   area=<name>&x=&z=&width=&depth=  or  &radius=   an area around that point of the building; lowest= and highest= are its floors, rename= a new name
    //   add=<node>&<setting>=<value>
    //   set=<node>&<setting>=<value>
    //   link=<node>&output=<name>&to=<node>&input=<name>, and unlink= with the same
    //   remove=<node>, removearea=<name>
    // A node is its number, as the lines before leave it, or the label as=<label> gave it when it was added.
    public sealed class RemoteLogicEdit
    {
        private const string AreaCommand = "area";
        private const string AddCommand = "add";
        private const string SetCommand = "set";
        private const string LinkCommand = "link";
        private const string UnlinkCommand = "unlink";
        private const string RemoveCommand = "remove";
        private const string RemoveAreaCommand = "removearea";
        private const string LabelCommand = "as";
        private const int NodeGap = 48;

        private readonly NavMapGameManager Manager;
        private readonly WorldLogic Logic;
        // The building the points of the lines count from.
        private readonly BuildingZone Lot;
        private readonly Dictionary<string, MapScript> DicScriptByLabel;
        private readonly List<LogicNodeChoice> ListNodeChoice;
        private readonly List<string> ListCommandName;
        // Where the next added node goes in the graph, under those it already has.
        private Point NextNodePosition;

        public RemoteLogicEdit(NavMapGameManager Manager, WorldLogic Logic, BuildingZone Lot)
        {
            this.Manager = Manager;
            this.Logic = Logic;
            this.Lot = Lot;
            DicScriptByLabel = new Dictionary<string, MapScript>();
            ListNodeChoice = new List<LogicNodeChoice>();
            Logic.LoadNodeTypes();
            LogicGraph.AddChoices(Logic, ListNodeChoice);
            ListCommandName = new List<string>();
            ListCommandName.Add(AddCommand);
            ListCommandName.Add(SetCommand);
            ListCommandName.Add(LabelCommand);
            NextNodePosition = new Point(NodeGap, NodeGap);
            foreach (MapScript PlacedScript in Logic.ListMapScript)
            {
                NextNodePosition.Y = Math.Max(NextNodePosition.Y, LogicGraph.GetNodeBounds(PlacedScript, Point.Zero).Bottom + NodeGap);
            }
        }

        // False when the line can't be applied. The logic must then be read back as it was: a line can fail halfway.
        public bool Apply(NameValueCollection LineSettings, out string Refusal)
        {
            switch (LineSettings.AllKeys[0])
            {
                case AreaCommand:
                    return SetArea(LineSettings, out Refusal);

                case AddCommand:
                    return AddNode(LineSettings, out Refusal);

                case SetCommand:
                    MapScript ChangedScript = GetScript(LineSettings[SetCommand], out Refusal);
                    return ChangedScript != null && SetValues(ChangedScript, LineSettings, out Refusal);

                case LinkCommand:
                    return SetLink(LineSettings, LineSettings[LinkCommand], true, out Refusal);

                case UnlinkCommand:
                    return SetLink(LineSettings, LineSettings[UnlinkCommand], false, out Refusal);

                case RemoveCommand:
                    MapScript RemovedScript = GetScript(LineSettings[RemoveCommand], out Refusal);
                    if (RemovedScript == null)
                    {
                        return false;
                    }

                    LogicGraph.DeleteNode(Logic, Logic.ListMapScript.IndexOf(RemovedScript));
                    return true;

                case RemoveAreaCommand:
                    Refusal = "There is no area named " + LineSettings[RemoveAreaCommand] + ".";
                    return Logic.ListArea.Remove(Logic.GetArea(LineSettings[RemoveAreaCommand]));

                default:
                    Refusal = "A line starts with area=, add=, set=, link=, unlink=, remove= or removearea=.";
                    return false;
            }
        }

        private bool SetArea(NameValueCollection LineSettings, out string Refusal)
        {
            string AreaName = LineSettings[AreaCommand];
            WorldArea ChangedArea = Logic.GetArea(AreaName);
            bool HasShape = LineSettings["x"] != null;
            if (ChangedArea == null && (!HasShape || AreaName.Length == 0))
            {
                Refusal = "A new area needs a name, x, z, and width and depth or a radius.";
                return false;
            }

            if (HasShape)
            {
                ZoneShape Shape = ReadShape(LineSettings, out Refusal);
                if (Shape == null)
                {
                    return false;
                }

                if (ChangedArea == null)
                {
                    ChangedArea = new WorldArea(AreaName, Shape);
                    Logic.ListArea.Add(ChangedArea);
                }

                ChangedArea.Shape = Shape;
            }

            if (!RemoteQuery.ParseInt(LineSettings["lowest"], ChangedArea.LowestFloor, out ChangedArea.LowestFloor)
                || !RemoteQuery.ParseInt(LineSettings["highest"], Math.Max(ChangedArea.LowestFloor, ChangedArea.HighestFloor), out ChangedArea.HighestFloor))
            {
                Refusal = "lowest and highest must be whole numbers of floors.";
                return false;
            }

            if (ChangedArea.HighestFloor < ChangedArea.LowestFloor)
            {
                Refusal = "highest can't be under lowest.";
                return false;
            }

            Refusal = string.Empty;
            string NewName = LineSettings["rename"];
            if (NewName != null)
            {
                if (NewName.Length == 0 || Logic.GetArea(NewName) != null)
                {
                    Refusal = "Another area is already named " + NewName + ", or the name is empty.";
                    return false;
                }

                ChangedArea.Name = NewName;
                LogicGraph.RenameArea(Logic, AreaName, NewName);
            }

            return true;
        }

        // x and z are the middle of the area, from the building. Null when a number is missing.
        private ZoneShape ReadShape(NameValueCollection LineSettings, out string Refusal)
        {
            Refusal = "x, z, width, depth and radius must be numbers, and a size is more than 0.";
            float CenterX;
            float CenterZ;
            float Width;
            float Depth;
            float Radius;
            if (!RemoteQuery.ParseFloat(LineSettings["x"], 0f, out CenterX) || !RemoteQuery.ParseFloat(LineSettings["z"], 0f, out CenterZ)
                || !RemoteQuery.ParseFloat(LineSettings["width"], 0f, out Width) || !RemoteQuery.ParseFloat(LineSettings["depth"], 0f, out Depth)
                || !RemoteQuery.ParseFloat(LineSettings["radius"], 0f, out Radius))
            {
                return null;
            }

            Vector2 WorldCenter = new Vector2(Convert.ToSingle(Lot.OriginX + CenterX), Convert.ToSingle(Lot.OriginY + CenterZ));
            if (Radius > 0f)
            {
                return new ZoneShape(ZoneShape.ZoneShapeTypes.Oval, WorldCenter, Vector2.Zero, Radius);
            }

            if (Width <= 0f || Depth <= 0f)
            {
                return null;
            }

            Vector2 Size = new Vector2(Width, Depth);
            return new ZoneShape(ZoneShape.ZoneShapeTypes.Rectangle, WorldCenter - Size / 2f, Size, 0f);
        }

        private bool AddNode(NameValueCollection LineSettings, out string Refusal)
        {
            string NodeName = LineSettings[AddCommand];
            LogicNodeChoice AddedChoice = null;
            foreach (LogicNodeChoice NodeChoice in ListNodeChoice)
            {
                if (string.Equals(NodeChoice.Name, NodeName, StringComparison.OrdinalIgnoreCase))
                {
                    AddedChoice = NodeChoice;
                }
            }

            if (AddedChoice == null)
            {
                Refusal = "There is no node named " + NodeName + ". GET /logic/types lists them.";
                return false;
            }

            LogicGraph.AddNode(Logic, AddedChoice, NextNodePosition);
            NextNodePosition.X += LogicGraph.NodeWidth + NodeGap;
            MapScript NewScript = Logic.ListMapScript[Logic.ListMapScript.Count - 1];
            string Label = LineSettings[LabelCommand];
            if (Label != null)
            {
                DicScriptByLabel[Label] = NewScript;
            }

            return SetValues(NewScript, LineSettings, out Refusal);
        }

        private bool SetValues(MapScript ChangedScript, NameValueCollection LineSettings, out string Refusal)
        {
            Refusal = string.Empty;
            foreach (string SettingName in LineSettings.AllKeys)
            {
                if (!ListCommandName.Contains(SettingName) && !SetValue(ChangedScript, SettingName, LineSettings[SettingName], out Refusal))
                {
                    return false;
                }
            }

            return true;
        }

        // The settings the world editor picks in the world or in a list are given by name here, and a point by its place in the building.
        private bool SetValue(MapScript ChangedScript, string SettingName, string ValueText, out string Refusal)
        {
            Refusal = string.Empty;
            PropertyDescriptor Setting = RemoteSettings.GetSetting(ChangedScript, SettingName);
            if (Setting == null || Setting.Converter.CanConvertFrom(typeof(string)))
            {
                return RemoteSettings.SetValue(ChangedScript, SettingName, ValueText, out Refusal);
            }

            if (Setting.PropertyType == typeof(WorldAreaName))
            {
                Setting.SetValue(ChangedScript, new WorldAreaName(ValueText));
                return true;
            }

            if (Setting.PropertyType == typeof(LogicListedName))
            {
                Setting.SetValue(ChangedScript, new LogicListedName(LogicGraph.GetListedNameSetting(ChangedScript, Setting).Source, ValueText));
                return true;
            }

            if (Setting.PropertyType == typeof(WorldPersonReference))
            {
                PlayerCharacter NamedPerson = RemoteQuery.GetCharacter(Manager, ValueText);
                if (NamedPerson == null)
                {
                    Refusal = "Nobody named " + ValueText + " is loaded.";
                    return false;
                }

                Setting.SetValue(ChangedScript, WorldPersonReference.From(NamedPerson));
                return true;
            }

            Vector3 LotPoint;
            if (Setting.PropertyType == typeof(WorldPointReference) && RemoteQuery.ParseVector(ValueText, out LotPoint))
            {
                Setting.SetValue(ChangedScript, GetPoint(LotPoint));
                return true;
            }

            Refusal = SettingName + " can't be " + ValueText + ". A point is X,Y,Z from the building; a door is picked in the world editor.";
            return false;
        }

        private WorldPointReference GetPoint(Vector3 LotPoint)
        {
            float ChunkSize = WorldStream.Slot.ChunkSize;
            double WorldX = Lot.OriginX + LotPoint.X;
            double WorldZ = Lot.OriginY + LotPoint.Z;
            int ChunkX = Convert.ToInt32(Math.Floor(WorldX / ChunkSize));
            int ChunkZ = Convert.ToInt32(Math.Floor(WorldZ / ChunkSize));
            Vector3 Position = new Vector3(Convert.ToSingle(WorldX - ChunkX * ChunkSize), Convert.ToSingle(WorldZ - ChunkZ * ChunkSize), Lot.Level + LotPoint.Y);
            return new WorldPointReference(ChunkX, ChunkZ, Position, ActionPanelLifeCursor.FloorUnder(WorldStream.ChunkAt(ChunkX, ChunkZ, true), Position));
        }

        private bool SetLink(NameValueCollection LineSettings, string SourceText, bool IsLinked, out string Refusal)
        {
            MapScript SourceScript = GetScript(SourceText, out Refusal);
            if (SourceScript == null)
            {
                return false;
            }

            MapScript TargetScript = GetScript(LineSettings["to"], out Refusal);
            if (TargetScript == null)
            {
                return false;
            }

            int OutputIndex = GetPort(SourceScript.ArrayNameCondition, LineSettings["output"]);
            if (OutputIndex < 0)
            {
                Refusal = "The outputs of " + SourceScript.Name + " are " + string.Join(", ", SourceScript.ArrayNameCondition) + ".";
                return false;
            }

            int InputIndex = GetPort(TargetScript.ArrayNameTrigger, LineSettings["input"]);
            if (InputIndex < 0)
            {
                Refusal = "The inputs of " + TargetScript.Name + " are " + string.Join(", ", TargetScript.ArrayNameTrigger) + ".";
                return false;
            }

            int TargetIndex = Logic.ListMapScript.IndexOf(TargetScript);
            if (LogicGraph.HasLink(SourceScript, OutputIndex, TargetIndex, InputIndex) == IsLinked)
            {
                Refusal = "These ports are already that way.";
                return false;
            }

            List<EventInfo> ListLink = SourceScript.ArrayEvents[OutputIndex];
            if (IsLinked)
            {
                ListLink.Add(new EventInfo(TargetIndex, InputIndex));
                return true;
            }

            for (int L = ListLink.Count - 1; L >= 0; L--)
            {
                if (ListLink[L].LinkedScriptIndex == TargetIndex && ListLink[L].LinkedScriptTriggerIndex == InputIndex)
                {
                    ListLink.RemoveAt(L);
                }
            }

            return true;
        }

        // -1 when no port has that name. The name can be left out when there is only one.
        private static int GetPort(string[] ArrayPortName, string PortName)
        {
            if (PortName == null)
            {
                if (ArrayPortName.Length == 1)
                {
                    return 0;
                }

                return -1;
            }

            for (int P = 0; P < ArrayPortName.Length; P++)
            {
                if (string.Equals(ArrayPortName[P], PortName, StringComparison.OrdinalIgnoreCase))
                {
                    return P;
                }
            }

            return -1;
        }

        // Null when no node has that number or label.
        private MapScript GetScript(string NodeText, out string Refusal)
        {
            Refusal = string.Empty;
            MapScript LabelledScript;
            if (NodeText != null && DicScriptByLabel.TryGetValue(NodeText, out LabelledScript) && Logic.ListMapScript.Contains(LabelledScript))
            {
                return LabelledScript;
            }

            int NodeNumber;
            if (!RemoteQuery.ParseInt(NodeText, 0, out NodeNumber) || NodeNumber < 1 || NodeNumber > Logic.ListMapScript.Count)
            {
                Refusal = "There is no node " + NodeText + ".";
                return null;
            }

            return Logic.ListMapScript[NodeNumber - 1];
        }

        // The areas and the nodes, each written as a line of an edit would, and what the world editor finds wrong with them.
        public static void WriteReport(StringBuilder Report, WorldLogic Logic)
        {
            Report.AppendLine("Areas:");
            foreach (WorldArea ListedArea in Logic.ListArea)
            {
                Vector2 AreaCenter = ListedArea.GetCenter();
                ZoneShape Shape = ListedArea.Shape;
                Report.Append("  " + ListedArea.Name + ", " + LogicPage.GetFloorsLabel(ListedArea) + ", middle " + AreaCenter.X.ToString("0") + " " + AreaCenter.Y.ToString("0") + " in the world, ");
                Report.AppendLine(Shape.ZoneShapeType + " " + Shape.Size.X.ToString("0") + " x " + Shape.Size.Y.ToString("0") + ", radius " + Shape.Radius.ToString("0"));
            }

            Report.AppendLine("Nodes:");
            for (int N = 0; N < Logic.ListMapScript.Count; N++)
            {
                MapScript ListedScript = Logic.ListMapScript[N];
                Report.AppendLine("  " + (N + 1) + "  " + ListedScript.Name + "  " + RemoteSettings.GetText(ListedScript));
                for (int O = 0; O < ListedScript.ArrayNameCondition.Length; O++)
                {
                    foreach (EventInfo ActiveLink in ListedScript.ArrayEvents[O])
                    {
                        MapScript LinkedScript = Logic.ListMapScript[ActiveLink.LinkedScriptIndex];
                        Report.AppendLine("       " + ListedScript.ArrayNameCondition[O] + " -> " + (ActiveLink.LinkedScriptIndex + 1) + " " + LinkedScript.Name + ", "
                            + LinkedScript.ArrayNameTrigger[ActiveLink.LinkedScriptTriggerIndex]);
                    }
                }
            }

            List<MapIssue> ListIssue = new List<MapIssue>();
            LogicGraph.AddIssues(Logic, ListIssue);
            if (ListIssue.Count > 0)
            {
                Report.AppendLine("To fix:");
                foreach (MapIssue FoundIssue in ListIssue)
                {
                    Report.AppendLine("  " + FoundIssue.Text);
                }
            }
        }
    }
}
