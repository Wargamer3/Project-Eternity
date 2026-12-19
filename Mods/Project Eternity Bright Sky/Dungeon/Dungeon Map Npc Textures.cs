using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A map character's texture animations (SetNPC's BtNPCTexAnimeData, DrawNPCDraw's TextureAnime(64 + number)), such as the cave
    /// waterfall's water scrolling down d01b20: one animation for the character's model, which every place it stands shares, as the game
    /// shares its texture block. DrawNPCDraw steps it once for each place it draws, so it runs faster the more places show it.
    /// </summary>
    public class DungeonMapNpcTextures
    {
        public readonly CharacterModel Model;
        public readonly DungeonMonsterTextures Textures;
        private readonly MonsterTextureAnimator Animator;
        private readonly List<MonsterTextureStroke> ListStroke;

        public DungeonMapNpcTextures(CharacterModel Model, DungeonMonsterTextures Textures, List<MonsterTextureGroup> ListGroup)
        {
            this.Model = Model;
            this.Textures = Textures;
            Animator = new MonsterTextureAnimator(ListGroup);
            ListStroke = new List<MonsterTextureStroke>();
        }

        /// <summary>
        /// One frame: a step for each place drawn, then the pictures as the last step left them. Nothing happens when no place is drawn.
        /// </summary>
        public void Step(int DrawnCount)
        {
            if (DrawnCount <= 0)
            {
                return;
            }

            for (int S = 0; S < DrawnCount; ++S)
            {
                Animator.Step(ListStroke);
            }

            Textures.Paint(ListStroke);
        }

        public void Dispose()
        {
            Textures.Dispose();
        }
    }
}
