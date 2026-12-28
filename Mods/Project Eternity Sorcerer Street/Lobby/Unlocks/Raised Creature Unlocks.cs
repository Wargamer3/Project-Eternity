using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creatures that a player receives to raise them. Each header of the unlock file is one creature: a player owns as many creatures of a species as they fulfill conditions.
    /// </summary>
    public static class RaisedCreatureUnlocks
    {
        public const string RaisedCreatureType = "Raised Creature";

        private static readonly object LockObject = new object();
        private static readonly Dictionary<string, List<ItemUnlockConditions>> DicListUnlockConditionsBySpecies = new Dictionary<string, List<ItemUnlockConditions>>();

        public static void ReadUnlockHeader(string SpeciesPath, Dictionary<string, string> DicHeaderValue)
        {
            lock (LockObject)
            {
                List<ItemUnlockConditions> ListUnlockConditions;
                if (!DicListUnlockConditionsBySpecies.TryGetValue(SpeciesPath, out ListUnlockConditions))
                {
                    ListUnlockConditions = new List<ItemUnlockConditions>();
                    DicListUnlockConditionsBySpecies.Add(SpeciesPath, ListUnlockConditions);
                }

                ListUnlockConditions.Add(new ItemUnlockConditions(DicHeaderValue));
            }
        }

        public static List<RaisedCreature> GiveUnlockedCreatures(Player CreatureOwner)
        {
            List<RaisedCreature> ListNewCreature = new List<RaisedCreature>();
            lock (LockObject)
            {
                foreach (KeyValuePair<string, List<ItemUnlockConditions>> SpeciesConditions in DicListUnlockConditionsBySpecies)
                {
                    int MissingCreatureCount = GetUnlockedCount(SpeciesConditions.Value, CreatureOwner) - CreatureOwner.Inventory.GetRaisedCreatureCount(SpeciesConditions.Key);
                    for (int C = 0; C < MissingCreatureCount; ++C)
                    {
                        RaisedCreature NewCreature = new RaisedCreature(new RaisedCreatureSpecies(SpeciesConditions.Key));
                        CreatureOwner.Inventory.AddRaisedCreature(NewCreature, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                        ListNewCreature.Add(NewCreature);
                    }
                }
            }

            return ListNewCreature;
        }

        private static int GetUnlockedCount(List<ItemUnlockConditions> ListUnlockConditions, Player CreatureOwner)
        {
            int UnlockedCount = 0;
            foreach (ItemUnlockConditions CreatureConditions in ListUnlockConditions)
            {
                if (SorcererStreetUnlockConditionsEvaluator.IsValid(CreatureConditions, CreatureOwner))
                {
                    ++UnlockedCount;
                }
            }

            return UnlockedCount;
        }
    }
}
