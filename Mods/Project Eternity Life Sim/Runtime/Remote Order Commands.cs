using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Remote Control server's /order: gives a character an order the way the Life cursor does, either a walk to a spot or a capability
    // its interact menu offers on what stands at that spot.
    public static class RemoteOrderCommands
    {
        // name=<character> (else the controlled or selected one), action=walk or the name of a menu capability such as Sit,
        // x and y in feet from the character to the spot the cursor would point at.
        public static string GiveOrder(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            StatusCode = 400;
            PlayerCharacter OrderedCharacter = RemoteQuery.GetCharacter(Manager, Query["name"]);
            if (OrderedCharacter == null || OrderedCharacter.SharedMapContex == null || OrderedCharacter.SharedMapContex.CurrentMapInfo == null)
            {
                return "No character by that name, and nobody is controlled or selected.";
            }

            string ActionName = Query["action"];
            if (string.IsNullOrEmpty(ActionName))
            {
                return "Give action=walk or action=<capability>, such as action=Sit.";
            }

            float OffsetXFeet;
            float OffsetYFeet;
            if (!RemoteQuery.ParseFloat(Query["x"], 0f, out OffsetXFeet) || !RemoteQuery.ParseFloat(Query["y"], 0f, out OffsetYFeet))
            {
                return "x and y must be numbers of feet.";
            }

            MapInfo Here = OrderedCharacter.SharedMapContex.CurrentMapInfo;
            int Floor = BuildFloor.Index(OrderedCharacter.Position.Z);
            Vector3 Aim = RemoteQuery.GetFeetOffsetPoint(Here, OrderedCharacter.Position, OffsetXFeet, OffsetYFeet, Floor);
            if (ActionName == "walk")
            {
                if (!CharacterJourney.QueueWalk(OrderedCharacter, Aim, Here))
                {
                    return "No path to " + RemoteControlServer.FormatVector(Aim) + ".";
                }

                StatusCode = 200;
                return OrderedCharacter.Name + " walks to " + RemoteControlServer.FormatVector(Aim) + ".";
            }

            IList<FurnitureItem> ListRoomFurniture = Here.SelectPieces(Aim).Furniture;
            List<InteractTarget> ListTarget = LifeOrder.Nearby(OrderedCharacter, Aim, Floor, ListRoomFurniture, Here.People, Here, RemoteQuery.GetSession(Manager));
            StringBuilder OfferedText = new StringBuilder();
            foreach (InteractTarget PointedTarget in ListTarget)
            {
                OfferedText.Append(" " + PointedTarget.Label + ":");
                foreach (CharacterCapability OfferedCapability in PointedTarget.ListCapability)
                {
                    if (OfferedCapability.Name != ActionName)
                    {
                        OfferedText.Append(" " + OfferedCapability.Name + ",");
                        continue;
                    }

                    AIObjective ObjectiveBefore = OrderedCharacter.Orders.TopObjective();
                    int LogCountBefore = OrderedCharacter.Logs.ListLog.Count;
                    PointedTarget.PrepareCapabilityActivation(OfferedCapability);
                    if (!OfferedCapability.ActivateFromMenu())
                    {
                        return PointedTarget.Label + " offers " + ActionName + ", but the capability has no effect to start.";
                    }

                    if (OrderedCharacter.Orders.TopObjective() == ObjectiveBefore)
                    {
                        return ActionName + " on " + PointedTarget.Label + " gave no order. " + GetNewLogText(OrderedCharacter, LogCountBefore);
                    }

                    StatusCode = 200;
                    return OrderedCharacter.Name + ": " + ActionName + " on " + PointedTarget.Label + ".";
                }
            }

            StatusCode = 404;
            return "Nothing near " + RemoteControlServer.FormatVector(Aim) + " offers " + ActionName + ". Offered:" + OfferedText;
        }

        // The lines the character's log gained since it held LogCountBefore, where a refused order says why.
        static string GetNewLogText(PlayerCharacter OrderedCharacter, int LogCountBefore)
        {
            StringBuilder NewLogText = new StringBuilder();
            for (int L = LogCountBefore; L < OrderedCharacter.Logs.ListLog.Count; L++)
            {
                NewLogText.Append(OrderedCharacter.Logs.ListLog[L].TextLogged + " ");
            }

            return NewLogText.ToString();
        }
    }
}
