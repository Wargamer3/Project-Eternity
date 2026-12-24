using System.Collections.Generic;
using System.Collections.Specialized;
using System.Net;
using System.Text;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The world's logic for the Remote Control: its areas, its nodes and their links, as the Logic tab of the world editor shows and changes them.
    public static class RemoteLogicCommands
    {
        public static string GetLogicReport()
        {
            StringBuilder Report = new StringBuilder();
            RemoteLogicEdit.WriteReport(Report, WorldStream.Slot.Logic);
            return Report.ToString();
        }

        // Every kind of node with its ports and its settings. type=<name> shows one of them.
        public static string GetTypeReport(NameValueCollection Query)
        {
            WorldLogic Logic = WorldStream.Slot.Logic;
            Logic.LoadNodeTypes();
            StringBuilder Report = new StringBuilder();
            foreach (MapEvent ListedEvent in Logic.DicMapEvent.Values)
            {
                WriteType(Report, ListedEvent, "event", Query["type"]);
            }

            foreach (MapCondition ListedCondition in Logic.DicMapCondition.Values)
            {
                WriteType(Report, ListedCondition, "condition", Query["type"]);
            }

            foreach (MapTrigger ListedTrigger in Logic.DicMapTrigger.Values)
            {
                WriteType(Report, ListedTrigger, "action", Query["type"]);
            }

            return Report.ToString();
        }

        private static void WriteType(StringBuilder Report, MapScript ListedScript, string KindName, string ShownName)
        {
            if (ShownName != null && ShownName != ListedScript.Name)
            {
                return;
            }

            Report.AppendLine(ListedScript.Name + ", " + KindName);
            if (ListedScript.ArrayNameTrigger.Length > 0)
            {
                Report.AppendLine("  inputs: " + string.Join(", ", ListedScript.ArrayNameTrigger));
            }

            if (ListedScript.ArrayNameCondition.Length > 0)
            {
                Report.AppendLine("  outputs: " + string.Join(", ", ListedScript.ArrayNameCondition));
            }

            RemoteSettings.WriteDescriptions(Report, ListedScript);
        }

        // Applies every line of the body (RemoteLogicEdit) as one change to undo, or none of them. building=<name or id>: what their points count from.
        public static string Edit(NavMapGameManager Manager, HttpListenerRequest Request, out int StatusCode)
        {
            StatusCode = 400;
            string Refusal;
            BuildingZone Lot = RemoteBuildingCommands.GetLot(Manager, Request.QueryString["building"], out Refusal);
            if (Lot == null)
            {
                return Refusal;
            }

            List<string> ListLine = RemoteQuery.ReadLines(Request);
            if (ListLine.Count == 0)
            {
                return "The body holds the lines of the change.";
            }

            WorldLogic Logic = WorldStream.Slot.Logic;
            byte[] ArrayBefore = WorldLogicEdit.Save(Logic);
            RemoteLogicEdit LogicEdit = new RemoteLogicEdit(Manager, Logic, Lot);
            for (int L = 0; L < ListLine.Count; L++)
            {
                NameValueCollection LineSettings;
                if (!RemoteQuery.ParseLine(ListLine[L], out LineSettings, out Refusal) || !LogicEdit.Apply(LineSettings, out Refusal))
                {
                    WorldLogicEdit.Load(Logic, ArrayBefore);
                    return "Line " + (L + 1) + ": " + Refusal + " Nothing was changed.";
                }
            }

            StatusCode = 200;
            WorldLogicEdit.Commit("remote logic change", Logic, ArrayBefore, RemoteQuery.GetPlayer(Manager).GetWorldEditHistory());
            return GetLogicReport();
        }
    }
}
