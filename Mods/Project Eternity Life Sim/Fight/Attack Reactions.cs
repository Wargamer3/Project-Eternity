using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>The reactions used against one attack, by its target and by the creatures around it, as the effects of each reaction filled them.</summary>
    public sealed class AttackReactions
    {
        // The highest circumstance bonus to Armor Class the rules give, as that of greater cover.
        public const int HighestCircumstanceArmor = 10;

        public readonly List<TargetedAttackReaction> ListUsedReaction;
        // What the reactions to the hit do once the attack is resolved, as a Step away, for the game to play in order.
        public readonly List<EncounterSequence> ListFollowUpSequence;

        public AttackReactions()
        {
            ListUsedReaction = new List<TargetedAttackReaction>();
            ListFollowUpSequence = new List<EncounterSequence>();
        }

        // The damage the reactions add to the attack's hit, each packet rolled already.
        public List<DamagePacket> GetExtraDamage()
        {
            List<DamagePacket> ListExtraDamage = new List<DamagePacket>();
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                ListExtraDamage.AddRange(UsedReaction.ListExtraDamage);
            }

            return ListExtraDamage;
        }

        // The spell that delays the hit's consequence until it ends. Null when none does.
        public ActiveSpell GetDelayingSpell()
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.DelayingSpell != null)
                {
                    return UsedReaction.DelayingSpell;
                }
            }

            return null;
        }

        // What takes the hit in the target's place. Null when nothing does.
        public AttackAbsorber GetAbsorber()
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Absorber != null)
                {
                    return UsedReaction.Absorber;
                }
            }

            return null;
        }

        // The highest circumstance bonus to Armor Class the reactions give the target against the attack. Such bonuses don't stack.
        public int GetStatusArmor()
        {
            int StatusArmor = 0;
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.StatusArmor > StatusArmor)
                {
                    StatusArmor = UsedReaction.StatusArmor;
                }
            }

            return StatusArmor;
        }

        public int GetCircumstanceArmor()
        {
            int CircumstanceArmor = 0;
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.CircumstanceArmor > CircumstanceArmor)
                {
                    CircumstanceArmor = UsedReaction.CircumstanceArmor;
                }
            }

            return CircumstanceArmor;
        }

        // The creature a reaction swapped into the attack's way, as a transposition. Null when the attack stays on its target.
        public PlayerCharacter GetRedirectedTarget()
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.RedirectedTarget != null)
                {
                    return UsedReaction.RedirectedTarget;
                }
            }

            return null;
        }

        // The creature that takes the hit in the target's place, as a champion for an ally. Null when the target takes it.
        public PlayerCharacter GetHitTaker()
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.TakesHit)
                {
                    return UsedReaction.Reactor;
                }
            }

            return null;
        }

        // How much less damage of the attack the target takes once its defenses applied, as a barrier of earth, joins the reactions to that damage.
        // Reductions don't stack: the highest counts.
        public void AddDamageReduction(DamageReactions DamageReactions, PlayerCharacter Target)
        {
            int DamageReduction = 0;
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.DamageReduction > DamageReduction)
                {
                    DamageReduction = UsedReaction.DamageReduction;
                }
            }

            if (DamageReduction > 0)
            {
                DamageProtection Protection = new DamageProtection(Target, "All", 0);
                Protection.DamageReduction = DamageReduction;
                DamageReactions.ListProtection.Add(Protection);
            }
        }

        // True when a reaction sends the attack back at its attacker once it missed, as a repelling field.
        public bool ReflectsMissedAttack()
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.ReflectsMissedAttack)
                {
                    return true;
                }
            }

            return false;
        }

        // True when a reaction makes a critical hit only a hit.
        public bool LowersCriticalHit()
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.LowersCriticalHit)
                {
                    return true;
                }
            }

            return false;
        }

        // The degree of the attack once the reactions made it worse. Those that make it one degree worse don't stack.
        public StrikeDegree WorsenDegree(StrikeDegree RolledDegree)
        {
            StrikeDegree Degree = RolledDegree;
            if (Degree == StrikeDegree.CriticalSuccess && LowersCriticalHit())
            {
                Degree = StrikeDegree.Success;
            }

            bool IsWorse = false;
            bool Misses = false;
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                IsWorse = IsWorse || UsedReaction.WorsensDegree;
                Misses = Misses || UsedReaction.MakesAttackMiss;
            }

            if (Misses && Degree >= StrikeDegree.Success)
            {
                return StrikeDegree.Failure;
            }

            if (IsWorse && RolledDegree == StrikeDegree.CriticalSuccess)
            {
                return StrikeDegree.Success;
            }

            if (IsWorse && RolledDegree == StrikeDegree.Success)
            {
                return StrikeDegree.Failure;
            }

            return Degree;
        }

        // The highest DC the reactions have the attack rolled against instead of the Armor Class of its target. 0 when it is rolled against that.
        public int GetReplacementArmor()
        {
            int ReplacementArmor = 0;
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.ReplacementArmor > ReplacementArmor)
                {
                    ReplacementArmor = UsedReaction.ReplacementArmor;
                }
            }

            return ReplacementArmor;
        }

        // True when a reaction has the attacker roll the attack twice and keep the better result.
        public bool GivesFortune()
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.GivesFortune)
                {
                    return true;
                }
            }

            return false;
        }

        // True when a reaction has the attack ignore its circumstance penalties and the flat check against its target.
        public bool IgnoresHindrances()
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.IgnoresHindrances)
                {
                    return true;
                }
            }

            return false;
        }

        // True when a reaction has the attacker roll the attack twice and keep the worse result.
        public bool ImposesMisfortune()
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.ImposesMisfortune)
                {
                    return true;
                }
            }

            return false;
        }

        // Deals the attacker what the reactions give when its attack roll ended at their degree or worse.
        public void ApplyBacklash(Skirmish Fight, PlayerCharacter Attacker, StrikeDegree Degree)
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                foreach (AttackBacklash ActiveBacklash in UsedReaction.ListBacklash)
                {
                    ActiveBacklash.Apply(Fight, Attacker, Degree);
                }
            }
        }

        // True when a reaction loads the attacker's weapon again once the attack is made, as an ally's quick reload.
        public bool ReloadsWeapon()
        {
            foreach (TargetedAttackReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.ReloadsWeapon)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
