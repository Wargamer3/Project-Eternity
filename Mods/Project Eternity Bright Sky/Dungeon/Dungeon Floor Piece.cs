using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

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
        public const int FallMotion = 0;
        private const int FallStartFrame = 1;
        private const int FallEndFrame = 60;
        private const float FallSpeed = 0.6f;
        private const float FallLastFrame = 59f;

        public readonly int PieceNumber;

        /// <summary>
        /// The piece until it falls, drawn as the map is: it does not move.
        /// </summary>
        private readonly PlacedPartModel StandingModel;
        private readonly PlacedPartModel FallingModel;

        private readonly MonsterMotion FallKeys;
        private float MotionFrame;

        public DungeonFloorPiece(int PieceNumber, PlacedPartModel StandingModel, PlacedPartModel FallingModel)
        {
            this.PieceNumber = PieceNumber;
            this.StandingModel = StandingModel;
            this.FallingModel = FallingModel;
            FallKeys = new MonsterMotion(FallStartFrame, FallEndFrame, FallSpeed);
            MotionFrame = FallStartFrame;
            if (FallingModel == null)
            {
                return;
            }

            FallingModel.IsMoving = true;
            FallingModel.Model.IsLooping = false;
            FallingModel.Model.IsPaused = true;

            // The export blends its materials for the fade that ends the fall; until then they hide what is behind them.
            FallingModel.DicMaterialSample = new Dictionary<int, ModelMaterialSample>();
            for (int M = 0; M < FallingModel.Model.Definition.Materials.Count; ++M)
            {
                FallingModel.DicMaterialSample.Add(M, new ModelMaterialSample(null, Vector2.Zero, 1f, false, true));
            }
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

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonCollision Collision,
            DungeonLighting Lighting)
        {
            int State = Collision.GetPieceState(PieceNumber);
            if (StandingModel == null || State == DungeonCollision.PieceGone)
            {
                return;
            }

            if (State != DungeonCollision.PieceFalling)
            {
                StandingModel.SetLighting(Lighting, Lighting.Ambient);
                StandingModel.Draw(g, gameTime, ModelEffect, View, Projection);
                return;
            }

            FallingModel.Model.PlayAnimation(FallMotion);
            FallingModel.Model.SetAnimationSeconds(FallKeys.GetSeconds(MotionFrame));
            FallingModel.SetLighting(Lighting, Lighting.Ambient);
            FallingModel.Draw(g, gameTime, ModelEffect, View, Projection);
        }
    }
}
