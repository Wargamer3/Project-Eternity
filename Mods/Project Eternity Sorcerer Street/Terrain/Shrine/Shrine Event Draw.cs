using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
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

        public void Save(BinaryWriter BW)
        {
            BW.Write(DicUsedEventByShrineName.Count);
            foreach (KeyValuePair<string, List<bool>> ShrineUsedEvent in DicUsedEventByShrineName)
            {
                BW.Write(ShrineUsedEvent.Key);
                foreach (bool IsEventUsed in ShrineUsedEvent.Value)
                {
                    BW.Write(IsEventUsed);
                }
            }
        }

        public void Load(BinaryReader BR)
        {
            int ShrineCount = BR.ReadInt32();
            for (int S = 0; S < ShrineCount; S++)
            {
                string ShrineName = BR.ReadString();
                GetShrineType(ShrineName);
                List<bool> ListUsedEvent = DicUsedEventByShrineName[ShrineName];
                for (int E = 0; E < ListUsedEvent.Count; E++)
                {
                    ListUsedEvent[E] = BR.ReadBoolean();
                }
            }
        }

        public ShrineEvent DrawEvent(SorcererStreetMap Map, int ActivePlayerIndex, string ShrineName)
        {
            ShrineType VisitedShrineType = GetShrineType(ShrineName);
            return DrawEvent(Map, ActivePlayerIndex, ShrineName, RandomHelper.Next(VisitedShrineType.ListEventPath.Count));
        }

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

        public void PreloadEvents(SorcererStreetMap Map, string ShrineName, List<string> ListAnimationPath)
        {
            foreach (string EventPath in GetShrineType(ShrineName).ListEventPath)
            {
                ShrineEvent PreloadedEvent = GetEvent(Map, EventPath);
                Map.SpellVisuals.PreloadSkills(PreloadedEvent.ListActiveSkill);
                ListAnimationPath.Add(Map.WorldAnimations.GetAnimationPath(PreloadedEvent.OracleAnimationPath));
            }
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
