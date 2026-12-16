using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Draws each shrine's events without replacement: a shrine goes through all of its events before one comes back.</summary>
    public sealed class ShrineEventDraw
    {
        private readonly Dictionary<string, ShrineType> DicShrineTypeByName;
        private readonly Dictionary<string, List<bool>> DicUsedEventByShrineName;
        private readonly Dictionary<string, ShrineEvent> DicEventByPath;

        public ShrineEventDraw()
        {
            DicShrineTypeByName = new Dictionary<string, ShrineType>();
            DicUsedEventByShrineName = new Dictionary<string, List<bool>>();
            DicEventByPath = new Dictionary<string, ShrineEvent>();
        }

        public void Reset()
        {
            foreach (List<bool> ListUsedEvent in DicUsedEventByShrineName.Values)
            {
                ClearUsedEvents(ListUsedEvent);
            }
        }

        /// <summary>Draws an event from a random place in the shrine's events.</summary>
        public ShrineEvent DrawEvent(SorcererStreetMap Map, int ActivePlayerIndex, string ShrineName)
        {
            ShrineType VisitedShrineType = GetShrineType(ShrineName);
            return DrawEvent(Map, ActivePlayerIndex, ShrineName, RandomHelper.Next(VisitedShrineType.ListEventPath.Count));
        }

        /// <summary>Takes the first unused event from StartIndex that can activate for the visitor, and starts the shrine's events over once none is left.</summary>
        public ShrineEvent DrawEvent(SorcererStreetMap Map, int ActivePlayerIndex, string ShrineName, int StartIndex)
        {
            InitializeVisitorContext(Map, ActivePlayerIndex);
            ShrineType VisitedShrineType = GetShrineType(ShrineName);
            List<bool> ListUsedEvent = DicUsedEventByShrineName[ShrineName];
            int EventIndex = GetUnusedEventIndex(Map, VisitedShrineType, ListUsedEvent, StartIndex);
            if (EventIndex < 0)
            {
                ClearUsedEvents(ListUsedEvent);
                EventIndex = GetUnusedEventIndex(Map, VisitedShrineType, ListUsedEvent, StartIndex);
            }

            ListUsedEvent[EventIndex] = true;
            return GetEvent(Map, VisitedShrineType.ListEventPath[EventIndex]);
        }

        public ShrineEvent GetEvent(SorcererStreetMap Map, string EventPath)
        {
            if (!DicEventByPath.ContainsKey(EventPath))
            {
                SorcererStreetBattleParams Params = Map.SorcererStreetParams;
                DicEventByPath.Add(EventPath, new ShrineEvent(EventPath, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget));
            }

            return DicEventByPath[EventPath];
        }

        private ShrineType GetShrineType(string ShrineName)
        {
            if (!DicShrineTypeByName.ContainsKey(ShrineName))
            {
                ShrineType LoadedShrineType = new ShrineType(ShrineName);
                List<bool> ListUsedEvent = new List<bool>(LoadedShrineType.ListEventPath.Count);
                for (int E = 0; E < LoadedShrineType.ListEventPath.Count; E++)
                {
                    ListUsedEvent.Add(false);
                }

                DicShrineTypeByName.Add(ShrineName, LoadedShrineType);
                DicUsedEventByShrineName.Add(ShrineName, ListUsedEvent);
            }

            return DicShrineTypeByName[ShrineName];
        }

        private int GetUnusedEventIndex(SorcererStreetMap Map, ShrineType VisitedShrineType, List<bool> ListUsedEvent, int StartIndex)
        {
            for (int E = 0; E < ListUsedEvent.Count; E++)
            {
                int EventIndex = (StartIndex + E) % ListUsedEvent.Count;
                if (!ListUsedEvent[EventIndex] && GetEvent(Map, VisitedShrineType.ListEventPath[EventIndex]).CanActivateOnShrine())
                {
                    return EventIndex;
                }
            }

            return -1;
        }

        /// <summary>Places the player visiting the shrine in the map context, as the self and the opponent of the event's abilities.</summary>
        public static void InitializeVisitorContext(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            Player ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            Map.GlobalSorcererStreetBattleContext.InitializeForMapEffects(Map, null, ActivePlayerIndex, Map.GetTerrain(ActivePlayer.GamePiece.Position), null, ActivePlayerIndex);
            Map.GlobalPlayerContext.SetPlayer(ActivePlayerIndex, ActivePlayer);
        }

        private static void ClearUsedEvents(List<bool> ListUsedEvent)
        {
            for (int E = 0; E < ListUsedEvent.Count; E++)
            {
                ListUsedEvent[E] = false;
            }
        }
    }
}
