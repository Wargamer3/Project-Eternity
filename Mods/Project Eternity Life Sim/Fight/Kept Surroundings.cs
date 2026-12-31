using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What stands around the combatants, kept while the AI of one of them decides: nothing moves in between, or hardly when it thinks for a few frames (ActionThought), and it asks the
    // same several times. The rules of the fight never read what was kept.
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

        public void StartKeeping(bool GoesOn)
        {
            if (!GoesOn)
            {
                Forget();
            }

            IsKeeping = true;
        }

        public void StopKeeping()
        {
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
            if (!IsKeeping)
            {
                return WallContact.IsBesideWall(Fight, Creature, TakenCover.WallFeet);
            }

            bool HasContact;
            if (!DicWallContactByCreature.TryGetValue(Creature, out HasContact))
            {
                HasContact = WallContact.IsBesideWall(Fight, Creature, TakenCover.WallFeet);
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
