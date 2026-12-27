using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature picks up the nearest weapon that lies within its reach, if it has a hand for it, without an action.
    public sealed class EncounterWeaponSnatch : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Snatcher;

        public EncounterWeaponSnatch(Skirmish Fight, PlayerCharacter Snatcher)
        {
            this.Fight = Fight;
            this.Snatcher = Snatcher;
        }

        public override void PlayStages()
        {
            IsComplete = true;
            OverworldEncounter Encounter = Snatcher.Combat.CombatEncounter;
            if (Encounter == null || Snatcher.CurrentHP <= 0)
            {
                return;
            }

            EncounterWeaponTarget Nearest = GetNearestWeapon();
            if (Nearest != null && Encounter.PickUpDroppedWeapon(Snatcher, Nearest))
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Snatcher).AddText(" picks up ").AddAction(Nearest.Weapon.Name).AddText("."));
            }
        }

        // Null when none is within reach.
        private EncounterWeaponTarget GetNearestWeapon()
        {
            float NearestDistance = PracticeMath.ToUnits(MeleeReach.GetFeet(Snatcher, null));
            EncounterWeaponTarget Nearest = null;
            foreach (MapInfo DropChunk in ChunkCross.ChunksNear(CombatFrame.FrameOf(Snatcher), Snatcher.Position, NearestDistance))
            {
                foreach (DroppedWeapon Drop in DropChunk.ListDroppedWeapon)
                {
                    float Distance = Vector3.Distance(Snatcher.Position, CombatFrame.PointForCreature(Snatcher, Drop.Position, DropChunk));
                    if (Distance <= NearestDistance && DropChunk.CanPickUpDroppedWeapon(Snatcher, Drop))
                    {
                        NearestDistance = Distance;
                        Nearest = new EncounterWeaponTarget(null, Drop.Weapon, Drop, DropChunk);
                    }
                }
            }

            return Nearest;
        }
    }
}
