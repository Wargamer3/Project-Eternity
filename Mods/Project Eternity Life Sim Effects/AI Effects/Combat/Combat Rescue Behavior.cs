using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Helps the friend that needs it the most: it heals it when it can, walks to it when it stands too far for that, or else goes after the hostile that presses it.
    /// </summary>
    public sealed class CombatRescueBehavior : CombatInstinctBehavior
    {
        private const string Name = "Combat Rescue";
        private const int BaseWeight = 15;
        private const float RescueFeet = 60f;
        private const float BesideFriendFeet = 5f;
        private const float WoundsWorth = 60f;
        // A friend that is dying comes before the fight.
        private const float DyingWorth = 100f;
        // What anyone can do for a friend that is dying, in Content/Life Sim/Spells.
        private const string FirstAidPath = "Pathfinder 2e/Basic Actions/Administer First Aid";
        // It thinks of its own wounds first.
        private const float OwnDangerShare = .5f;

        private PlayerCharacter HelpedFriend;

        public CombatRescueBehavior()
            : base(Name, BaseWeight)
        {
        }

        public override AIBehavior Copy()
        {
            CombatRescueBehavior Clone = new CombatRescueBehavior();
            CopyTo(Clone);
            return Clone;
        }

        protected override int GetAISeverity()
        {
            PlayerCharacter Owner = Params.Owner;
            Skirmish Fight = Owner.Combat.CombatEncounter.Fight;
            HelpedFriend = null;
            float MostNeed = 0f;
            foreach (PlayerCharacter Friend in Fight.Bodies)
            {
                if (Friend == Owner || Friend.Combat.Dead || !Fight.Relations.IsAlly(Owner, Friend) || CombatFrame.Distance(Owner, Friend) > PracticeMath.ToUnits(RescueFeet))
                {
                    continue;
                }

                float Need = GetNeed(Friend);
                if (Need > MostNeed)
                {
                    MostNeed = Need;
                    HelpedFriend = Friend;
                }
            }

            return Convert.ToInt32(MostNeed - SituationAI.GetDanger(Owner) * OwnDangerShare);
        }

        private static float GetNeed(PlayerCharacter Friend)
        {
            if (Friend.CurrentHP > 0)
            {
                return SituationAI.GetWounds(Friend) * WoundsWorth;
            }

            if (Friend.Combat.DyingValue > 0)
            {
                return DyingWorth;
            }

            return 0f;
        }

        protected override void AddAISteps(List<AutomatedAction> ListSteps)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            CombatCapabilityStep HealingStep = PlanAIHealing(HelpedFriend);
            if (HealingStep != null)
            {
                ListSteps.Add(HealingStep);
                return;
            }

            // Too far for it: it goes there first.
            bool CanHelpThere = KnowsHealing() || KnowsFirstAidFor(HelpedFriend);
            if (Encounter.CanUseStride(Owner) && CombatFrame.Distance(Owner, HelpedFriend) > PracticeMath.ToUnits(BesideFriendFeet) * 2f && CanHelpThere)
            {
                Vector3 Place = FightStand.Point(Owner, CombatFrame.PositionSeenBy(Owner, HelpedFriend), PracticeMath.ToUnits(BesideFriendFeet));
                ListSteps.Add(new CombatStrideStep(Owner, Encounter, Place));
                return;
            }

            if (HelpedFriend.CurrentHP <= 0)
            {
                return;
            }

            // It draws the hostile away from its friend.
            PlayerCharacter Aggressor = Encounter.Fight.NearestHostile(HelpedFriend);
            bool IsPressed = Aggressor != null && Encounter.GetAIStrikeWeapon(Aggressor, HelpedFriend) != null;
            if (IsPressed && GetAIFocusTarget() == null && GetAITarget() != Aggressor && EncounterAwareness.CanTarget(Encounter.Fight, Owner, Aggressor))
            {
                ListSteps.Add(new CombatPickTargetStep(Owner, Aggressor));
            }
        }

        // What it can use to help a friend: what anyone knows how to do counts for one that is dying.
        private List<CharacterCapability> GetAIHelpCapabilities(PlayerCharacter Friend)
        {
            PlayerCharacter Owner = Params.Owner;
            List<CharacterCapability> ListHelp = new List<CharacterCapability>();
            List<CharacterCapability> ListKnownCapability = new List<CharacterCapability>(Owner.GetEncounterCapabilities());
            if (Friend.CurrentHP <= 0)
            {
                ListKnownCapability.AddRange(Owner.Combat.CombatEncounter.ListSharedCapability);
            }

            foreach (CharacterCapability KnownCapability in ListKnownCapability)
            {
                if (Owner.Combat.ActionsLeft >= Owner.Combat.GetDiscountedActionCost(KnownCapability))
                {
                    ListHelp.Add(KnownCapability);
                }
            }

            return ListHelp;
        }

        // What heals its friend the most from where it stands. Null when nothing does.
        private CombatCapabilityStep PlanAIHealing(PlayerCharacter Friend)
        {
            PlayerCharacter Owner = Params.Owner;
            CombatCapabilityStep BestStep = null;
            int MostHealing = 0;
            foreach (CharacterCapability HelpCapability in GetAIHelpCapabilities(Friend))
            {
                HelpCapability.Init(Params);
                int ExpectedHealing = GetAIPreview(HelpCapability, Friend).ExpectedHealing;
                if (ExpectedHealing > MostHealing)
                {
                    MostHealing = ExpectedHealing;
                    BestStep = new CombatCapabilityStep(Owner, Owner.Combat.CombatEncounter, HelpCapability, Friend, null);
                }
            }

            return BestStep;
        }

        // True when it is likely to keep its dying friend alive once it stands beside it.
        private bool KnowsFirstAidFor(PlayerCharacter Friend)
        {
            if (Friend.CurrentHP > 0 || Friend.Combat.DyingValue <= 0)
            {
                return false;
            }

            Spell FirstAid = new Spell(FirstAidPath);
            CastableSpell CastableFirstAid = new CastableSpell(Params.Owner, FirstAid);
            foreach (string CastChoice in CastableFirstAid.GetCastChoices())
            {
                CastableSpell ChosenFirstAid = CastableFirstAid.CreateWithChoice(CastChoice);
                if (TreatmentAI.GetExpectedHealingAI(ChosenFirstAid.Prepare(ChosenFirstAid.GetCastRank(), FirstAid.MinActions, null), Friend) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // True when one of its spells heals or stabilizes, wherever its friend stands.
        private bool KnowsHealing()
        {
            PlayerCharacter Owner = Params.Owner;
            foreach (Spell KnownSpell in Owner.GetKnownAndPreparedSpells())
            {
                CastableSpell HelpSpell = new CastableSpell(Owner, KnownSpell, string.Empty, null, KnownSpell.Rank, false);
                LifeSimSpellCastContext SpellCastContext = HelpSpell.Prepare(HelpSpell.GetCastRank(), KnownSpell.MaxActions, null);
                if (HelpSpell.CanCast() && (SpellCastContext.ListHealing.Count > 0 || SpellCastContext.Outcome.Stabilizes))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
