using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Strike whose cost is paid, at a space its attacker guessed for a creature it can't detect and where there is none: at a square of a spell damage clears, as a web, or a miss.
    public sealed class EncounterEmptySpaceStrike : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Attacker;
        // In the frame of the attacker's chunk.
        private readonly Vector3 Point;
        // Null when nothing is there.
        private readonly SpellZoneSquareTarget Square;
        private readonly Weapon Attack;
        private readonly StrikeChoice Choice;
        private readonly int Natural;

        public EncounterEmptySpaceStrike(OverworldEncounter Encounter, PlayerCharacter Attacker, Vector3 Point, SpellZoneSquareTarget Square, Weapon Attack, StrikeChoice Choice, int Natural)
        {
            this.Encounter = Encounter;
            this.Attacker = Attacker;
            this.Point = Point;
            this.Square = Square;
            this.Attack = Attack;
            this.Choice = Choice;
            this.Natural = Natural;
        }

        public override void PlayStages()
        {
            bool HitsSquare = false;
            if (Square != null)
            {
                HitsSquare = SquareAttack.StrikeSquare(Encounter.Fight, Attacker, Square, Attack, Choice, Vector3.Distance(Attacker.Position, Point), Natural);
            }
            else
            {
                Encounter.Fight.Strikes.MissGuessedSpace(Attacker, Attack, Choice);
            }

            if (WeaponThrow.IsThrow(Attacker, Attack, Choice))
            {
                Encounter.ThrowAtPoint(Attacker, Attack, Point, CombatFrame.FrameOf(Attacker), HitsSquare);
            }
            else
            {
                OverworldEncounter.FacePoint(Attacker, Point);
                Attacker.Animation.PlayWeaponSwingAtSpace(Attack);
            }

            IsComplete = true;
        }
    }
}
