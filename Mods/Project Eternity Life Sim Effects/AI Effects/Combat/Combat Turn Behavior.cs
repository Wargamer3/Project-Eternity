using System;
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
        // The previews of the plan under way, which asks for the same ones several times while nothing changes in the fight. Empty between two plans.
        private readonly Dictionary<CharacterCapability, Dictionary<PlayerCharacter, AIActionPreview>> DicPlanPreviewByCapability;
        // Whether the capabilities the same plan asked about can be used now.
        private readonly Dictionary<CharacterCapability, bool> DicPlanUseByCapability;
        private bool KeepsPreviews;
        // The thought the previews are for, in an action fight.
        private int PreviewedThoughtNumber;
        // The plan that made it eligible.
        private List<AutomatedAction> ListPlannedStep;

        protected CombatTurnBehavior(string BehaviorName, int PlannedWeight)
            : base(BehaviorName)
        {
            this.PlannedWeight = PlannedWeight;
            DicPlanPreviewByCapability = new Dictionary<CharacterCapability, Dictionary<PlayerCharacter, AIActionPreview>>();
            DicPlanUseByCapability = new Dictionary<CharacterCapability, bool>();
            ListPlannedStep = new List<AutomatedAction>();
        }

        protected void StartKeepingPreviews()
        {
            ActionThought Thought = GetThought();
            if (Thought == null || Thought.Number != PreviewedThoughtNumber)
            {
                ForgetPreviews();
            }

            if (Thought != null)
            {
                PreviewedThoughtNumber = Thought.Number;
            }

            KeepsPreviews = true;
        }

        protected void StopKeepingPreviews()
        {
            ActionThought Thought = GetThought();
            if (Thought == null || !Thought.IsUnfinished)
            {
                ForgetPreviews();
            }

            KeepsPreviews = false;
        }

        private void ForgetPreviews()
        {
            DicPlanPreviewByCapability.Clear();
            DicPlanUseByCapability.Clear();
        }

        // Null in a fight in turns, where the owner decides at once.
        private ActionThought GetThought()
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (!Encounter.RealTime)
            {
                return null;
            }

            return Encounter.Action.GetBrain(Params.Owner).Thought;
        }

        // True when the owner has weighed enough for this frame. The plan it leads to isn't used: it plans again in the next one, with what it weighed.
        protected bool IsLeftForNextFrame()
        {
            ActionThought Thought = GetThought();
            return KeepsPreviews && Thought != null && Thought.IsUnfinished;
        }

        private bool WeighsOneMore()
        {
            ActionThought Thought = GetThought();
            return !KeepsPreviews || Thought == null || Thought.WeighsOneMore();
        }

        /// <summary>
        /// True when the owner has the actions for the capability and all its effects can take place.
        /// </summary>
        protected bool CanUseNowAI(CharacterCapability EncounterCapability)
        {
            if (Params.Owner.Combat.ActionsLeft < Params.Owner.Combat.GetDiscountedActionCost(EncounterCapability))
            {
                return false;
            }

            bool IsUsable;
            if (KeepsPreviews && DicPlanUseByCapability.TryGetValue(EncounterCapability, out IsUsable))
            {
                return IsUsable;
            }

            if (!WeighsOneMore())
            {
                return false;
            }

            IsUsable = CanActivateAllEffects(EncounterCapability);
            if (KeepsPreviews)
            {
                DicPlanUseByCapability.Add(EncounterCapability, IsUsable);
            }

            return IsUsable;
        }

        private static bool CanActivateAllEffects(CharacterCapability EncounterCapability)
        {
            foreach (ActionEffect ActiveEffect in EncounterCapability.ListActionEffect)
            {
                if (!ActiveEffect.CanActivate(EncounterCapability))
                {
                    return false;
                }
            }

            return true;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            ListPlannedStep = GetAIExecutionPlan(Map);
            if (ListPlannedStep.Count == 0)
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = PlannedWeight;
            }
        }

        public override List<AutomatedAction> GetChosenPlan(NavMapGameManager Map)
        {
            return ListPlannedStep;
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
            return ApproachAI.GetTarget(Params.Owner);
        }

        /// <summary>
        /// The hostile the leader of the owner told it to strike first, while it still stands in the fight and the owner can detect it. Null otherwise.
        /// </summary>
        protected PlayerCharacter GetAIFocusTarget()
        {
            return ApproachAI.GetFocusTarget(Params.Owner);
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
            return ApproachAI.GetAnchor(Params.Owner);
        }

        /// <summary>
        /// Whether the owner follows a character that still stands where it does.
        /// </summary>
        protected bool IsFollowing()
        {
            return ApproachAI.IsFollowing(Params.Owner);
        }

        /// <summary>
        /// Asks each effect of the capability to preview its activation on the target, and returns what the effects expect, less what the action would cost the owner.
        /// </summary>
        protected AIActionPreview GetAIPreview(CharacterCapability EncounterCapability, PlayerCharacter AimTarget)
        {
            if (!KeepsPreviews || AimTarget == null)
            {
                return CreateAIPreview(EncounterCapability, AimTarget);
            }

            if (!DicPlanPreviewByCapability.ContainsKey(EncounterCapability))
            {
                DicPlanPreviewByCapability[EncounterCapability] = new Dictionary<PlayerCharacter, AIActionPreview>();
            }

            Dictionary<PlayerCharacter, AIActionPreview> DicPreviewByTarget = DicPlanPreviewByCapability[EncounterCapability];
            if (!DicPreviewByTarget.ContainsKey(AimTarget))
            {
                if (!WeighsOneMore())
                {
                    SetAIActivationContext(EncounterCapability, AimTarget);
                    return new AIActionPreview();
                }

                DicPreviewByTarget[AimTarget] = CreateAIPreview(EncounterCapability, AimTarget);
            }

            SetAIActivationContext(EncounterCapability, AimTarget);
            return DicPreviewByTarget[AimTarget];
        }

        private AIActionPreview CreateAIPreview(CharacterCapability EncounterCapability, PlayerCharacter AimTarget)
        {
            bool IsFullyPreviewed;
            AIActionPreview CapabilityPreview = GetAIPreview(EncounterCapability, AimTarget, out IsFullyPreviewed);
            LowerForAnswerAI(CapabilityPreview, EncounterCapability, AimTarget);
            return CapabilityPreview;
        }

        private void SetAIActivationContext(CharacterCapability EncounterCapability, PlayerCharacter AimTarget)
        {
            Params.ActivationContext.ActivatedAction = EncounterCapability;
            Params.ActivationContext.User = Params.Owner;
            Params.ActivationContext.Target = AimTarget;
            Params.ActivationContext.Weapon = null;
            Params.ActivationContext.TargetSection = null;
        }

        /// <summary>
        /// Asks each effect of the capability to preview its activation on the target, and returns what the effects expect.
        /// IsFullyPreviewed tells whether every effect accounted for its outcome; an effect without a preview leaves the outcome unknown.
        /// </summary>
        protected AIActionPreview GetAIPreview(CharacterCapability EncounterCapability, PlayerCharacter AimTarget, out bool IsFullyPreviewed)
        {
            AIActionPreview CapabilityPreview = new AIActionPreview();
            SetAIActivationContext(EncounterCapability, AimTarget);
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

        // What the spells on the owner whose trigger it knows would deal it for the action counts against what it expects from it.
        private void LowerForAnswerAI(AIActionPreview CapabilityPreview, CharacterCapability EncounterCapability, PlayerCharacter AimTarget)
        {
            PlayerCharacter Owner = Params.Owner;
            Skirmish Fight = Owner.Combat.CombatEncounter.Fight;
            CreatureAction ConsideredAction = new CreatureAction(Fight, Owner, Owner.Combat.GetActionKind(EncounterCapability), CreatureAction.Scopes.Whole, EncounterCapability, AimTarget);
            int AnswerDamage = KnownSpellTriggers.GetAnswerDamage(Fight, ConsideredAction);
            if (AnswerDamage <= 0)
            {
                return;
            }

            CapabilityPreview.ExpectedWeakening = Math.Max(0, CapabilityPreview.ExpectedWeakening - AnswerDamage);
            CapabilityPreview.ExpectedDamage = Math.Max(0, CapabilityPreview.ExpectedDamage - AnswerDamage);
            CapabilityPreview.ExpectedHealing = Math.Max(0, CapabilityPreview.ExpectedHealing - AnswerDamage);
            CapabilityPreview.ExpectedDamageAvoided = Math.Max(0, CapabilityPreview.ExpectedDamageAvoided - AnswerDamage);
            CapabilityPreview.ExpectedAddedStrikeDamage = Math.Max(0, CapabilityPreview.ExpectedAddedStrikeDamage - AnswerDamage);
            if (CapabilityPreview.ExpectedDamage <= 0 && CapabilityPreview.ExpectedWeakening <= 0)
            {
                CapabilityPreview.ExpectedHostileTargetCount = 0;
            }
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
            ApproachAI.GetStrikeBand(Params.Owner, out Near, out Far);
        }
    }
}
