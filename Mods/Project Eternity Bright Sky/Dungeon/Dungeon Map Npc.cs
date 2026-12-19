using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A map character where the floor draws it (ReservNPC_Draw): in every cell of its part on a random floor, in its part on a fixed map. The
    /// screen gives it its character; scripts show it (_SET_NPC_ON_OFF), switch its frame off (_SET_OBJHDL_DRAW_FLAG on a _GET_NPC_OBJHDL
    /// handle) and play its motions (_SET_MOTION_OBJHDL).
    /// </summary>
    public class DungeonMapNpc
    {
        public readonly DungeonPartNpc Npc;
        public readonly Vector3 Position;
        public readonly float Turn;
        public DungeonEventCharacter Character;
        public bool IsVisible;

        /// <summary>
        /// The screen has looked for its character (which may be missing).
        /// </summary>
        public bool IsLoaded;

        /// <summary>
        /// Its character's texture animations, shared with every place it stands; null without any.
        /// </summary>
        public DungeonMapNpcTextures Textures;

        public DungeonMapNpc(DungeonPartNpc Npc, Vector3 Position, float Turn)
        {
            this.Npc = Npc;
            this.Position = Position;
            this.Turn = Turn;
            Character = null;
            IsVisible = Npc.IsVisible;
            IsLoaded = false;
            Textures = null;
        }
    }
}
