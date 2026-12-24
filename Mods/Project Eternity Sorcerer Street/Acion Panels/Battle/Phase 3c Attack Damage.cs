using System;
using System.Globalization;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelBattleAttackDamagePhase : ActionPanelBattle
    {
        public enum AttackTypes { NonScrolls, Scrolls, Penetrate, All, Neutral, Fire, Water, Earth, Air }

        private const string PanelName = "BattleAttackDamagePhase";
        public const string ScrollHitRequirementName = "Sorcerer Street Scroll Attack Hits";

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
                AddToPanelListAndSelect(new ActionPanelBattleApplyDamagePhase(Map, BattleAssets, Attacker, Defender));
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

        public static void ApplyHitDamage(BattleCreatureInfo Attacker, BattleCreatureInfo Defender, out bool AbilitiesFollow, out int DamageDealt)
        {
            AbilitiesFollow = true;

            ComputeReflectedDamage(Attacker, Defender);
            DamageDealt = Math.Max(0, Defender.DamageReceived);
            Defender.ReceiveDamage(Defender.DamageReceived);
            Defender.AttackDamageReceived += DamageDealt;
            CardAbilities AttackerAbilities = Attacker.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            if (!AttackerAbilities.ScrollAttack)
            {
                Defender.NormalAttackDamageReceived += DamageDealt;
            }

            if (Attacker.DamageReflectedByOpponent > 0)
            {
                Attacker.ReceiveDamage(Attacker.DamageReflectedByOpponent);
                Attacker.AttackDamageReceived += Attacker.DamageReflectedByOpponent;
            }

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

            bool IgnoresProtection = AttackerAbilities.IgnoresAttackProtection && !IsScrollAttack;
            if (!IsScrollAttack && !IgnoresProtection)
            {
                foreach (DamageNeutralization ActiveNeutralization in DefenderAbilities.ListNeutralization)
                {
                    if (ActiveNeutralization.AppliesTo(AttackerAbilities))
                    {
                        NeutralizedDamage = Math.Max(NeutralizedDamage, ActiveNeutralization.GetNeutralizedDamage(FinalDamage));
                    }
                }

                FinalDamage -= NeutralizedDamage;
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

            if ((IsScrollAttack && DefenderAbilities.NeutralizesAttackType(AttackTypes.Scrolls))
                || (IsPenetratingAttack && !IgnoresProtection && DefenderAbilities.NeutralizesAttackType(AttackTypes.Penetrate)))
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

        public static bool IsAttackOfType(AttackTypes AttackType, CardAbilities AttackerAbilities)
        {
            switch (AttackType)
            {
                case AttackTypes.Scrolls:
                    return AttackerAbilities.ScrollAttack;

                case AttackTypes.All:
                case AttackTypes.NonScrolls:
                    return !AttackerAbilities.ScrollAttack;

                case AttackTypes.Neutral:
                    return HasNonScrollAffinity(AttackerAbilities, CreatureCard.ElementalAffinity.Neutral);

                case AttackTypes.Fire:
                    return HasNonScrollAffinity(AttackerAbilities, CreatureCard.ElementalAffinity.Fire);

                case AttackTypes.Water:
                    return HasNonScrollAffinity(AttackerAbilities, CreatureCard.ElementalAffinity.Water);

                case AttackTypes.Earth:
                    return HasNonScrollAffinity(AttackerAbilities, CreatureCard.ElementalAffinity.Earth);

                case AttackTypes.Air:
                    return HasNonScrollAffinity(AttackerAbilities, CreatureCard.ElementalAffinity.Air);

                default:
                    return false;
            }
        }

        private static bool HasNonScrollAffinity(CardAbilities AttackerAbilities, CreatureCard.ElementalAffinity Affinity)
        {
            return !AttackerAbilities.ScrollAttack && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, Affinity) >= 0;
        }

        public static void ComputeReflectedDamage(BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            if (Attacker.AttackWasNeutralized)
            {
                return;
            }

            int FinalDamage = Defender.DamageReceived;
            CardAbilities AttackerAbilities = Attacker.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            if (AttackerAbilities.IgnoresAttackProtection && !AttackerAbilities.ScrollAttack)
            {
                return;
            }

            CardAbilities DefenderAbilities = Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            double ReflectedValue = 0;
            foreach (DamageReflection ActiveReflection in DefenderAbilities.ListReflection)
            {
                if (!ActiveReflection.IncreasesExistingReflection && ActiveReflection.AppliesTo(AttackerAbilities))
                {
                    ReflectedValue = ActiveReflection.GetReflectedDamage(FinalDamage, ReflectedValue);
                }
            }

            foreach (DamageReflection ActiveReflection in DefenderAbilities.ListReflection)
            {
                if (ActiveReflection.IncreasesExistingReflection && ActiveReflection.AppliesTo(AttackerAbilities))
                {
                    ReflectedValue = ActiveReflection.GetReflectedDamage(FinalDamage, ReflectedValue);
                }
            }

            int ReflectedDamage = Math.Max(0, Math.Min(FinalDamage, Convert.ToInt32(Math.Truncate(ReflectedValue))));
            FinalDamage -= ReflectedDamage;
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
