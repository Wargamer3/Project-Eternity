using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the characters a player takes through a dungeon.
    public sealed class DungeonMember
    {
        public readonly PlayerCharacter Body;
        // Where in the world it stood before the dungeon, its height last.
        public readonly Vector3 ReturnPoint;
        // The captive it was before the group freed it, or null. It goes home when the group leaves the dungeon.
        public readonly DungeonSpawn FreedCaptive;
        // Where in the world it goes to stay behind the leader, its height last, when it is too far from there.
        public Vector3 StandPoint;
        public bool HasStandPoint;

        public DungeonMember(PlayerCharacter Body, Vector3 ReturnPoint, DungeonSpawn FreedCaptive)
        {
            this.Body = Body;
            this.ReturnPoint = ReturnPoint;
            this.FreedCaptive = FreedCaptive;
        }
    }
}
