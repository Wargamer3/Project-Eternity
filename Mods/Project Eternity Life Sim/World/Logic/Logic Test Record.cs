using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a test run of the logic in the world editor changed, kept so that stopping the run puts the world back: the doors the
    // actions swung, the global weather, the characters they sent, the variables and whether World start had fired.
    public sealed class LogicTestRecord
    {
        readonly List<LogicDoorState> ListDoorState;
        readonly List<LogicErrand> ListErrand;
        readonly Dictionary<string, int> DicKeptValueByVariable;
        public readonly bool KeptStarted;
        bool HasWeather;
        TimePeriod KeptOverride;

        public LogicTestRecord(Dictionary<string, int> DicValueByVariable, bool Started)
        {
            ListDoorState = new List<LogicDoorState>();
            ListErrand = new List<LogicErrand>();
            DicKeptValueByVariable = new Dictionary<string, int>(DicValueByVariable);
            KeptStarted = Started;
            HasWeather = false;
            KeptOverride = null;
        }

        public void KeepDoor(MapInfo Chunk, FurnitureItem Leaf)
        {
            foreach (LogicDoorState KeptState in ListDoorState)
            {
                if (KeptState.Leaf == Leaf)
                {
                    return;
                }
            }
            ListDoorState.Add(new LogicDoorState(Chunk, Leaf));
        }

        public void KeepWeather(TimePeriod Override)
        {
            if (!HasWeather)
            {
                HasWeather = true;
                KeptOverride = Override;
            }
        }

        public void KeepErrand(LogicErrand SentErrand)
        {
            ListErrand.Add(SentErrand);
        }

        public bool Holds(PlayerCharacter Person)
        {
            foreach (LogicErrand SentErrand in ListErrand)
            {
                if (SentErrand.Walker == Person)
                {
                    return true;
                }
            }
            return false;
        }

        // The latest errand is taken back first, so a character sent twice ends where they stood before the first.
        public void Restore(WorldLogic Logic)
        {
            for (int E = ListErrand.Count - 1; E >= 0; E--)
            {
                ListErrand[E].Return.Restore(ListErrand[E].Errand);
            }
            foreach (LogicDoorState KeptState in ListDoorState)
            {
                KeptState.Leaf.Locked = KeptState.Locked;
                if (KeptState.Leaf.Open != KeptState.Open)
                {
                    KeptState.Leaf.Open = KeptState.Open;
                    KeptState.Leaf.Moved();
                    BuildingZones.Refresh(KeptState.Chunk);
                    LifeKnowledge.ShareFurnitureState(null, KeptState.Chunk, KeptState.Leaf);
                }
            }
            if (HasWeather)
            {
                Logic.Manager.Clock.Weather.Override = KeptOverride;
                SkyFade.Reset();
            }
            Logic.DicValueByVariable.Clear();
            foreach (KeyValuePair<string, int> KeptVariable in DicKeptValueByVariable)
            {
                Logic.DicValueByVariable.Add(KeptVariable.Key, KeptVariable.Value);
            }
        }
    }
}
