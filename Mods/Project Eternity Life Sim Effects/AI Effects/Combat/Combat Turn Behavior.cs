using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A behavior that spends the owner's turn in an overworld encounter. It is eligible only while it has a plan.
    /// </summary>
    public abstract class CombatTurnBehavior : OverworldCombatBehavior
    {
        private readonly int PlannedWeight;

        protected CombatTurnBehavior(string BehaviorName, int PlannedWeight)
            : base(BehaviorName)
        {
            this.PlannedWeight = PlannedWeight;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (GetAIExecutionPlan(Map).Count == 0)
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = PlannedWeight;
            }
        }

        protected bool IsInEncounter()
        {
            return Params != null && Params.Owner != null && Params.Owner.Combat.CombatEncounter != null;
        }

        /// <summary>
        /// The hostile the owner fights: the one its leader told it to strike first while it still stands in the fight,
        /// or else the hostile nearest to where its posture keeps it.
        /// </summary>
        protected PlayerCharacter GetAITarget()
        {
            PlayerCharacter FocusTarget = GetAIFocusTarget();
            if (FocusTarget != null)
            {
                return FocusTarget;
            }

            PlayerCharacter Owner = Params.Owner;
            return Owner.Combat.CombatEncounter.Fight.NearestHostile(Owner, GetAIAnchor());
        }

        /// <summary>
        /// The hostile the leader of the owner told it to strike first, while it still stands in the fight and the owner can detect it. Null otherwise.
        /// </summary>
        protected PlayerCharacter GetAIFocusTarget()
        {
            PlayerCharacter Owner = Params.Owner;
            Skirmish Fight = Owner.Combat.CombatEncounter.Fight;
            PlayerCharacter FocusTarget = Owner.Combat.Tactics.GetFocusTarget();
            if (FocusTarget != null && FocusTarget.CurrentHP > 0 && Fight.Bodies.Contains(FocusTarget) && Fight.Relations.IsHostile(Owner, FocusTarget)
                && EncounterAwareness.CanTarget(Fight, Owner, FocusTarget))
            {
                return FocusTarget;
            }

            return null;
        }

        /// <summary>
        /// Whether a hostile capability may aim at the target: any standing hostile, or only the focus target while the owner has one.
        /// </summary>
        protected bool CanAimAt(PlayerCharacter AimTarget)
        {
            PlayerCharacter Owner = Params.Owner;
            Skirmish Fight = Owner.Combat.CombatEncounter.Fight;
            if (AimTarget.CurrentHP <= 0 || !Fight.Relations.IsHostile(Owner, AimTarget) || !EncounterAwareness.CanTarget(Fight, Owner, AimTarget))
            {
                return false;
            }

            PlayerCharacter FocusTarget = GetAIFocusTarget();
            return FocusTarget == null || FocusTarget == AimTarget;
        }

        /// <summary>
        /// Where the posture of the owner keeps it: the place it holds, the character it follows, or where it stands.
        /// </summary>
        protected Vector3 GetAIAnchor()
        {
            PlayerCharacter Owner = Params.Owner;
            CombatTactics Tactics = Owner.Combat.Tactics;
            if (Tactics.Posture == CombatTactics.Postures.HoldPosition)
            {
                return Tactics.GetHeldPlace(Owner.SharedMapContex.CurrentMapInfo);
            }
            if (Tactics.Posture == CombatTactics.Postures.Follow && IsFollowing())
            {
                return CombatFrame.PositionSeenBy(Owner, Tactics.FollowedCharacter);
            }

            return Owner.Position;
        }

        /// <summary>
        /// Whether the owner follows a character that still stands where it does.
        /// </summary>
        protected bool IsFollowing()
        {
            PlayerCharacter Owner = Params.Owner;
            PlayerCharacter Leader = Owner.Combat.Tactics.FollowedCharacter;
            return Leader != null && Leader.CurrentHP > 0 && Leader.SharedMapContex != null && Leader.SharedMapContex.CurrentMapInfo == Owner.SharedMapContex.CurrentMapInfo;
        }

        /// <summary>
        /// Asks each effect of the capability to preview its activation on the target, and returns what the effects expect.
        /// </summary>
        protected AIActionPreview GetAIPreview(CharacterCapability EncounterCapability, PlayerCharacter AimTarget)
        {
            bool IsFullyPreviewed;
            return GetAIPreview(EncounterCapability, AimTarget, out IsFullyPreviewed);
        }

        /// <summary>
        /// Asks each effect of the capability to preview its activation on the target, and returns what the effects expect.
        /// IsFullyPreviewed tells whether every effect accounted for its outcome; an effect without a preview leaves the outcome unknown.
        /// </summary>
        protected AIActionPreview GetAIPreview(CharacterCapability EncounterCapability, PlayerCharacter AimTarget, out bool IsFullyPreviewed)
        {
            AIActionPreview CapabilityPreview = new AIActionPreview();
            Params.ActivationContext.ActivatedAction = EncounterCapability;
            Params.ActivationContext.User = Params.Owner;
            Params.ActivationContext.Target = AimTarget;
            Params.ActivationContext.Weapon = null;
            Params.ActivationContext.TargetSection = null;
            Params.AIActionPreview = CapabilityPreview;
            IsFullyPreviewed = true;
            foreach (ActionEffect ActiveEffect in EncounterCapability.ListActionEffect)
            {
                if (!ActiveEffect.PreviewForAI())
                {
                    IsFullyPreviewed = false;
                }
            }

            Params.AIActionPreview = null;

            return CapabilityPreview;
        }

        /// <summary>
        /// Asks each effect of a spell capability to preview its cast at the section of a barrier, as a spell that breaks a wall (SpellAimAI). The preview's
        /// expected damage is the damage the section would take.
        /// </summary>
        protected AIActionPreview GetAIPreviewAtSection(CharacterCapability SpellCapability, BarrierSectionTarget Section)
        {
            AIActionPreview CapabilityPreview = new AIActionPreview();
            Params.ActivationContext.ActivatedAction = SpellCapability;
            Params.ActivationContext.User = Params.Owner;
            Params.ActivationContext.Target = null;
            Params.ActivationContext.Weapon = null;
            Params.ActivationContext.TargetSection = Section;
            Params.AIActionPreview = CapabilityPreview;
            foreach (ActionEffect ActiveEffect in SpellCapability.ListActionEffect)
            {
                ActiveEffect.PreviewForAI();
            }

            Params.AIActionPreview = null;
            Params.ActivationContext.TargetSection = null;
            return CapabilityPreview;
        }

        /// <summary>
        /// The capability the owner can use now in the encounter with the effect named, such as Seek or Hide, or null.
        /// </summary>
        protected CharacterCapability GetAICapability(string EffectTypeName)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            foreach (CharacterCapability EncounterCapability in Encounter.GetCapabilitiesInEncounter(Owner))
            {
                EncounterCapability.Init(Params);
                foreach (ActionEffect ActiveEffect in EncounterCapability.ListActionEffect)
                {
                    if (ActiveEffect.EffectTypeName == EffectTypeName && ActiveEffect.CanActivate(EncounterCapability))
                    {
                        return EncounterCapability;
                    }
                }
            }

            return null;
        }

        protected bool IsInStrikeRange(PlayerCharacter Target)
        {
            PlayerCharacter Owner = Params.Owner;

            return Owner.Combat.CombatEncounter.GetAIStrikeWeapon(Owner, Target) != null;
        }

        /// <summary>
        /// The distances the owner wants to keep from its target, taken from the weapon it moves into position for.
        /// </summary>
        protected void GetStrikeBand(out float Near, out float Far)
        {
            PlayerCharacter Owner = Params.Owner;
            FightStand.WeaponBand(Owner, out Near, out Far);
            // The weapon it approaches with, such as the attack of its battle form, sets the band even when it is the weapon it holds.
            Weapon StrikeWeapon = Owner.Combat.CombatEncounter.GetAIApproachWeapon(Owner);
            if (StrikeWeapon != null)
            {
                if (StrikeWeapon.NearRange > 0f)
                {
                    Near = StrikeWeapon.NearRange;
                }

                Far = StrikeWeapon.FarRange + Owner.ActiveSpells.GetReachBonusFeet(StrikeWeapon) * PracticeMath.FeetToMeters;
                if (Far < Near)
                {
                    Near = Far;
                }
            }
        }
    }
}
