using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The save point of a map (CScene::LoadGameObject): a book floating over a circle, where the party can save.
    /// </summary>
    public class SavePoint
    {
        /// <summary>
        /// The program every map with a save point has for it.
        /// </summary>
        public const int SaveEvent = 400;
        private const float NearDistance = 20f;
        private const string CircleMotion = "回転";
        private const string CircleTextureGroup = "newgrp1";
        private const string BookMotion = "浮く";

        /// <summary>
        /// GameObjInfo's save points, by the number of their map.
        /// </summary>
        private static readonly int[] ArrayMapNumber = { TownRoom.TrainMap, TownRoom.SindainMap, TownRoom.SwampMap, TownRoom.BalanceStationMap, TownRoom.BalanceMap,
            TownRoom.VeniccioStationMap, TownRoom.VeniccioMap, TownRoom.ShiguraMap };
        private static readonly Vector3[] ArrayPosition =
        {
            new Vector3(33.9f, 36.1f, -102.7f), new Vector3(-769.7f, 0f, -78.7f), new Vector3(2805.7f, 0f, 1630.3f), new Vector3(-387.7f, 0f, -209.7f),
            new Vector3(1961.2f, 0f, -189f), new Vector3(-1861.1f, 29.2f, -336.5f), new Vector3(1835.6f, -6.3f, -425f), new Vector3(1875.3f, 0f, -338.6f)
        };
        private static readonly float[] ArrayAngle = { 3.07f, 1.05f, -1.77f, -2.15f, 1.46f, 2.8f, 2.34f, 0.26f };

        private readonly StoryEventCharacter Circle;
        private readonly StoryEventCharacter Book;
        private Vector3 Position;
        private bool IsShown;

        public SavePoint(StoryEventCharacter Circle, StoryEventCharacter Book)
        {
            this.Circle = Circle;
            this.Book = Book;
            Position = Vector3.Zero;
            IsShown = false;
        }

        /// <summary>
        /// The save point of the map the party comes to, if it has one.
        /// </summary>
        public void SetMap(int MapNumber)
        {
            int PointIndex = Array.IndexOf(ArrayMapNumber, MapNumber);
            IsShown = PointIndex >= 0 && Circle != null && Book != null;
            if (!IsShown)
            {
                return;
            }

            Position = ArrayPosition[PointIndex];
            Place(Circle, CircleMotion, ArrayAngle[PointIndex]);
            Circle.SetTextureAnimation(CircleTextureGroup, true);
            Place(Book, BookMotion, ArrayAngle[PointIndex]);
        }

        private void Place(StoryEventCharacter Piece, string MotionName, float Angle)
        {
            Piece.SetPosition(Position);
            Piece.SetRotation(new Vector3(0f, Angle, 0f));
            Piece.SetMotion(MotionName, ActionMotion.Restart, StoryEventObject.OwnStep);
        }

        public bool IsNear(Vector3 PartyPosition)
        {
            return IsShown && Vector3.Distance(Position, PartyPosition) < NearDistance;
        }

        public void Step(ActionSounds Sounds)
        {
            if (IsShown)
            {
                Circle.Step(Sounds);
                Book.Step(Sounds);
            }
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            if (IsShown)
            {
                Book.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
                Circle.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
            }
        }
    }
}
