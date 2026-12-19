using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One body in an arena fight and the weapon it swings. Its team is its combat faction.
    public sealed class ArenaFighter
    {
        public readonly PlayerCharacter Character;
        public readonly string Team;
        public ArenaWeapon Weapon;
        // Counts down from the death to the return in the base.
        public double RespawnRemaining;
        public bool AwaitingRespawn;
        // False for a creature guarding an outpost: it does not come back.
        public bool Respawns;
        public bool CarriesEgg;
        // True for guardians and bots: the body swings by itself at the nearest enemy its weapon reaches.
        public bool SwingsOnItsOwn;
        // The active abilities of the body's class, in key order.
        public readonly List<ArenaAbility> ListAbility;
        // Given by the auras of nearby allies until the next aura pulse.
        public int AuraDamageBonus;
        public int AuraDamageReduction;
        // Whether a radar of the other team sees the body, until the next update.
        public bool SeenByEnemyRadar;
        // The deployable the body puts down next, an index in the session's list of deployables.
        public int SelectedDeployable;

        public ArenaFighter(PlayerCharacter Character, string Team, ArenaWeapon Weapon)
        {
            ListAbility = new List<ArenaAbility>();
            AuraDamageBonus = 0;
            AuraDamageReduction = 0;
            SeenByEnemyRadar = false;
            SelectedDeployable = 0;
            this.Character = Character;
            this.Team = Team;
            this.Weapon = Weapon;
            RespawnRemaining = 0d;
            AwaitingRespawn = false;
            Respawns = true;
            CarriesEgg = false;
            SwingsOnItsOwn = false;
        }

        public bool IsDead()
        {
            return Character.Combat.Dead;
        }

        // Whether the body stands in the area, on one of its floors.
        public bool IsInside(WorldArea Area)
        {
            Vector3 WorldPosition = ArenaGround.GetWorldPosition(Character);
            return Area.Contains(new Vector2(WorldPosition.X, WorldPosition.Y), ActionPanelLifeCursor.FloorUnder(Character.SharedMapContex.CurrentMapInfo, Character.Position));
        }
    }
}
