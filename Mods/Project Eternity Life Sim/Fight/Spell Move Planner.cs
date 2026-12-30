using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The moves that are part of a spell at one moment, as its cast or the end of a turn, gathered in their order for each creature that makes them.
    /// </summary>
    public sealed class SpellMovePlanner
    {
        private readonly ActiveSpell SourceSpell;
        // The creature the spell is cast at, and its area. Null when it has none.
        private readonly PlayerCharacter Target;
        private readonly SpellDamageArea Area;
        private readonly List<PlayerCharacter> ListAffectedCreature;
        // The moves made earlier in the same cast, whose distance the next ones can finish. Null when there are none.
        private readonly EncounterGrantedMoves EarlierMoves;
        // The move of the creature that triggered the reaction the moves are part of, or that its cast is. Null for the others.
        private readonly CreatureMove FollowedMove;
        private readonly List<GrantedMove> ListMove;

        // Trigger: what triggered the cast of a reaction the moves are part of. Null for the others.
        public SpellMovePlanner(ActiveSpell SourceSpell, PlayerCharacter Target, SpellDamageArea Area, List<PlayerCharacter> ListAffectedCreature, EncounterGrantedMoves EarlierMoves,
            ReactionTrigger Trigger)
        {
            this.SourceSpell = SourceSpell;
            this.Target = Target;
            this.Area = Area;
            this.ListAffectedCreature = ListAffectedCreature;
            this.EarlierMoves = EarlierMoves;
            if (Trigger != null)
            {
                FollowedMove = Trigger.Move;
            }

            ListMove = new List<GrantedMove>();
        }

        // The moves a lasting spell gives as a reaction.
        public SpellMovePlanner(ActiveSpell SourceSpell, ReactionTrigger Trigger)
            : this(SourceSpell, Trigger.TriggeringCreature, null, SourceSpell.ListAffected, null, Trigger)
        {
        }

        public void Add(GrantedMoveRules MoveRules)
        {
            if (MoveRules.Mover == GrantedMoveRules.Movers.SpellUser)
            {
                AddFor(SourceSpell.SpellUser, MoveRules);
                return;
            }

            List<PlayerCharacter> ListMover = ListAffectedCreature;
            if (MoveRules.Mover == GrantedMoveRules.Movers.Images)
            {
                ListMover = SpellImages.GetImagesOf(SourceSpell.SpellUser);
            }

            foreach (PlayerCharacter MovedCreature in ListMover)
            {
                if (MoveRules.FoeWithinFeet == 0 || !IsFoe(MovedCreature))
                {
                    AddFor(MovedCreature, MoveRules);
                }
            }
        }

        private bool IsFoe(PlayerCharacter MovedCreature)
        {
            return SourceSpell.SpellUser.Combat.CombatEncounter.Fight.Relations.IsHostile(SourceSpell.SpellUser, MovedCreature);
        }

        private void AddFor(PlayerCharacter Mover, GrantedMoveRules MoveRules)
        {
            GrantedMove AddedMove = new GrantedMove(Mover, SourceSpell, Target, Area, GetPreviousMoveOf(Mover), FollowedMove, MoveRules);
            if (MoveRules.CarriesCaughtCreatures)
            {
                foreach (PlayerCharacter CaughtCreature in ListAffectedCreature)
                {
                    if (CaughtCreature != Mover && SourceSpell.HasSaveResult(CaughtCreature, "Failure"))
                    {
                        AddedMove.ListCarriedCreature.Add(CaughtCreature);
                    }
                }
            }

            ListMove.Add(AddedMove);
        }

        private GrantedMove GetPreviousMoveOf(PlayerCharacter Mover)
        {
            for (int M = ListMove.Count - 1; M >= 0; M--)
            {
                if (ListMove[M].Mover == Mover)
                {
                    return ListMove[M];
                }
            }

            if (EarlierMoves == null)
            {
                return null;
            }

            return EarlierMoves.GetLastMoveOf(Mover);
        }

        public EncounterGrantedMoves CreateSequence()
        {
            return new EncounterGrantedMoves(SourceSpell.SpellUser.Combat.CombatEncounter, ListMove);
        }
    }
}
