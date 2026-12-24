using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What the AI expects from a spell whose user moves before what the spell does: the foe the moves bring it beside, for the Strikes that follow them, and the space it
    /// comes out at, for an area around it. GrantedMoveAI then goes there.
    /// </summary>
    public static class SpellApproachAI
    {
        /// <summary>
        /// The foe the moves of the spell bring its user beside: the one the spell is cast at, or the one its user fights. Null when they don't bring it that far.
        /// </summary>
        public static PlayerCharacter GetApproachedFoeAI(PlayerCharacter SpellUser, PlayerCharacter AimTarget, LifeSimSpellCastContext SpellCastContext)
        {
            PlayerCharacter Foe = GetFoeAI(SpellUser, AimTarget, SpellCastContext);
            Vector3 Arrival;
            if (Foe == null || !GetArrivalAI(SpellUser, Foe, SpellCastContext, out Arrival))
            {
                return null;
            }

            return Foe;
        }

        // True for a spell with an area around its user, who moves before the spell acts.
        public static bool LandsWithArea(LifeSimSpellCastContext SpellCastContext)
        {
            return SpellCastContext.Area == Spell.Areas.Emanation && !SpellCastContext.AreaAroundTarget && SpellMoveAI.GetAIApproachUnits(SpellCastContext) > 0f;
        }

        /// <summary>
        /// The creatures the area of the spell reaches where its user comes out beside its foe. Empty when its moves don't bring it that far.
        /// </summary>
        public static List<PlayerCharacter> GetLandingTargetsAI(CastableSpell SpellToCast, Skirmish Fight, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            PlayerCharacter Foe = GetFoeAI(SpellToCast.SpellUser, ListTarget[0], SpellCastContext);
            Vector3 Arrival;
            if (Foe == null || !GetArrivalAI(SpellToCast.SpellUser, Foe, SpellCastContext, out Arrival))
            {
                return new List<PlayerCharacter>();
            }

            return SpellToCast.CreateAimedAt(Arrival).GetAffectedCreatures(Fight, ListTarget, SpellCastContext);
        }

        private static PlayerCharacter GetFoeAI(PlayerCharacter SpellUser, PlayerCharacter AimTarget, LifeSimSpellCastContext SpellCastContext)
        {
            if (AimTarget != null && SpellUser.Combat.CombatEncounter.Fight.Relations.IsHostile(SpellUser, AimTarget))
            {
                return AimTarget;
            }

            PlayerCharacter LeftCreature = null;
            foreach (GrantedMoveRules MadeMove in SpellCastContext.ListGrantedMove)
            {
                if (MadeMove.LeftCreature != null)
                {
                    LeftCreature = MadeMove.LeftCreature;
                }
            }

            return ApproachAI.GetTargetBesides(SpellUser, LeftCreature);
        }

        // The nearest free space beside the foe, when the moves reach it.
        private static bool GetArrivalAI(PlayerCharacter SpellUser, PlayerCharacter Foe, LifeSimSpellCastContext SpellCastContext, out Vector3 Arrival)
        {
            Arrival = SpellUser.Position;
            float ApproachUnits = SpellMoveAI.GetAIApproachUnits(SpellCastContext);
            if (ApproachUnits <= 0f)
            {
                return false;
            }

            List<Vector3> ListSpace = GrantedMoveAI.GetSpacesBeside(SpellUser.Combat.CombatEncounter.Fight, SpellUser, Foe);
            if (ListSpace.Count == 0)
            {
                return false;
            }

            Arrival = ListSpace[0];
            return Vector3.Distance(SpellUser.Position, Arrival) <= ApproachUnits;
        }
    }
}
