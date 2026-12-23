using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The save point of a map (CScene::LoadGameObject): a book floating over a circle, where the party can save. Palm Brinks has one in each district but the
    /// station's: the one nearest to the party is there.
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
            TownRoom.VeniccioStationMap, TownRoom.VeniccioMap, TownRoom.ShiguraMap, TownRoom.HeimRadaStationMap, TownRoom.HeimRadaMap,
            TownRoom.StonehengeMap, TownRoom.PalaceStopMap, TownRoom.PastPalaceStopMap, TownRoom.PalaceMap, TownRoom.FoyerMap, TownRoom.PalaceYardMap,
            TownRoom.TownMap, TownRoom.TownMap, TownRoom.TownMap, TownRoom.TownMap, PalmBrinksRoom.StationMap, PalmBrinksRoom.EntranceMap };
        private static readonly Vector3[] ArrayPosition =
        {
            new Vector3(33.9f, 36.1f, -102.7f), new Vector3(-769.7f, 0f, -78.7f), new Vector3(2805.7f, 0f, 1630.3f), new Vector3(-387.7f, 0f, -209.7f),
            new Vector3(1961.2f, 0f, -189f), new Vector3(-1861.1f, 29.2f, -336.5f), new Vector3(1835.6f, -6.3f, -425f), new Vector3(1875.3f, 0f, -338.6f),
            new Vector3(2394.5f, 0f, 1511.4f), new Vector3(-1378.5f, 0f, -1369f),
            new Vector3(-71.1f, -268f, 3166f), new Vector3(96f, 0f, 3451f), new Vector3(94.9f, 38f, 2816.2f), new Vector3(78f, 0f, 1338f),
            new Vector3(54f, 280f, -607f), new Vector3(70.1f, 140f, -865f),
            new Vector3(559.3f, 4.1f, 120.1f), new Vector3(2094.2f, 0f, 2066.3f), new Vector3(-4241.7f, 353f, 2876.7f), new Vector3(-3796.3f, 359.4f, -1639.8f),
            new Vector3(-240.6f, 35.8f, 177.2f), new Vector3(-112.3f, 104f, -160.7f)
        };
        private static readonly float[] ArrayAngle = { 3.07f, 1.05f, -1.77f, -2.15f, 1.46f, 2.8f, 2.34f, 0.26f, 2.76f, -2.39f, 0f, 0f, 3.14f, 3.14f, 0f, 0f,
            1.58f, 0.17f, 3.04f, 1.63f, -2.78f, -0.69f };

        private readonly StoryEventCharacter Circle;
        private readonly StoryEventCharacter Book;
        private Vector3 Position;
        private bool IsShown;

        /// <summary>
        /// The place in the table of the map's first save point, and which of the map's save points is shown (EVENT_DATA_GAMEOBJ_NO).
        /// </summary>
        private int FirstPoint;
        public int PointNumber;

        public SavePoint(StoryEventCharacter Circle, StoryEventCharacter Book)
        {
            this.Circle = Circle;
            this.Book = Book;
            Position = Vector3.Zero;
            IsShown = false;
            FirstPoint = 0;
            PointNumber = 0;
        }

        /// <summary>
        /// The save point of the map the party comes to, if it has one.
        /// </summary>
        public void SetMap(int MapNumber)
        {
            FirstPoint = Array.IndexOf(ArrayMapNumber, MapNumber);
            IsShown = FirstPoint >= 0 && Circle != null && Book != null;
            if (IsShown)
            {
                ShowPoint(0);
            }
        }

        /// <summary>
        /// The map's save point nearest to the party.
        /// </summary>
        public void MoveNear(Vector3 PartyPosition)
        {
            if (!IsShown)
            {
                return;
            }

            int NearPoint = 0;
            for (int P = 1; FirstPoint + P < ArrayMapNumber.Length && ArrayMapNumber[FirstPoint + P] == ArrayMapNumber[FirstPoint]; ++P)
            {
                if (Vector3.Distance(ArrayPosition[FirstPoint + P], PartyPosition) < Vector3.Distance(ArrayPosition[FirstPoint + NearPoint], PartyPosition))
                {
                    NearPoint = P;
                }
            }

            if (NearPoint != PointNumber)
            {
                ShowPoint(NearPoint);
            }
        }

        private void ShowPoint(int NewPoint)
        {
            PointNumber = NewPoint;
            int PointIndex = FirstPoint + NewPoint;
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
