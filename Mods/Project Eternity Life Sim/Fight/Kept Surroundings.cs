using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What stands around the combatants, kept while the AI of one of them decides: nothing moves in between, and it asks the same several times.
    public sealed class KeptSurroundings
    {
        private readonly Skirmish Fight;
        private readonly Dictionary<PlayerCharacter, bool> DicWallContactByCreature;
        private readonly Dictionary<PlayerCharacter, Dictionary<PlayerCharacter, RangedCover>> DicCoverByTargetByAttacker;
        private bool IsKeeping;

        public KeptSurroundings(Skirmish Fight)
        {
            this.Fight = Fight;
            DicWallContactByCreature = new Dictionary<PlayerCharacter, bool>();
            DicCoverByTargetByAttacker = new Dictionary<PlayerCharacter, Dictionary<PlayerCharacter, RangedCover>>();
        }

        public void StartKeeping()
        {
            Forget();
            IsKeeping = true;
        }

        public void StopKeeping()
        {
            Forget();
            IsKeeping = false;
        }

        private void Forget()
        {
            DicWallContactByCreature.Clear();
            DicCoverByTargetByAttacker.Clear();
        }

        // Whether the creature stands close enough to a wall to take cover against it.
        public bool IsBesideWall(PlayerCharacter Creature)
        {
            bool HasContact;
            if (DicWallContactByCreature.TryGetValue(Creature, out HasContact))
            {
                return HasContact;
            }

            HasContact = WallContact.IsBesideWall(Fight, Creature, TakenCover.WallFeet);
            if (IsKeeping)
            {
                DicWallContactByCreature.Add(Creature, HasContact);
            }

            return HasContact;
        }

        // The cover of the target against a ranged attack from where the attacker stands.
        public RangedCover GetRangedCover(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            if (!IsKeeping)
            {
                return MeasureCover(Attacker, Target);
            }

            Dictionary<PlayerCharacter, RangedCover> DicCoverByTarget;
            if (!DicCoverByTargetByAttacker.TryGetValue(Attacker, out DicCoverByTarget))
            {
                DicCoverByTarget = new Dictionary<PlayerCharacter, RangedCover>();
                DicCoverByTargetByAttacker.Add(Attacker, DicCoverByTarget);
            }

            RangedCover Cover;
            if (!DicCoverByTarget.TryGetValue(Target, out Cover))
            {
                Cover = MeasureCover(Attacker, Target);
                DicCoverByTarget.Add(Target, Cover);
            }

            return Cover;
        }

        private static RangedCover MeasureCover(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            return RangedCover.Measure(Attacker, Target, Attacker.Position, CombatFrame.FrameOf(Attacker), Attacker, null);
        }
    }
}
