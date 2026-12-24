using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>The turns of the weapons a creature released, one after the other, as the turn of that creature ends.</summary>
    public sealed class EncounterFreedWeaponTurns : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly List<FreedWeapon> ListWaitingWeapon;
        private EncounterFreedWeaponTurn ActiveTurn;

        public EncounterFreedWeaponTurns(PlayerCharacter Wielder)
        {
            Encounter = Wielder.Combat.CombatEncounter;
            ListWaitingWeapon = new List<FreedWeapon>();
            // A practice fight has no encounter.
            if (Encounter != null)
            {
                ListWaitingWeapon.AddRange(Encounter.FreedWeapons.GetWeaponsOf(Wielder));
            }
        }

        public override void PlayStages()
        {
            while (ActiveTurn != null || ListWaitingWeapon.Count > 0)
            {
                if (ActiveTurn == null)
                {
                    ActiveTurn = new EncounterFreedWeaponTurn(Encounter, ListWaitingWeapon[0]);
                    ListWaitingWeapon.RemoveAt(0);
                }

                ActiveTurn.PlayStages();
                if (!ActiveTurn.IsComplete)
                {
                    return;
                }

                ActiveTurn = null;
            }

            IsComplete = true;
        }
    }
}
