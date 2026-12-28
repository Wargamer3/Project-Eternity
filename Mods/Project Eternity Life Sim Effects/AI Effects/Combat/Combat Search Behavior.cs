using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Looks for a hostile the owner lost track of, once it detects no hostile left, at the space it last knew it in (EncounterGuessedSpace):
    /// it Strikes that space when it is within reach and the owner hasn't Struck yet this turn, Seeks a burst on it when the owner sees it close enough,
    /// and walks toward it otherwise. A Seek that finds the hostile, or a Strike that hits it, lets the other behaviors fight it again.
    /// </summary>
    public sealed class CombatSearchBehavior : CombatTurnBehavior
    {
        // The farthest the owner Seeks from: farther, it walks closer first.
        private const float SeekDistanceFeet = 30f;
        private const int ScannedFeet = 15;

        public CombatSearchBehavior()
            : base("Combat Search", 20)
        {
        }

        public override AIBehavior Copy()
        {
            CombatSearchBehavior Clone = new CombatSearchBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter())
            {
                return ListSteps;
            }

            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (!Encounter.CanAct(Owner) || Owner.Combat.Tactics.Posture == CombatTactics.Postures.Retreat)
            {
                return ListSteps;
            }

            PlayerCharacter AITarget = GetAITarget();
            if (AITarget != null)
            {
                // It has an action to spare once it has nothing better to strike, or when it can't strike at all.
                bool HasSpareAction = IsInStrikeRange(AITarget) || !Owner.Combat.AllowsStrike(OverworldEncounter.GetEncounterStrikeWeapon(Owner));
                CombatSeekStep ExaminationStep = null;
                if (HasSpareAction)
                {
                    ExaminationStep = PlanAIExamination();
                }

                if (ExaminationStep != null)
                {
                    ListSteps.Add(ExaminationStep);
                }

                return ListSteps;
            }

            PlayerCharacter LostHostile = GetAILostHostile();
            if (LostHostile == null)
            {
                return ListSteps;
            }

            Vector3 GuessedSpace = EncounterGuessedSpace.GetAIGuessedSpace(Encounter.Fight, Owner, LostHostile);
            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Owner);
            if (Owner.Combat.HasStrikeAction() && Owner.Combat.StrikesThisTurn == 0 && StrikeWeapon != null
                && Encounter.IsSpaceWithinStrikeReach(Owner, StrikeWeapon, GuessedSpace, new StrikeChoice()))
            {
                ListSteps.Add(new CombatStrikeSpaceStep(Owner, Encounter, GuessedSpace, StrikeWeapon));
                return ListSteps;
            }

            if (Owner.Combat.ActionsLeft <= 0)
            {
                return ListSteps;
            }

            CharacterCapability SeekCapability = GetAICapability(EncounterSeekEffect.Name);
            Vector3 Offset = GuessedSpace - Owner.Position;
            Offset.Z = 0f;
            if (SeekCapability != null && Offset.Length() <= PracticeMath.ToUnits(SeekDistanceFeet)
                && EncounterSeek.CanScan(Owner, EncounterSeek.Areas.Burst, GuessedSpace))
            {
                ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, SeekCapability, LostHostile, null));
                return ListSteps;
            }

            // It stops next to the space, as next to a creature of its own size standing there, so its Strike reaches the space and it doesn't stand on it.
            if (Encounter.CanUseStride(Owner))
            {
                ListSteps.Add(new CombatStrideStep(Owner, Encounter, FightStand.Point(Owner, GuessedSpace, 2f * Owner.CreatureSize.GetSpaceRadiusUnits())));
            }

            return ListSteps;
        }

        // With an action to spare, the owner looks closer at what an illusion shows it. Null when it believes in none within its reach.
        private CombatSeekStep PlanAIExamination()
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            CharacterCapability SeekCapability = GetAICapability(EncounterSeekEffect.Name);
            if (SeekCapability == null)
            {
                return null;
            }

            int ActionCost = Owner.Combat.GetDiscountedActionCost(SeekCapability);
            if (Owner.Combat.ActionsLeft < ActionCost)
            {
                return null;
            }

            foreach (ActiveSpell Illusion in IllusionExamination.GetIllusions(Encounter.Fight))
            {
                Vector3 IllusionPlace;
                if (!IllusionExamination.CanExamine(Encounter.Fight, Owner, Illusion))
                {
                    continue;
                }

                if (!SpellPlaces.GetPlace(Illusion, Owner, out IllusionPlace) || Illusion.ListAffected.Contains(Owner))
                {
                    IllusionPlace = Owner.Position;
                }

                bool IsNear = Vector3.Distance(IllusionPlace, Owner.Position) <= PracticeMath.ToUnits(SeekDistanceFeet);
                if (IsNear && (IllusionPlace == Owner.Position || EncounterSeek.CanScan(Owner, EncounterSeek.Areas.Burst, IllusionPlace)))
                {
                    SpellDamageArea ScannedArea = EncounterSeek.CreateScannedArea(Owner, EncounterSeek.Areas.Burst, ScannedFeet, IllusionPlace);
                    return new CombatSeekStep(Owner, Encounter, SeekCapability, ActionCost, ScannedArea);
                }
            }

            return null;
        }

        // The living hostile the owner can't detect whose last known space is the nearest to it, or null.
        private PlayerCharacter GetAILostHostile()
        {
            PlayerCharacter Owner = Params.Owner;
            Skirmish Fight = Owner.Combat.CombatEncounter.Fight;
            PlayerCharacter LostHostile = null;
            float Nearest = float.MaxValue;
            foreach (PlayerCharacter Hostile in Fight.Bodies)
            {
                if (Hostile.CurrentHP <= 0 || !Fight.Relations.IsHostile(Owner, Hostile) || EncounterAwareness.CanTarget(Fight, Owner, Hostile)
                    || !Fight.Awareness.HasLastKnownPlace(Owner, Hostile))
                {
                    continue;
                }

                float Distance = Vector3.Distance(Owner.Position, EncounterGuessedSpace.GetAIGuessedSpace(Fight, Owner, Hostile));
                if (Distance < Nearest)
                {
                    Nearest = Distance;
                    LostHostile = Hostile;
                }
            }

            return LostHostile;
        }
    }

    // A Strike at the space the owner guesses for a hostile it can't detect.
    public sealed class CombatStrikeSpaceStep : CombatTurnStep
    {
        private readonly Vector3 GuessedSpace;
        private readonly Weapon StrikeWeapon;

        public CombatStrikeSpaceStep(PlayerCharacter Owner, OverworldEncounter Encounter, Vector3 GuessedSpace, Weapon StrikeWeapon)
            : base("StrikeSpace", Owner, Encounter)
        {
            this.GuessedSpace = GuessedSpace;
            this.StrikeWeapon = StrikeWeapon;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.StrikeGuessedSpace(Owner, GuessedSpace, StrikeWeapon, new StrikeChoice());
        }

        protected override AutomatedAction Copy()
        {
            return new CombatStrikeSpaceStep(Owner, Encounter, GuessedSpace, StrikeWeapon);
        }
    }

    // A Seek over the area the owner chose, queued by the Seek effect.
    public sealed class CombatSeekStep : CombatTurnStep
    {
        private readonly CharacterCapability SeekCapability;
        private readonly int ActionCost;
        private readonly SpellDamageArea ScannedArea;

        public CombatSeekStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability SeekCapability, int ActionCost, SpellDamageArea ScannedArea)
            : base("Seek", Owner, Encounter)
        {
            this.SeekCapability = SeekCapability;
            this.ActionCost = ActionCost;
            this.ScannedArea = ScannedArea;
        }

        protected override bool UseTurnAction()
        {
            return EncounterSeek.Use(Encounter, Owner, SeekCapability, ActionCost, ScannedArea, RandomHelper.Next(20) + 1);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatSeekStep(Owner, Encounter, SeekCapability, ActionCost, ScannedArea);
        }
    }
}
