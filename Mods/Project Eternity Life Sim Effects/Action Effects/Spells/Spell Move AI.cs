using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What the AI expects from the moves that are part of a spell: how far they bring its user, for a spell cast in place of a Stride, and what the spell does to the enemy
    /// its user goes through. The moves themselves go where its Stride would (GrantedMoveAI).
    /// </summary>
    public static class SpellMoveAI
    {
        // True when the moves are what the spell is cast for, and the preview says what they are worth.
        public static bool PreviewMovesAI(LifeSimCharacterParams Params, PlayerCharacter AimTarget, LifeSimSpellCastContext SpellCastContext)
        {
            PlayerCharacter SpellUser = Params.Owner;
            foreach (GrantedMoveRules CrossingMoveRules in SpellCastContext.ListGrantedMove)
            {
                if (CrossingMoveRules.Crossing == GrantedMoveRules.Crossings.OneEnemy && CrossingMoveRules.ComesBeforeEffects)
                {
                    PreviewCrossingAI(Params, SpellUser, AimTarget, SpellCastContext, CrossingMoveRules);
                    return true;
                }
            }

            if (SpellCastContext.ListGrantedMove.Count == 0 || DoesMore(SpellCastContext))
            {
                return false;
            }

            foreach (GrantedMoveRules WeighedMoveRules in SpellCastContext.ListGrantedMove)
            {
                Params.AIActionPreview.ExpectedMoveUnits += GetAIMoveUnits(SpellUser, SpellCastContext.LastingSpell, WeighedMoveRules);
            }

            return true;
        }

        /// <summary>
        /// How far the moves of the prepared spell that come before what it does take its user. 0 for a spell without any.
        /// </summary>
        public static float GetAIApproachUnits(LifeSimSpellCastContext SpellCastContext)
        {
            float ApproachUnits = 0f;
            foreach (GrantedMoveRules ApproachMoveRules in SpellCastContext.ListGrantedMove)
            {
                if (ApproachMoveRules.ComesBeforeEffects)
                {
                    ApproachUnits += GetAIMoveUnits(SpellCastContext.LastingSpell.SpellUser, SpellCastContext.LastingSpell, ApproachMoveRules);
                }
            }

            return ApproachUnits;
        }

        // True for a spell cast for something else than its moves, which its other estimates weigh.
        private static bool DoesMore(LifeSimSpellCastContext SpellCastContext)
        {
            // A condition that harms no one, as one that only remembers the cast, doesn't count.
            foreach (RollCondition GivenCondition in SpellCastContext.ListCondition)
            {
                if (BattleCondition.Harms(GivenCondition))
                {
                    return true;
                }
            }

            return SpellCastContext.Defense != Spell.Defenses.None || SpellCastContext.Area != Spell.Areas.None || SpellCastContext.ListDamage.Count > 0
                || SpellCastContext.ListHealing.Count > 0 || SpellCastContext.ListStrike.Count > 0;
        }

        // The spell acts on the enemy the AI goes through, when the move goes far enough to come out behind it.
        private static void PreviewCrossingAI(LifeSimCharacterParams Params, PlayerCharacter SpellUser, PlayerCharacter AimTarget, LifeSimSpellCastContext SpellCastContext,
            GrantedMoveRules MoveRules)
        {
            if (AimTarget == null || AimTarget != ApproachAI.GetTarget(SpellUser))
            {
                return;
            }

            Vector3 PointBeyond = GrantedMoveAI.GetPointBeyond(SpellUser, AimTarget);
            if (Vector3.Distance(SpellUser.Position, PointBeyond) <= GetAIMoveUnits(SpellUser, SpellCastContext.LastingSpell, MoveRules))
            {
                Params.AIActionPreview.ExpectedHostileTargetCount = 1;
                Params.AIActionPreview.ExpectedDamage = CastableSpell.GetAverageDamage(SpellCastContext);
            }
        }

        // How far one move goes, at the Speed the spell gives. 0 for a move whose space is drawn at random or kept, or isn't chosen, and for one the spell gives to others.
        private static float GetAIMoveUnits(PlayerCharacter SpellUser, ActiveSpell PreviewSpell, GrantedMoveRules MoveRules)
        {
            if (MoveRules.PickedDestinations > 0 || MoveRules.Mover != GrantedMoveRules.Movers.SpellUser || GrantedMoveDestination.IsSet(MoveRules))
            {
                return 0f;
            }

            if (MoveRules.Ending == GrantedMoveRules.Endings.Downhill && !IsTargetDownhillAI(SpellUser))
            {
                return 0f;
            }

            if (MoveRules.Allows(GrantedMoveRules.Moves.Stride) || MoveRules.Allows(GrantedMoveRules.Moves.Travel))
            {
                return MoveRules.GetDistanceUnits(PracticeMath.LandSpeedFeet(SpellUser) + GetAddedSpeedFeet(SpellUser, PreviewSpell));
            }

            if (MoveRules.Allows(GrantedMoveRules.Moves.Leap))
            {
                return PracticeMath.ToUnits(MoveRules.Leap.GetOutcome(SpellUser, false, 0f, 0).HorizontalFeet);
            }

            if (MoveRules.Allows(GrantedMoveRules.Moves.Teleport) || MoveRules.Allows(GrantedMoveRules.Moves.Carry))
            {
                return MoveRules.GetDistanceUnits(PracticeMath.LandSpeedFeet(SpellUser));
            }

            if (MoveRules.AllowedMoves == GrantedMoveRules.Moves.Fly)
            {
                int FlySpeedFeet = OverworldEncounter.GetFlySpeedFeet(SpellUser);
                if (FlySpeedFeet == 0 && MoveRules.GivesFlight)
                {
                    FlySpeedFeet = PracticeMath.LandSpeedFeet(SpellUser);
                }

                return MoveRules.GetDistanceUnits(FlySpeedFeet);
            }

            return 0f;
        }

        // True when the ground goes down all the way to where the AI fights its target from, as a roll needs. On any other ground, a roll goes nowhere.
        private static bool IsTargetDownhillAI(PlayerCharacter SpellUser)
        {
            PlayerCharacter Target = ApproachAI.GetTarget(SpellUser);
            return Target != null && SlopingGround.GoesDownTo(SpellUser, ApproachAI.GetDestination(SpellUser, Target));
        }

        // The status bonus to Speed the spell gives, past the one its user has.
        private static int GetAddedSpeedFeet(PlayerCharacter SpellUser, ActiveSpell PreviewSpell)
        {
            int KnownBonus = SpellUser.ActiveSpells.GetStatusSpeedBonusFeet();
            int BestBonus = KnownBonus;
            foreach (ActiveSpellModifier SpeedModifier in PreviewSpell.ListModifier)
            {
                if (SpeedModifier.Kind == "Status" && BattleCondition.Listed(SpeedModifier.Rolls, "Speed"))
                {
                    BestBonus = Math.Max(BestBonus, SpeedModifier.Value);
                }
            }

            return BestBonus - KnownBonus;
        }
    }
}
