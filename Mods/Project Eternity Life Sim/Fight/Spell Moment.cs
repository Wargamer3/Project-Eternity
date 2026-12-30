using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a spell can take its user back to, and what its foes had already done to that one, which doesn't keep it from coming back.
    public sealed class SpellMoment
    {
        private readonly FightSnapshot Snapshot;
        private readonly List<ActiveSpell> ListEarlierSpell;
        private readonly List<ActiveAffliction> ListEarlierAffliction;

        public SpellMoment(Skirmish Fight, PlayerCharacter SpellUser)
        {
            ListEarlierSpell = SpellUser.ActiveSpells.GetHarmfulSpells(Fight);
            ListEarlierAffliction = new List<ActiveAffliction>(SpellUser.Afflictions.ListAffliction);
            Snapshot = new FightSnapshot(Fight);
        }

        // The spell attempts to counteract each harmful effect its user suffered since. False when one holds it back.
        public bool Return(Skirmish Fight, ActiveSpell BeaconSpell)
        {
            if (!Snapshot.CanRestore(Fight))
            {
                return false;
            }

            PlayerCharacter SpellUser = BeaconSpell.SpellUser;
            foreach (ActiveSpell HarmfulSpell in SpellUser.ActiveSpells.GetHarmfulSpells(Fight))
            {
                if (!ListEarlierSpell.Contains(HarmfulSpell) && !SpellGlobes.Stops(Fight, BeaconSpell, HarmfulSpell.CastSpell.Name, HarmfulSpell.CastRank, HarmfulSpell.DifficultyClass))
                {
                    return false;
                }
            }

            foreach (ActiveAffliction SufferedAffliction in SpellUser.Afflictions.ListAffliction)
            {
                if (!ListEarlierAffliction.Contains(SufferedAffliction)
                    && !SpellGlobes.Stops(Fight, BeaconSpell, SufferedAffliction.Asset.Name, (SufferedAffliction.Asset.Level + 1) / 2, SufferedAffliction.DifficultyClass))
                {
                    return false;
                }
            }

            Snapshot.Restore();
            return true;
        }
    }
}
