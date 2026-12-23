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
        // What each type of the damage left each creature after its resistances, for the reactions to the damage it took.
        private readonly Dictionary<PlayerCharacter, Dictionary<string, int>> DicDamageByTypeByCreature;
        // The hurts the damage started, taken with the reactions to them: what follows the damage waits for them.
        private readonly List<EncounterHurt> ListStartedHurt;

        public DamageReactions()
        {
            ListProtection = new List<DamageProtection>();
            ListFollowUpSequence = new List<EncounterSequence>();
            DicDamageByTypeByCreature = new Dictionary<PlayerCharacter, Dictionary<string, int>>();
            ListStartedHurt = new List<EncounterHurt>();
        }

        // The creature takes the hurt of the damage in the fight, with the reactions to it (Skirmish.Hurt). Returns the damage it deals.
        public int Hurt(Skirmish Fight, HurtEvent TakenHurt)
        {
            TakenHurt.DicDamageByType = GetDamageTakenByType(TakenHurt.Target);
            ListStartedHurt.Add(Fight.Hurt(TakenHurt));
            return TakenHurt.GetDamageDealt();
        }

        // True once every hurt the damage started was taken, the reactions to it included.
        public bool AreHurtsTaken()
        {
            foreach (EncounterHurt StartedHurt in ListStartedHurt)
            {
                if (!StartedHurt.IsComplete)
                {
                    return false;
                }
            }

            return true;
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

        // Once the damage of the type got through the creature's defenses, records what it left the creature, and keeps what the resistance of the reactions
        // prevented of it in their spells, as a charge. A spell that gives several resistances, as a heightened one over its base, stores once, up to the highest of them.
        public void RecordResistedDamage(PlayerCharacter Creature, string DamageType, int RolledDamage, int DamageTaken)
        {
            if (!DicDamageByTypeByCreature.ContainsKey(Creature))
            {
                DicDamageByTypeByCreature.Add(Creature, new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));
            }

            DicDamageByTypeByCreature[Creature][DamageType] = DamageTaken;
            int Prevented = Math.Max(0, RolledDamage - DamageTaken);
            Dictionary<ActiveSpell, int> DicResistanceBySpell = new Dictionary<ActiveSpell, int>();
            foreach (DamageProtection ActiveProtection in ListProtection)
            {
                if (ActiveProtection.Creature == Creature && ActiveProtection.StoringSpell != null && DamageTypeGroups.CoversAny(ActiveProtection.DamageTypes, DamageType))
                {
                    int SpellResistance;
                    DicResistanceBySpell.TryGetValue(ActiveProtection.StoringSpell, out SpellResistance);
                    DicResistanceBySpell[ActiveProtection.StoringSpell] = Math.Max(SpellResistance, ActiveProtection.Resistance);
                }
            }

            foreach (KeyValuePair<ActiveSpell, int> StoringSpell in DicResistanceBySpell)
            {
                StoringSpell.Key.StoredDamage += Math.Min(Prevented, StoringSpell.Value);
            }
        }

        // What each type of the damage left the creature after its resistances. Empty for a creature the damage didn't reach.
        public Dictionary<string, int> GetDamageTakenByType(PlayerCharacter Creature)
        {
            Dictionary<string, int> DicDamageTakenByType;
            if (DicDamageByTypeByCreature.TryGetValue(Creature, out DicDamageTakenByType))
            {
                return DicDamageTakenByType;
            }

            return new Dictionary<string, int>();
        }

        // The creature's damage once it got through its resistances, less the highest reduction the reactions give it. Returns what the creature still takes.
        public int ReduceDamage(Skirmish Fight, PlayerCharacter Creature, int Damage)
        {
            int Reduction = 0;
            foreach (DamageProtection ActiveProtection in ListProtection)
            {
                if (ActiveProtection.Creature == Creature)
                {
                    Reduction = Math.Max(Reduction, ActiveProtection.DamageReduction);
                }
            }

            if (Reduction <= 0 || Damage <= 0)
            {
                return Damage;
            }

            int ReducedDamage = Math.Max(0, Damage - Reduction);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText("'s damage is reduced by ").AddNumber(Damage - ReducedDamage).AddText("."));
            return ReducedDamage;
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
                Hurt(Fight, new HurtEvent(Protector, null, Redirected, false, 1, 1, true, false));
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Protector).AddText(" takes ").AddNumber(Redirected).AddText(" of ").AddCombatant(Creature).AddText("'s damage, ")
                    .AddNumber(Protector.CurrentHP).AddText(" HP left."));
            }

            return Damage;
        }
    }
}
