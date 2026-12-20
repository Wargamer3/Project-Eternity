using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The reactions used against the damage of one effect, an attack or a spell, for each creature they protect: an area spell keeps them for all the creatures
    /// it damages, so one reaction can protect several of them.
    /// </summary>
    public sealed class DamageReactions
    {
        public readonly List<DamageProtection> ListProtection;
        // What the reactions do once the damage is dealt, as an attack made at once with a stored charge, for the game to play in order.
        public readonly List<EncounterSequence> ListFollowUpSequence;

        public DamageReactions()
        {
            ListProtection = new List<DamageProtection>();
            ListFollowUpSequence = new List<EncounterSequence>();
        }

        // The highest resistance the reactions give the creature against the damage type of this effect. Resistances don't stack.
        public int GetResistance(PlayerCharacter Creature, string DamageType)
        {
            int Resistance = 0;
            foreach (DamageProtection ActiveProtection in ListProtection)
            {
                if (ActiveProtection.Creature == Creature && DamageTypeGroups.CoversAny(ActiveProtection.DamageTypes, DamageType))
                {
                    Resistance = Math.Max(Resistance, ActiveProtection.Resistance);
                }
            }

            return Resistance;
        }

        // True when a reaction has the creature ignore the precision damage of this effect.
        public bool IgnoresPrecision(PlayerCharacter Creature)
        {
            foreach (DamageProtection ActiveProtection in ListProtection)
            {
                if (ActiveProtection.Creature == Creature && ActiveProtection.IgnoresPrecision)
                {
                    return true;
                }
            }

            return false;
        }

        // Once the damage of the type got through the creature's defenses, keeps what the resistance of the reactions prevented of it in their spells, as a charge.
        public void StorePrevented(PlayerCharacter Creature, string DamageType, int RolledDamage, int DamageTaken)
        {
            int Prevented = Math.Max(0, RolledDamage - DamageTaken);
            foreach (DamageProtection ActiveProtection in ListProtection)
            {
                if (ActiveProtection.Creature == Creature && ActiveProtection.StoringSpell != null && DamageTypeGroups.CoversAny(ActiveProtection.DamageTypes, DamageType))
                {
                    ActiveProtection.StoringSpell.StoredDamage += Math.Min(Prevented, ActiveProtection.Resistance);
                }
            }
        }

        // The creature's damage once it got through its defenses: the reactions that take part of it take it instead, without their own defenses.
        // Returns what the creature still takes.
        public int RedirectDamage(Skirmish Fight, PlayerCharacter Creature, int Damage)
        {
            foreach (DamageProtection ActiveProtection in ListProtection)
            {
                if (ActiveProtection.Creature != Creature || ActiveProtection.RedirectedDamage <= 0 || Damage <= 0)
                {
                    continue;
                }

                int Redirected = Math.Min(Damage, ActiveProtection.RedirectedDamage);
                Damage -= Redirected;
                PlayerCharacter Protector = ActiveProtection.RedirectTo;
                FightRoll.ApplyHurt(Protector, Redirected);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Protector).AddText(" takes ").AddNumber(Redirected).AddText(" of ").AddCombatant(Creature).AddText("'s damage, ")
                    .AddNumber(Protector.CurrentHP).AddText(" HP left."));
            }

            return Damage;
        }
    }
}
