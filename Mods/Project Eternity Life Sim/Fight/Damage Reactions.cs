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
        // How much of each resistance of a creature the damage ignores, as in a place full of magic.
        private readonly Dictionary<PlayerCharacter, int> DicIgnoredResistanceByCreature;
        // The shields raised against the damage, one for each creature a shield covers.
        private readonly List<ShieldCover> ListShieldCover;
        // What the reactions do once the damage is dealt, as an attack made at once with a stored charge, for the game to play in order.
        public readonly List<EncounterSequence> ListFollowUpSequence;
        // What each type of the damage left each creature after its resistances, for the reactions to the damage it took.
        private readonly Dictionary<PlayerCharacter, Dictionary<string, int>> DicDamageByTypeByCreature;
        // How the defenses of each creature changed the damage, until the log tells it.
        private readonly Dictionary<PlayerCharacter, HitDefenses> DicDefensesByCreature;
        // The hurts the damage started, taken with the reactions to them: what follows the damage waits for them.
        private readonly List<EncounterHurt> ListStartedHurt;

        public DamageReactions()
        {
            ListProtection = new List<DamageProtection>();
            DicIgnoredResistanceByCreature = new Dictionary<PlayerCharacter, int>();
            ListShieldCover = new List<ShieldCover>();
            ListFollowUpSequence = new List<EncounterSequence>();
            DicDamageByTypeByCreature = new Dictionary<PlayerCharacter, Dictionary<string, int>>();
            DicDefensesByCreature = new Dictionary<PlayerCharacter, HitDefenses>();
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

        public void IgnoreResistance(PlayerCharacter Creature, int Amount)
        {
            int IgnoredResistance;
            DicIgnoredResistanceByCreature.TryGetValue(Creature, out IgnoredResistance);
            DicIgnoredResistanceByCreature[Creature] = Math.Max(IgnoredResistance, Amount);
        }

        // The resistances the reactions give the creature against this effect join its own.
        public void AddResistances(PlayerCharacter Creature, HitDefenses Defenses)
        {
            foreach (DamageProtection ActiveProtection in ListProtection)
            {
                if (ActiveProtection.Creature == Creature)
                {
                    Defenses.AddResistance(ActiveProtection.DamageTypes, ActiveProtection.Resistance);
                }
            }

            DicIgnoredResistanceByCreature.TryGetValue(Creature, out Defenses.IgnoredResistance);
        }

        // The defenses that counted against the damage, kept for the log (ReportDefenses).
        public void RecordDefenses(PlayerCharacter Creature, HitDefenses Defenses)
        {
            DicDefensesByCreature[Creature] = Defenses;
        }

        // Tells once in the log of the fight how the defenses of the creature changed the damage.
        public void ReportDefenses(Skirmish Fight, PlayerCharacter Creature)
        {
            HitDefenses Defenses;
            if (!DicDefensesByCreature.Remove(Creature, out Defenses))
            {
                return;
            }

            CombatLogLine DefenseLine = Defenses.CreateLogLine();
            if (DefenseLine != null)
            {
                Fight.ReportOutcome(DefenseLine);
            }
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

        // The blocker uses Shield Block for the creature, itself or another one. A shield covers a creature once.
        public void AddShieldCover(PlayerCharacter Blocker, PlayerCharacter CoveredCreature)
        {
            foreach (ShieldCover ActiveCover in ListShieldCover)
            {
                if (ActiveCover.Blocker == Blocker && ActiveCover.CoveredCreature == CoveredCreature)
                {
                    return;
                }
            }

            ListShieldCover.Add(new ShieldCover(Blocker, CoveredCreature));
        }

        public void AddShieldHardness(PlayerCharacter Blocker, int AddedHardness)
        {
            foreach (ShieldCover ActiveCover in ListShieldCover)
            {
                if (ActiveCover.Blocker == Blocker)
                {
                    ActiveCover.AddedHardness += AddedHardness;
                }
            }
        }

        // True when the creature uses Shield Block against the damage, for itself or another one.
        public bool IsBlockedBy(PlayerCharacter Blocker)
        {
            foreach (ShieldCover ActiveCover in ListShieldCover)
            {
                if (ActiveCover.Blocker == Blocker)
                {
                    return true;
                }
            }

            return false;
        }

        // The creature's damage once it got through its resistances, less what the shields that cover it prevent (ShieldBlock). Returns what the creature still takes.
        public int BlockDamage(Skirmish Fight, PlayerCharacter Creature, int Damage, PlayerCharacter Attacker, BlockedHit Hit)
        {
            foreach (ShieldCover ActiveCover in ListShieldCover)
            {
                if (ActiveCover.CoveredCreature == Creature)
                {
                    Damage = ShieldBlock.Block(Fight, ActiveCover, Attacker, Damage, Hit);
                }
            }

            return Damage;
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
