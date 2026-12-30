using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A node type the Logic page can add: an event of the game, or a condition or action of a Scripts plugin.
    sealed class LogicNodeChoice
    {
        internal readonly MapScriptTypes ScriptType;
        internal readonly string Name;

        internal LogicNodeChoice(MapScriptTypes ScriptType, string Name)
        {
            this.ScriptType = ScriptType;
            this.Name = Name;
        }

        internal string GetLabel()
        {
            switch (ScriptType)
            {
                case MapScriptTypes.Event:
                    return "Event / " + Name;

                case MapScriptTypes.Condition:
                    return "Condition / " + Name;

                default:
                    return "Action / " + Name;
            }
        }
    }

    // A link drawn on a node canvas of the editor, the Logic page's or the tree generator's, from an output port to an input port,
    // in layout units.
    sealed class EditorCanvasLink
    {
        internal readonly Point From;
        internal readonly Point To;

        internal EditorCanvasLink(Point From, Point To)
        {
            this.From = From;
            this.To = To;
        }
    }

    // The graph edits of the Logic page, the layout of a node on the canvas and the text of its settings. The settings are the
    // node's public properties that carry a Category, read through TypeDescriptor like the WinForms property grid reads them.
    static class LogicGraph
    {
        internal const int NodeWidth = 176;
        internal const int TitleHeight = 24;
        internal const int PortHeight = 22;
        internal const int MaxPorts = 16;

        // The logic nodes map validation reports: an event whose output runs nothing, a condition or an action nothing runs, an area
        // setting that names no area or a missing one, a scene, an item or a group left empty or that no longer exists, and a door or a destination left empty.
        internal static void AddIssues(WorldLogic Logic, List<MapIssue> ListIssues)
        {
            bool[] ArrayRuns = new bool[Logic.ListMapScript.Count];
            foreach (MapScript SourceScript in Logic.ListMapScript)
            {
                foreach (List<EventInfo> ListLink in SourceScript.ArrayEvents)
                {
                    foreach (EventInfo ActiveLink in ListLink)
                    {
                        ArrayRuns[ActiveLink.LinkedScriptIndex] = true;
                    }
                }
            }
            for (int N = 0; N < Logic.ListMapScript.Count; N++)
            {
                MapScript Script = Logic.ListMapScript[N];
                string NodeName = (N + 1) + ". " + GetNodeLabel(Script);
                if (Script.MapScriptType == MapScriptTypes.Event && CountLinks(Script) == 0)
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicUnlinked, NodeName + " runs nothing", N));
                }
                else if (Script.MapScriptType != MapScriptTypes.Event && !ArrayRuns[N])
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicUnlinked, NodeName + " never runs", N));
                }
                foreach (PropertyDescriptor Property in GetProperties(Script))
                {
                    AddSettingIssue(Logic, ListIssues, N, NodeName, Script, Property);
                }
            }
        }

        static void AddSettingIssue(WorldLogic Logic, List<MapIssue> ListIssues, int NodeIndex, string NodeName, MapScript Script, PropertyDescriptor Property)
        {
            if (Property.PropertyType == typeof(WorldAreaName))
            {
                string AreaName = Property.GetValue(Script).ToString();
                if (AreaName == WorldAreaName.NoAreaText)
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicArea, NodeName + " names no area", NodeIndex));
                }
                else if (Logic.GetArea(AreaName) == null)
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicArea, NodeName + " names the missing area " + AreaName, NodeIndex));
                }
            }
            else if (Property.PropertyType == typeof(LogicListedName))
            {
                LogicListedName ListedName = GetListedNameSetting(Script, Property);
                if (ListedName.Name.Length == 0)
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicReference, NodeName + " has no " + Property.DisplayName.ToLowerInvariant(), NodeIndex));
                }
                else if (ListedName.IsMissing())
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicReference, NodeName + " names the missing " + ListedName.Name, NodeIndex));
                }
            }
            else if (Property.PropertyType == typeof(WorldDoorReference))
            {
                WorldDoorReference Door = GetDoorSetting(Script, Property);
                if (!Door.HasDoor())
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicReference, NodeName + " has no door", NodeIndex));
                }
                else if (!Door.IsLeafPresent())
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicReference, NodeName + " names a door that is no longer there", NodeIndex));
                }
            }
            else if (Property.PropertyType == typeof(WorldPointReference))
            {
                WorldPointReference Destination = GetPointSetting(Script, Property);
                if (!Destination.HasPoint)
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicReference, NodeName + " has no destination", NodeIndex));
                }
                else if (!Destination.HasSameFloor())
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicReference, NodeName + " has a destination whose floor is no longer there", NodeIndex));
                }
            }
            else if (Property.PropertyType == typeof(WorldPersonReference))
            {
                WorldPersonReference Person = GetPersonSetting(Script, Property);
                if (!Person.IsKnown())
                {
                    ListIssues.Add(new MapIssue(MapIssue.Kinds.LogicReference, NodeName + " names " + Person.PersonName + ", who is no longer in the town", NodeIndex));
                }
            }
        }

        // The settings come from PropertyDescriptor as objects. These four getters are the only places that give a reference
        // setting back its type, for validation and the markers of the selected node.
        internal static WorldDoorReference GetDoorSetting(MapScript Script, PropertyDescriptor Property)
        {
            return (WorldDoorReference)Property.GetValue(Script);
        }

        internal static LogicListedName GetListedNameSetting(MapScript Script, PropertyDescriptor Property)
        {
            return (LogicListedName)Property.GetValue(Script);
        }

        internal static WorldPersonReference GetPersonSetting(MapScript Script, PropertyDescriptor Property)
        {
            return (WorldPersonReference)Property.GetValue(Script);
        }

        internal static WorldPointReference GetPointSetting(MapScript Script, PropertyDescriptor Property)
        {
            return (WorldPointReference)Property.GetValue(Script);
        }

        internal static void AddChoices(WorldLogic Logic, List<LogicNodeChoice> ListChoice)
        {
            ListChoice.Clear();
            foreach (string EventName in Logic.DicMapEvent.Keys)
            {
                ListChoice.Add(new LogicNodeChoice(MapScriptTypes.Event, EventName));
            }
            foreach (string ConditionName in Logic.DicMapCondition.Keys)
            {
                ListChoice.Add(new LogicNodeChoice(MapScriptTypes.Condition, ConditionName));
            }
            foreach (string TriggerName in Logic.DicMapTrigger.Keys)
            {
                ListChoice.Add(new LogicNodeChoice(MapScriptTypes.Trigger, TriggerName));
            }
        }

        internal static void AddNode(WorldLogic Logic, LogicNodeChoice Choice, Point Position)
        {
            MapScript NewScript;
            switch (Choice.ScriptType)
            {
                case MapScriptTypes.Event:
                    NewScript = Logic.DicMapEvent[Choice.Name].CopyScript();
                    break;

                case MapScriptTypes.Condition:
                    NewScript = Logic.DicMapCondition[Choice.Name].CopyScript();
                    break;

                default:
                    NewScript = Logic.DicMapTrigger[Choice.Name].CopyScript();
                    break;
            }
            NewScript.ScriptSize.X = Position.X;
            NewScript.ScriptSize.Y = Position.Y;
            Logic.ListMapScript.Add(NewScript);
        }

        // Removes the node and its links, and shifts the links to the nodes after it.
        internal static void DeleteNode(WorldLogic Logic, int NodeIndex)
        {
            Logic.ListMapScript.RemoveAt(NodeIndex);
            foreach (MapScript ActiveScript in Logic.ListMapScript)
            {
                foreach (List<EventInfo> ListLink in ActiveScript.ArrayEvents)
                {
                    for (int L = ListLink.Count - 1; L >= 0; L--)
                    {
                        if (ListLink[L].LinkedScriptIndex == NodeIndex)
                        {
                            ListLink.RemoveAt(L);
                        }
                        else if (ListLink[L].LinkedScriptIndex > NodeIndex)
                        {
                            ListLink[L] = new EventInfo(ListLink[L].LinkedScriptIndex - 1, ListLink[L].LinkedScriptTriggerIndex);
                        }
                    }
                }
            }
        }

        internal static bool HasLink(MapScript SourceScript, int OutputIndex, int TargetNode, int InputIndex)
        {
            foreach (EventInfo ActiveLink in SourceScript.ArrayEvents[OutputIndex])
            {
                if (ActiveLink.LinkedScriptIndex == TargetNode && ActiveLink.LinkedScriptTriggerIndex == InputIndex)
                {
                    return true;
                }
            }
            return false;
        }

        internal static int CountLinks(MapScript SourceScript)
        {
            int Count = 0;
            foreach (List<EventInfo> ListLink in SourceScript.ArrayEvents)
            {
                Count += ListLink.Count;
            }
            return Count;
        }

        internal static Rectangle GetNodeBounds(MapScript Script, Point Origin)
        {
            int Ports = System.Math.Max(1, System.Math.Max(Script.ArrayNameTrigger.Length, Script.ArrayNameCondition.Length));
            return new Rectangle(Origin.X + Script.ScriptSize.X, Origin.Y + Script.ScriptSize.Y, NodeWidth, TitleHeight + Ports * PortHeight);
        }

        internal static string GetNodeLabel(MapScript Script)
        {
            PropertyDescriptorCollection ArrayProperty = GetProperties(Script);
            if (ArrayProperty.Count == 0)
            {
                return Script.Name;
            }
            return Script.Name + ": " + GetValueText(Script, ArrayProperty[0]);
        }

        internal static PropertyDescriptorCollection GetProperties(object SettingOwner)
        {
            PropertyDescriptorCollection ArrayAll = TypeDescriptor.GetProperties(SettingOwner);
            PropertyDescriptorCollection ArraySetting = new PropertyDescriptorCollection(null);
            foreach (PropertyDescriptor ActiveProperty in ArrayAll)
            {
                if (!ActiveProperty.IsReadOnly && ActiveProperty.Category != CategoryAttribute.Default.Category)
                {
                    ArraySetting.Add(ActiveProperty);
                }
            }
            return ArraySetting;
        }

        internal static string GetValueText(MapScript Script, PropertyDescriptor Property)
        {
            string Text = Property.GetValue(Script).ToString();
            if (Text.Length == 0)
            {
                return "(empty)";
            }
            return Text;
        }

        // Points the area settings of every node from the old name to the new one, after an area rename.
        internal static void RenameArea(WorldLogic Logic, string OldName, string NewName)
        {
            foreach (MapScript ActiveScript in Logic.ListMapScript)
            {
                foreach (PropertyDescriptor ActiveProperty in GetProperties(ActiveScript))
                {
                    if (ActiveProperty.PropertyType == typeof(WorldAreaName) && ActiveProperty.GetValue(ActiveScript).ToString() == OldName)
                    {
                        ActiveProperty.SetValue(ActiveScript, new WorldAreaName(NewName));
                    }
                }
            }
        }

        // Points the listed settings of every node from the old name to the new one, after the rename of what they name.
        internal static void RenameListedName(WorldLogic Logic, LogicListedName.Sources Source, string OldName, string NewName)
        {
            foreach (MapScript ActiveScript in Logic.ListMapScript)
            {
                foreach (PropertyDescriptor ActiveProperty in GetProperties(ActiveScript))
                {
                    if (ActiveProperty.PropertyType != typeof(LogicListedName))
                    {
                        continue;
                    }

                    LogicListedName ListedName = GetListedNameSetting(ActiveScript, ActiveProperty);
                    if (ListedName.Source == Source && ListedName.Name == OldName)
                    {
                        ActiveProperty.SetValue(ActiveScript, new LogicListedName(Source, NewName));
                    }
                }
            }
        }
    }
}
