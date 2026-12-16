using System;
using System.Globalization;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The hit itself: its damage is computed and its attack animations play. The attacked creature's abilities before the damage follow, then the damage is taken.</summary>
    public sealed class ActionPanelBattleAttackDamagePhase : ActionPanelBattle
    {
        // The kinds of attack an ability can neutralize or reflect.
        public enum AttackTypes { NonScrolls, Scrolls, Penetrate, All, Neutral, Fire, Water, Earth, Air }

        private const string PanelName = "BattleAttackDamagePhase";

        private readonly BattleCreatureInfo Attacker;
        private readonly BattleCreatureInfo Defender;
        private readonly Queue<BattleAttackAnimation> PendingAttackAnimations;
        private bool HitFollows;

        public ActionPanelBattleAttackDamagePhase(SorcererStreetMap Map, BattleContent BattleAssets, BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
            : base(Map, PanelName, BattleAssets)
        {
            this.Attacker = Attacker;
            this.Defender = Defender;
            PendingAttackAnimations = new Queue<BattleAttackAnimation>();
        }

        public override void OnSelect()
        {
            StartHit(Attacker, Defender, out HitFollows);
            if (ActionPanelBattleAttackPhase.PlayAnimations && !Map.IsServer)
            {
                foreach (BattleAttackAnimation AttackAnimationToPlay in BattleAttackAnimation.GetAttackAnimations(Attacker, Defender, Map.GlobalSorcererStreetBattleContext))
                {
                    PendingAttackAnimations.Enqueue(AttackAnimationToPlay);
                }

                StartNextAttackAnimation();
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle))
            {
                return;
            }

            if (PendingAttackAnimations.Count > 0)
            {
                StartNextAttackAnimation();
                return;
            }

            RemoveFromPanelList(this);
            if (HitFollows)
            {
                AddToPanelListAndSelect(new ActionPanelBattleBeforeDamagePhase(Map, BattleAssets, Attacker, Defender));
            }
        }

        protected override void OnCancelPanel()
        {
            PendingAttackAnimations.Clear();
        }

        public override void DoRead(ByteReader BR)
        {
            ReadPlayerInfo(BR, Map);
        }

        public override void DoWrite(ByteWriter BW)
        {
            WritePlayerInfo(BW, Map);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleAttackDamagePhase(Map, BattleAssets, Attacker, Defender);
        }

        private void StartNextAttackAnimation()
        {
            BattleAttackAnimation PendingAnimation = PendingAttackAnimations.Peek();
            bool TargetDefends = PendingAnimation.TargetCreature == Map.GlobalSorcererStreetBattleContext.DefenderCreature;
            ActionPanelBattleAttackAnimationPhase AnimationPanel = new ActionPanelBattleAttackAnimationPhase(Map, PendingAnimation.TargetCreature, PendingAnimation.AnimationPath, TargetDefends, PendingAnimation.DeathAnimationPath);
            AnimationPanel.OnSelect();
            AddToPanelList(AnimationPanel);
            PendingAttackAnimations.Dequeue();
        }

        // HitFollows is false when the attack stopped before its hit: a creature was already dead or gone.
        public static void StartHit(BattleCreatureInfo Attacker, BattleCreatureInfo Defender, out bool HitFollows)
        {
            HitFollows = false;

            ComputeHitDamage(Attacker, Defender);
            if (Attacker.DisplacedFromBattle || Defender.DisplacedFromBattle || Attacker.FinalHP <= 0 || Defender.FinalHP <= 0)
            {
                Defender.DamageReceived = 0;
                return;
            }

            HitFollows = true;
        }

        // Played once the attacked creature's abilities before the damage were applied: the reflection, the damage both creatures take, then the attacker's confusion.
        // AbilitiesFollow is false when the attacker's confusion defeated it.
        public static void ApplyHitDamage(BattleCreatureInfo Attacker, BattleCreatureInfo Defender, out bool AbilitiesFollow, out int DamageDealt)
        {
            AbilitiesFollow = true;

            ComputeReflectedDamage(Attacker, Defender);
            DamageDealt = Math.Max(0, Defender.DamageReceived);
            Defender.ReceiveDamage(Defender.DamageReceived);
            Defender.AttackDamageReceived += DamageDealt;
            if (Attacker.DamageReflectedByOpponent > 0)
            {
                Attacker.ReceiveDamage(Attacker.DamageReflectedByOpponent);
                Attacker.AttackDamageReceived += Attacker.DamageReflectedByOpponent;
            }

            CardAbilities AttackerAbilities = Attacker.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            if (Attacker.FinalHP > 0 && AttackerAbilities.SelfDamageAfterHitPercent > 0 && !AttackerAbilities.ScrollAttack && (AttackerAbilities.SelfDamageAfterHitSource == null
                || AttackerAbilities.SelfDamageAfterHitSource == Attacker.Creature.Enchant))
            {
                long ConfusionDamage = Convert.ToInt64(DamageDealt) * AttackerAbilities.SelfDamageAfterHitPercent / 100;
                Attacker.ConfusionDamage = Convert.ToInt32(Math.Min(int.MaxValue, ConfusionDamage));
                Attacker.ReceiveDamage(Attacker.ConfusionDamage);
                AbilitiesFollow = Attacker.FinalHP > 0;
            }
        }

        public static void ComputeHitDamage(BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            Attacker.DamageReceived = 0;
            Attacker.DamageReceivedIgnoreLandBonus = false;
            Attacker.DamageReflectedByOpponent = 0;
            Attacker.DamageNeutralizedByOpponent = 0;
            Attacker.AttackWasNeutralized = false;
            Attacker.DamageWasCritical = false;
            Attacker.DamageWasPenetrating = false;
            Attacker.ConfusionDamage = 0;
            int NeutralizedDamage = 0;
            int FinalDamage = Attacker.FinalST;

            CardAbilities AttackerAbilities = Attacker.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            CardAbilities DefenderAbilities = Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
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

            if (!AttackerAbilities.ScrollAttack && Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).NeutralizeValue != null)
            {
                bool CanNeutralize = false;

                foreach (AttackTypes ActiveType in Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).ListNeutralizeType)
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
            Attacker.DamageWasPenetrating = !IsScrollAttack && IsPenetratingAttack && FinalDamage + NeutralizedDamage > 0;

            if ((IsScrollAttack && Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).ListNeutralizeType.Contains(AttackTypes.Scrolls)) || IsPenetratingAttack
                && Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).ListNeutralizeType.Contains(AttackTypes.Penetrate))
            {
                Attacker.DamageReceived = 0;
                Attacker.DamageNeutralizedByOpponent = FinalDamage;
                Attacker.AttackWasNeutralized = true;
                Defender.DamageReceived = 0;
                Defender.DamageReceivedIgnoreLandBonus = false;
                return;
            }

            Attacker.DamageNeutralizedByOpponent = NeutralizedDamage;

            Defender.DamageReceived = FinalDamage;
            Defender.DamageReceivedIgnoreLandBonus = IsScrollAttack || (IsPenetratingAttack && FinalDamage > 0);
        }

        // The reflection of a hit, read once the attacked creature's abilities before the damage were applied. The reflected part is taken from the damage the attacked creature receives.
        public static void ComputeReflectedDamage(BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            if (Attacker.AttackWasNeutralized)
            {
                return;
            }

            int ReflectedDamage = 0;
            int FinalDamage = Defender.DamageReceived;
            CardAbilities AttackerAbilities = Attacker.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            CardAbilities DefenderAbilities = Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            if (!AttackerAbilities.ScrollAttack && Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).ReflectValue != null)
            {
                bool CanReflect = false;

                foreach (AttackTypes ActiveType in Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).ListReflectType)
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

            if (ReflectedDamage == 0)
            {
                return;
            }

            Attacker.DamageReflectedByOpponent = ReflectedDamage;
            Attacker.DamageReceived = ReflectedDamage;
            Defender.DamageReceived = FinalDamage;
            if (FinalDamage == 0)
            {
                Defender.DamageReceivedIgnoreLandBonus = false;
            }
        }
    }
}
