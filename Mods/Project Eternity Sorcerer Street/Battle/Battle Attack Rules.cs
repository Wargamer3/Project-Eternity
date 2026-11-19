using System;
using System.Globalization;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Shared battle rules for attack order, whether a creature can still attack, and the requirement names each battle phase uses.</summary>
    public static class BattleAttackRules
    {
        public const string InvasionRequirement = "Sorcerer Street Invasion";
        public const string BeforeAttackRequirement = "Sorcerer Street Before Attack";
        public const string BeforeDefenseRequirement = "Sorcerer Street Before Defense";
        public const string AfterDefenseRequirement = "Sorcerer Street After Defense";
        public const string AfterEnemySurvivedRequirement = "Sorcerer Street After Enemy Survived";
        public const string BeforeBattleStartRequirement = "Sorcerer Street Before Battle Start";
        public const string BattleStartRequirement = "Sorcerer Street Battle Start";
        public const string CreatureTransformationRequirement = "Sorcerer Street Creature Transformation";
        public const string PlayerTransformationRequirement = "Sorcerer Street Player Transformation";
        public const string ItemTransformationRequirement = "Sorcerer Street Item Transformation";
        public const string CreatureCombinationRequirement = "Sorcerer Street Creature Combination";
        public const string AttackOrderRequirement = "Sorcerer Street Attack Order";
        public const string CreatureModifierRequirement = "Sorcerer Street Creature Phase";
        public const string PlayerEnchantModifierRequirement = "Sorcerer Street Player Enchant Phase";
        public const string CreatureBattleModifierRequirement = "Sorcerer Street Creature Battle Modifiers";
        public const string EnchantModifierRequirement = "Sorcerer Street Enchant Phase";
        public const string ItemModifierRequirement = "Sorcerer Street Item Phase";
        public const string BoostRequirement = "Sorcerer Street Boosts Phase";
        public const string AttackBonusRequirement = "Sorcerer Street Attack Bonus";
        public const string AfterBattleRewardsRequirement = "Sorcerer Street After Battle Rewards";
        public const string BattleEndRequirement = "Sorcerer Street Battle End";
        public const string UponDefeatRequirement = "Sorcerer Street Upon Defeat";
        public const string UponVictoryRequirement = "Sorcerer Street Upon Victory";
        public enum AttackTypes { NonScrolls, Scrolls, Penetrate, All, Neutral, Fire, Water, Earth, Air }

        internal static bool CanAttack(BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            return Attacker.FinalHP > 0 && Defender.FinalHP > 0 && !Attacker.DisplacedFromBattle && !Defender.DisplacedFromBattle;
        }

        //Attacks First Invader, Attacks First Defender, Normal Attack Invader, Normal Attack Defender, Attacks Last Invader and Attacks Last Defender
        public static void DetermineAttackOrder(SorcererStreetBattleContext GlobalSorcererStreetBattleContext, out BattleCreatureInfo FirstAttacker, out BattleCreatureInfo SecondAttacker)
        {
            bool InvaderFirst = !GlobalSorcererStreetBattleContext.GetGlobalAbilities().DefenderAttacksFirst;
            bool InvaderDecided = false;

            if (!GlobalSorcererStreetBattleContext.SelfCreature.Creature.GetCurrentAbilities(GlobalSorcererStreetBattleContext.EffectActivationPhase).AttackLast
                && GlobalSorcererStreetBattleContext.SelfCreature.Creature.GetCurrentAbilities(GlobalSorcererStreetBattleContext.EffectActivationPhase).AttackFirst)
            {
                InvaderFirst = true;
                InvaderDecided = true;
            }
            else if (!GlobalSorcererStreetBattleContext.OpponentCreature.Creature.GetCurrentAbilities(GlobalSorcererStreetBattleContext.EffectActivationPhase).AttackLast
                && GlobalSorcererStreetBattleContext.OpponentCreature.Creature.GetCurrentAbilities(GlobalSorcererStreetBattleContext.EffectActivationPhase).AttackFirst)
            {
                InvaderFirst = false;
                InvaderDecided = true;
            }

            if (!InvaderDecided && GlobalSorcererStreetBattleContext.OpponentCreature.Creature.GetCurrentAbilities(GlobalSorcererStreetBattleContext.EffectActivationPhase).AttackLast)
            {
                InvaderFirst = true;
            }
            else if (!InvaderDecided && GlobalSorcererStreetBattleContext.SelfCreature.Creature.GetCurrentAbilities(GlobalSorcererStreetBattleContext.EffectActivationPhase).AttackLast)
            {
                InvaderFirst = false;
            }

            if (InvaderFirst)
            {
                FirstAttacker = GlobalSorcererStreetBattleContext.SelfCreature;
                SecondAttacker = GlobalSorcererStreetBattleContext.OpponentCreature;
            }
            else
            {
                FirstAttacker = GlobalSorcererStreetBattleContext.OpponentCreature;
                SecondAttacker = GlobalSorcererStreetBattleContext.SelfCreature;
            }
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="GlobalSorcererStreetBattleContext"></param>
        /// <param name="Attacker"></param>
        /// <param name="Defender"></param>
        /// <returns>True if defender dies</returns>
        public static void ComputeDamage(BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            Attacker.DamageReceived = 0;
            Attacker.DamageReceivedIgnoreLandBonus = false;
            Attacker.DamageReflectedByOpponent = 0;
            Attacker.DamageNeutralizedByOpponent = 0;
            Attacker.AttackWasNeutralized = false;
            Attacker.DamageWasCritical = false;
            Attacker.DamageWasPenetrating = false;
            Attacker.ConfusionDamage = 0;
            Attacker.AttackCancelledByConfusion = false;
            int ReflectedDamage = 0;
            int NeutralizedDamage = 0;
            int FinalDamage = Attacker.FinalST;

            CardAbilities AttackerAbilities = Attacker.Creature.GetCurrentAbilities(EffectActivationPhases.Battle);
            CardAbilities DefenderAbilities = Defender.Creature.GetCurrentAbilities(EffectActivationPhases.Battle);
            if (AttackerAbilities.DamageModifier > 0)
            {
                FinalDamage = AttackerAbilities.DamageModifier;
            }

            FinalDamage = Convert.ToInt32(Math.Truncate(FinalDamage * AttackerAbilities.DamageMultiplier));

            bool IsScrollAttack = AttackerAbilities.ScrollAttack;
            bool IsPenetratingAttack = false;

            if (AttackerAbilities.CriticalHit && !IsScrollAttack)
            {
                Attacker.DamageWasCritical = FinalDamage / 2 > 0;
                FinalDamage += FinalDamage / 2;
            }
            else if (IsScrollAttack)
            {
                if (AttackerAbilities.ScrollValue != 0)
                {
                    FinalDamage = AttackerAbilities.ScrollValue;
                }

                if (AttackerAbilities.ScrollCriticalHit)
                {
                    Attacker.DamageWasCritical = FinalDamage / 2 > 0;
                    FinalDamage += FinalDamage / 2;
                }
            }

            if (AttackerAbilities.AttackDamageDisabled)
            {
                FinalDamage = 0;
                Attacker.DamageWasCritical = false;
            }

            if (!AttackerAbilities.ScrollAttack && Defender.Creature.GetCurrentAbilities(EffectActivationPhases.Battle).NeutralizeValue != null)
            {
                bool CanNeutralize = false;

                foreach (AttackTypes ActiveType in Defender.Creature.GetCurrentAbilities(EffectActivationPhases.Battle).ListNeutralizeType)
                {
                    if (ActiveType == AttackTypes.All || (ActiveType == AttackTypes.Air && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Air) >= 0)
                        || (ActiveType == AttackTypes.Fire && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Fire) >= 0) || (ActiveType == AttackTypes.Earth
                        && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Earth) >= 0) || (ActiveType == AttackTypes.Water
                        && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Water) >= 0) || (ActiveType == AttackTypes.Neutral
                        && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Neutral) >= 0))
                    {
                        CanNeutralize = true;
                        break;
                    }
                    else if (ActiveType == AttackTypes.NonScrolls && !AttackerAbilities.ScrollAttack)
                    {
                        CanNeutralize = true;
                        break;
                    }
                }

                if (CanNeutralize)
                {
                    double Value = double.Parse(DefenderAbilities.NeutralizeValue, CultureInfo.InvariantCulture);
                    if (DefenderAbilities.NeutralizeSignOperator == Core.Operators.NumberTypes.Relative)
                    {
                        Value = FinalDamage * Value / 100d;
                    }
                    int Reduction = Convert.ToInt32(Math.Truncate(Value));
                    NeutralizedDamage = Math.Max(0, Math.Min(FinalDamage, Reduction));
                    FinalDamage -= NeutralizedDamage;
                }
            }

            if (!AttackerAbilities.ScrollAttack && Defender.Creature.GetCurrentAbilities(EffectActivationPhases.Battle).ReflectValue != null)
            {
                bool CanReflect = false;

                foreach (AttackTypes ActiveType in Defender.Creature.GetCurrentAbilities(EffectActivationPhases.Battle).ListReflectType)
                {
                    if (ActiveType == AttackTypes.All || (ActiveType == AttackTypes.Air && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Air) >= 0)
                        || (ActiveType == AttackTypes.Fire && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Fire) >= 0) || (ActiveType == AttackTypes.Earth
                        && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Earth) >= 0) || (ActiveType == AttackTypes.Water
                        && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Water) >= 0) || (ActiveType == AttackTypes.Neutral
                        && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Neutral) >= 0))
                    {
                        CanReflect = true;
                    }
                    else if (ActiveType == AttackTypes.NonScrolls && !AttackerAbilities.ScrollAttack)
                    {
                        CanReflect = true;
                    }
                }

                if (CanReflect)
                {
                    double Value = double.Parse(DefenderAbilities.ReflectValue, CultureInfo.InvariantCulture);
                    if (DefenderAbilities.ReflectSignOperator == Core.Operators.NumberTypes.Relative)
                    {
                        Value = FinalDamage * Value / 100d;
                    }
                    int Reduction = Convert.ToInt32(Math.Truncate(Value));
                    ReflectedDamage = Math.Max(0, Math.Min(FinalDamage, Reduction));
                    FinalDamage -= ReflectedDamage;
                }
            }

            if (!IsScrollAttack && AttackerAbilities.ArrayPenetrateAffinity != null)
            {
                IsPenetratingAttack = AttackerAbilities.ArrayPenetrateAffinity.Length == 0;
                foreach (CreatureCard.ElementalAffinity Affinity in AttackerAbilities.ArrayPenetrateAffinity)
                {
                    if (Array.IndexOf(DefenderAbilities.ArrayElementAffinity, Affinity) >= 0)
                    {
                        IsPenetratingAttack = true;
                        break;
                    }
                }
            }
            Attacker.DamageWasPenetrating = !IsScrollAttack && IsPenetratingAttack && FinalDamage + NeutralizedDamage + ReflectedDamage > 0;

            if ((IsScrollAttack && Defender.Creature.GetCurrentAbilities(EffectActivationPhases.Battle).ListNeutralizeType.Contains(AttackTypes.Scrolls)) || IsPenetratingAttack
                && Defender.Creature.GetCurrentAbilities(EffectActivationPhases.Battle).ListNeutralizeType.Contains(AttackTypes.Penetrate))
            {
                Attacker.DamageReceived = 0;
                Attacker.DamageNeutralizedByOpponent = FinalDamage;
                Attacker.AttackWasNeutralized = true;
                Defender.DamageReceived = 0;
                Defender.DamageReceivedIgnoreLandBonus = false;
                return;
            }

            if (ReflectedDamage > 0)
            {
                Attacker.DamageReflectedByOpponent = ReflectedDamage;
                Attacker.DamageReceived = ReflectedDamage;
            }

            Attacker.DamageNeutralizedByOpponent = NeutralizedDamage;

            Defender.DamageReceived = FinalDamage;
            Defender.DamageReceivedIgnoreLandBonus = IsScrollAttack || (IsPenetratingAttack && FinalDamage > 0);
        }

        public static bool ApplyAttack(BattleCreatureInfo Attacker, BattleCreatureInfo Defender, SorcererStreetBattleContext Context = null)
        {
            if (!CanAttack(Attacker, Defender))
            {
                return false;
            }
            if (Context != null)
            {
                BattleCreatureInfo PreviousSelf = Context.SelfCreature;
                BattleCreatureInfo PreviousOpponent = Context.OpponentCreature;
                try
                {
                    Context.SetCreatures(Defender, Attacker);
                    foreach (SkillActivationContext Activation in Context.GetAvailableActivation(BeforeDefenseRequirement))
                    {
                        Context.ActivateSkill(Activation);
                    }
                    Context.SetCreatures(Attacker, Defender);
                    foreach (SkillActivationContext Activation in Context.GetAvailableActivation(BeforeAttackRequirement))
                    {
                        Context.ActivateSkill(Activation);
                    }
                }
                finally
                {
                    Context.SetCreatures(PreviousSelf, PreviousOpponent);
                }
            }
            ComputeDamage(Attacker, Defender);
            if (Attacker.DisplacedFromBattle || Defender.DisplacedFromBattle || Attacker.FinalHP <= 0 || Defender.FinalHP <= 0)
            {
                Defender.DamageReceived = 0;
                return true;
            }
            CardAbilities AttackerAbilities = Attacker.Creature.GetCurrentAbilities(EffectActivationPhases.Battle);
            if (AttackerAbilities.SelfDamageBeforeAttackPercent > 0 && !AttackerAbilities.ScrollAttack && (AttackerAbilities.SelfDamageBeforeAttackSource == null
                || AttackerAbilities.SelfDamageBeforeAttackSource == Attacker.Creature.Enchant))
            {
                long ConfusionDamage = Convert.ToInt64(Math.Max(0, Defender.DamageReceived)) * AttackerAbilities.SelfDamageBeforeAttackPercent / 100;
                Attacker.ConfusionDamage = Convert.ToInt32(Math.Min(int.MaxValue, ConfusionDamage));
                Attacker.ReceiveDamage(Attacker.ConfusionDamage);
                if (Attacker.FinalHP <= 0)
                {
                    Attacker.AttackCancelledByConfusion = true;
                    return true;
                }
            }
            int DamageDealt = Math.Max(0, Defender.DamageReceived);
            Defender.ReceiveDamage(Defender.DamageReceived);
            Defender.AttackDamageReceived += Math.Max(0, Defender.DamageReceived);
            if (Attacker.DamageReflectedByOpponent > 0)
            {
                Attacker.ReceiveDamage(Attacker.DamageReflectedByOpponent);
                Attacker.AttackDamageReceived += Attacker.DamageReflectedByOpponent;
            }
            if (Context != null)
            {
                BattleCreatureInfo PreviousSelf = Context.SelfCreature;
                BattleCreatureInfo PreviousOpponent = Context.OpponentCreature;
                try
                {
                    Context.SetCreatures(Defender, Attacker);
                    foreach (SkillActivationContext Activation in Context.GetAvailableActivation(AfterDefenseRequirement))
                    {
                        Context.ActivateSkill(Activation);
                    }
                    if (DamageDealt > 0)
                    {
                        Context.SetCreatures(Attacker, Defender);
                        foreach (SkillActivationContext Activation in Context.GetAvailableActivation(AttackBonusRequirement))
                        {
                            Context.ActivateSkill(Activation);
                        }
                    }
                    if (Defender.FinalHP > 0 && !Defender.DisplacedFromBattle)
                    {
                        Context.SetCreatures(Attacker, Defender);
                        foreach (SkillActivationContext Activation in Context.GetAvailableActivation(AfterEnemySurvivedRequirement))
                        {
                            Context.ActivateSkill(Activation);
                        }
                    }
                }
                finally
                {
                    Context.SetCreatures(PreviousSelf, PreviousOpponent);
                }
            }
            return true;
        }
    }
}
