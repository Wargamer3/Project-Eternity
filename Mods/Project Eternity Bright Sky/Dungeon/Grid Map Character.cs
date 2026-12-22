using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A piece of a finished map with motions of its own (TYPE 3), such as the train's engine, whose wheels turn: it stands where its piece does.
    /// </summary>
    public class GridMapCharacter
    {
        public readonly GridRoomPiece RoomPiece;
        private readonly CharacterModel Model;
        private readonly ActionMotion Motion;

        public GridMapCharacter(GridRoomPiece RoomPiece, CharacterModel Model, StoryEventPack Pack)
        {
            this.RoomPiece = RoomPiece;
            this.Model = Model;
            Motion = new ActionMotion(Pack.ListMotion, Pack.ListMotionName);
            if (Pack.ListMotionName.Count > 0)
            {
                Motion.SetMotion(Pack.ListMotionName[0], 0);
            }
        }

        /// <summary>
        /// _SET_MPCHARA_MOTION.
        /// </summary>
        public void SetMotion(string MotionName)
        {
            Motion.SetMotion(MotionName, 0);
        }

        public void Step()
        {
            Motion.NormalDrive();
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            if (!RoomPiece.IsDrawn)
            {
                return;
            }

            Matrix World = RoomPiece.GetWorld();
            Motion.Pose(Model);
            Model.SetLighting(Lighting, Lighting.Ambient, World);
            Model.SetColor(new Vector3(CharacterModel.FullIntensity));
            Model.Draw(g, gameTime, ModelEffect, View, Projection, World, 1f);
        }
    }
}
