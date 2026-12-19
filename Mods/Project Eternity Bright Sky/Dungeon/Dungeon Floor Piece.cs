using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One piece of Dran's floor, an entry of the game's CDranMapField: a model placed at the world's origin whose collision carries
    /// characters until a shot strikes it. Struck, it plays its fall once and disappears.
    /// </summary>
    public class DungeonFloorPiece
    {
        /// <summary>
        /// The KEY line of every piece's info.cfg (mot01.chr to mot12.chr in d01boss.mpd): frames 1 to 60 at 0.6 a tick.
        /// CDranMapField::Step ends the fall once the frame reaches 59.
        /// </summary>
        private const int FallMotion = 0;
        private const int FallStartFrame = 1;
        private const int FallEndFrame = 60;
        private const float FallSpeed = 0.6f;
        private const float FallLastFrame = 59f;

        public readonly int PieceNumber;
        public readonly CharacterModel Model;

        private readonly MonsterMotion FallKeys;
        private float MotionFrame;

        public DungeonFloorPiece(int PieceNumber, CharacterModel Model)
        {
            this.PieceNumber = PieceNumber;
            this.Model = Model;
            FallKeys = new MonsterMotion(FallStartFrame, FallEndFrame, FallSpeed);
            MotionFrame = FallStartFrame;
        }

        /// <summary>
        /// CDranMapField::Step: a struck piece starts falling, and a falling piece plays its motion until its last frame, then is gone.
        /// </summary>
        public void Update(DungeonCollision Collision)
        {
            int State = Collision.GetPieceState(PieceNumber);

            if (State == DungeonCollision.PieceStruck)
            {
                State = DungeonCollision.PieceFalling;
                Collision.SetPieceState(PieceNumber, State);
            }

            if (State == DungeonCollision.PieceFalling)
            {
                MotionFrame += FallSpeed;
                if (!(MotionFrame < FallLastFrame))
                {
                    Collision.SetPieceState(PieceNumber, DungeonCollision.PieceGone);
                }
            }
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonCollision Collision)
        {
            if (Model == null || Collision.GetPieceState(PieceNumber) == DungeonCollision.PieceGone)
            {
                return;
            }

            Model.Pose(FallMotion, FallKeys.GetSeconds(MotionFrame), false);
            Model.Draw(g, gameTime, ModelEffect, View, Projection, Matrix.Identity, 1f);
        }
    }
}
