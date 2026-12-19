using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Atla balls of a floor. A random floor puts its Atla (BtAtraFloorCyoice) after its boxes, each where a box could stand and 20 from
    /// any box and any other Atla (buildEventData); the event script puts one with _SET_ATRA (SetAtraBoll). Each has an event of radius 13
    /// and blocks with atrcol.mds (CreateCollision). DrawAtraBoll draws atr.mds at each one within 160 times the map's draw distance scale
    /// (4) of Toan, raised by the sine of its phase, which gains 0.1 each time it is drawn and starts again past 360.
    /// </summary>
    public class DungeonAtlaBalls
    {
        public const string BallModelPath = "dun/etc/atr";
        public const string CollisionMeshPath = "dun/etc/atrcol.mds";
        /// <summary>
        /// GetActiveIvent opens the event within 13 of the ball, whose collision CheckWidth keeps Toan 5 from.
        /// </summary>
        public const float EventRadius = 13f;
        public const float Spacing = 20f;

        /// <summary>
        /// DrawMiniMap shows the first eight Atla only.
        /// </summary>
        public const int MiniMapCount = 8;

        /// <summary>
        /// The game draws a place until one fits; a floor with none gives up after this many.
        /// </summary>
        private const int MaximumDrawCount = 1000;

        private const float DrawDistance = 640f;
        private const float PhaseStep = 0.1f;
        private const float PhaseEnd = 360f;

        /// <summary>
        /// atra[16] of CDungeonMap.
        /// </summary>
        private const int MaximumCount = 16;

        public readonly List<DungeonAtlaBall> ListBall;

        private DungeonCollision FloorCollision;
        private string LoadedCollisionMeshPath;

        public DungeonAtlaBalls()
        {
            ListBall = new List<DungeonAtlaBall>();
        }

        /// <summary>
        /// The floor's collision the balls block in, and the path of atrcol.mds, or a missing file's name.
        /// </summary>
        public List<string> Load(DungeonCollision FloorCollision)
        {
            List<string> ListMissingFile = new List<string>();
            this.FloorCollision = FloorCollision;
            LoadedCollisionMeshPath = BrightSkyContent.DataPath + CollisionMeshPath;
            if (!File.Exists(LoadedCollisionMeshPath))
            {
                ListMissingFile.Add(LoadedCollisionMeshPath);
                LoadedCollisionMeshPath = null;
            }

            return ListMissingFile;
        }

        public void Clear()
        {
            ListBall.Clear();
            FloorCollision = null;
        }

        /// <summary>
        /// buildEventData's Atla: each line the record chooses for the floor lies at a place drawn where a box could stand until it is 20 from
        /// every box and trap circle (ListObjectPosition) and every Atla.
        /// </summary>
        public void Place(DungeonFloor Floor, List<Vector3> ListObjectPosition, List<int> ListAtlaNumber, Random PlacementRandom)
        {
            if (Floor.ListPutRect.Count == 0)
            {
                return;
            }

            foreach (int AtlaNumber in ListAtlaNumber)
            {
                for (int D = 0; D < MaximumDrawCount; ++D)
                {
                    Vector3 BallPosition = Floor.GetPutPosition(PlacementRandom);
                    if (!DungeonFloor.IsNearBox(ListObjectPosition, BallPosition) && !IsNearBall(BallPosition))
                    {
                        Add(BallPosition, AtlaNumber);
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// SetAtraBoll: a ball holding the line at the place. False when every slot is taken.
        /// </summary>
        public bool Add(Vector3 Position, int AtlaNumber)
        {
            if (ListBall.Count >= MaximumCount)
            {
                return false;
            }

            DungeonAtlaBall NewBall = new DungeonAtlaBall(Position, AtlaNumber);
            ListBall.Add(NewBall);
            if (FloorCollision != null && LoadedCollisionMeshPath != null)
            {
                NewBall.ListCollisionTriangle.AddRange(FloorCollision.AddRemovableMesh(LoadedCollisionMeshPath, Matrix.CreateTranslation(Position)));
            }

            return true;
        }

        /// <summary>
        /// CheckAtra: whether a place is nearer than 20 to a ball still there.
        /// </summary>
        public bool IsNearBall(Vector3 Position)
        {
            foreach (DungeonAtlaBall ActiveBall in ListBall)
            {
                if (ActiveBall.IsUsed && Vector3.Distance(ActiveBall.Position, Position) < Spacing)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The places of the balls still there, for what is put after them (the monsters).
        /// </summary>
        public void AddPositions(List<Vector3> ListPosition)
        {
            foreach (DungeonAtlaBall ActiveBall in ListBall)
            {
                if (ActiveBall.IsUsed)
                {
                    ListPosition.Add(ActiveBall.Position);
                }
            }
        }

        /// <summary>
        /// The ball whose event Toan stands in (EventRadius), or null.
        /// </summary>
        public DungeonAtlaBall GetActiveBall(Vector3 PlayerPosition)
        {
            foreach (DungeonAtlaBall ActiveBall in ListBall)
            {
                if (ActiveBall.IsUsed && Vector3.Distance(ActiveBall.Position, PlayerPosition) <= EventRadius)
                {
                    return ActiveBall;
                }
            }

            return null;
        }

        /// <summary>
        /// A taken ball is no longer drawn, in the way or on the map, and its event goes.
        /// </summary>
        public void Remove(DungeonAtlaBall RemovedBall)
        {
            RemovedBall.IsUsed = false;
            if (FloorCollision != null)
            {
                FloorCollision.RemoveTriangles(RemovedBall.ListCollisionTriangle);
            }

            RemovedBall.ListCollisionTriangle.Clear();
        }

        /// <summary>
        /// DrawAtraBoll: each ball still there near Toan, raised by the sine of its phase, which steps as it is drawn.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, CharacterModel BallModel,
            DungeonLighting Lighting, Vector3 PlayerPosition)
        {
            if (BallModel == null)
            {
                return;
            }

            foreach (DungeonAtlaBall ActiveBall in ListBall)
            {
                if (!ActiveBall.IsUsed || Vector3.Distance(ActiveBall.Position, PlayerPosition) > DrawDistance)
                {
                    continue;
                }

                Matrix BallWorld = Matrix.CreateTranslation(ActiveBall.Position + new Vector3(0f, (float)Math.Sin(ActiveBall.Phase), 0f));
                BallModel.Pose(0, 0f, false);
                BallModel.SetLighting(Lighting, Lighting.Ambient, BallWorld);
                BallModel.Draw(g, gameTime, ModelEffect, View, Projection, BallWorld, 1f);
                BallModel.SetUnlit();
                if (ActiveBall.Phase <= PhaseEnd)
                {
                    ActiveBall.Phase += PhaseStep;
                }
                else
                {
                    ActiveBall.Phase = 0f;
                }
            }
        }
    }
}
