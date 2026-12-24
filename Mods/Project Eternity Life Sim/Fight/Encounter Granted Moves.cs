using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The moves made without their cost while something else waits for them, as those that are part of a spell being cast: offered through the encounter, which plays them
    /// one after the other, frame by frame. Complete once each creature has made its moves or won't.
    /// </summary>
    public sealed class EncounterGrantedMoves : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly List<GrantedMove> ListMove;
        private bool Offered;

        public EncounterGrantedMoves(OverworldEncounter Encounter, List<GrantedMove> ListMove)
        {
            this.Encounter = Encounter;
            this.ListMove = ListMove;
        }

        public override void PlayStages()
        {
            if (!Offered)
            {
                Offered = true;
                foreach (GrantedMove OfferedMove in ListMove)
                {
                    Encounter.GrantedMoves.Offer(OfferedMove);
                }
            }

            foreach (GrantedMove OfferedMove in ListMove)
            {
                if (!OfferedMove.Completed)
                {
                    return;
                }
            }

            IsComplete = true;
        }

        // True when a move the spell needs wasn't made, or didn't end where it had to.
        public bool HasMissedMove()
        {
            foreach (GrantedMove OfferedMove in ListMove)
            {
                if (OfferedMove.IsMissed)
                {
                    return true;
                }
            }

            return false;
        }

        // The lasting spell of the moves ends once one it needs is missed.
        public void EndSpellWithoutNeededMove(ActiveSpell MovingSpell)
        {
            if (HasMissedMove() && MovingSpell.SpellUser.ActiveSpells.IsLasting(MovingSpell))
            {
                MovingSpell.SpellUser.ActiveSpells.EndSpell(MovingSpell);
            }
        }

        // The last of the moves the creature had to make. Null when it had none.
        public GrantedMove GetLastMoveOf(PlayerCharacter Mover)
        {
            GrantedMove LastMove = null;
            foreach (GrantedMove OfferedMove in ListMove)
            {
                if (OfferedMove.Mover == Mover)
                {
                    LastMove = OfferedMove;
                }
            }

            return LastMove;
        }

        // Where the moves the area of the spell is around ended, in the frame of the spell user's chunk.
        public List<Vector3> GetAreaPoints(PlayerCharacter SpellUser)
        {
            List<Vector3> ListAreaPoint = new List<Vector3>();
            foreach (GrantedMove OfferedMove in ListMove)
            {
                if (OfferedMove.Rules.CentersArea)
                {
                    ListAreaPoint.Add(OfferedMove.EndPoint.GetPointFor(SpellUser));
                }
            }

            return ListAreaPoint;
        }

        // What gave the moves is over: those that only flew for them fall.
        public void EndFlights()
        {
            foreach (GrantedMove OfferedMove in ListMove)
            {
                GrantedFlight.End(OfferedMove);
            }
        }

        // True when one of the moves is made to pass through a creature.
        public bool CrossesCreature()
        {
            foreach (GrantedMove OfferedMove in ListMove)
            {
                if (OfferedMove.Rules.Crossing == GrantedMoveRules.Crossings.OneEnemy)
                {
                    return true;
                }
            }

            return false;
        }

        // The first creature whose space one of the moves passed through. Null when they passed through none.
        public PlayerCharacter GetCrossedCreature()
        {
            foreach (GrantedMove OfferedMove in ListMove)
            {
                if (OfferedMove.GetCrossedCreature() != null)
                {
                    return OfferedMove.GetCrossedCreature();
                }
            }

            return null;
        }
    }
}
