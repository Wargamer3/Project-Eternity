using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A friend of the spell user, near the creature the spell hurt, regains a part of the damage the spell dealt it.
    public sealed class SpellDamageHealingFollowUp : SpellFollowUp
    {
        private readonly int Divisor;
        private readonly int DistanceFeet;

        public SpellDamageHealingFollowUp(int Divisor, int DistanceFeet)
        {
            this.Divisor = Divisor;
            this.DistanceFeet = DistanceFeet;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            int HealAmount = Fight.LastDamage / Divisor;
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            List<PlayerCharacter> ListFriend = new List<PlayerCharacter>();
            if (ListReachedCreature.Count > 0 && HealAmount > 0)
            {
                foreach (PlayerCharacter Body in Fight.Bodies)
                {
                    bool IsWoundedFriend = Body != SpellUser && Body.CurrentHP > 0 && Body.CurrentHP < Body.MaxHP && !Fight.Relations.IsHostile(SpellUser, Body);
                    if (IsWoundedFriend && OverworldEncounter.IsWithinRange(ListReachedCreature[0], Body, DistanceFeet))
                    {
                        ListFriend.Add(Body);
                    }
                }
            }

            if (ListFriend.Count == 0)
            {
                return new EncounterOrderedSequences(new List<EncounterSequence>());
            }

            CastableSpell SourceSpell = SpellCastContext.LastingSpell.SourceCastableSpell;
            return new SpellDamageHealing(Fight, new SpellTargetChoice(SpellUser, "Choose who regains " + HealAmount + " Hit Points from", SourceSpell, ListFriend, false), HealAmount);
        }
    }
}
