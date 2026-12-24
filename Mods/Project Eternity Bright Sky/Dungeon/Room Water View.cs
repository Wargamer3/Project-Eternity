using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The pools of a room (its cfg's WATER_SURFACE and WATER_DRAW lines): the rings of the fish races, whose ripples bend what is under them.
    /// </summary>
    public class RoomWaterView
    {
        private const float FullColor = 128f;

        public readonly List<DungeonWaterSurface> ListSurface;

        /// <summary>
        /// The template of the parts each surface is drawn over, or an empty name for one that stands by itself.
        /// </summary>
        private readonly List<string> ListOwnerName;
        private readonly WaterPicture Picture;

        public RoomWaterView(GraphicsDevice g, List<GridMapStatement> ListStatement)
        {
            ListSurface = new List<DungeonWaterSurface>();
            ListOwnerName = new List<string>();
            Picture = new WaterPicture(g);
            List<GridMapStatement> ListGrid = new List<GridMapStatement>();
            List<GridMapStatement> ListMotion = new List<GridMapStatement>();
            List<GridMapStatement> ListShake = new List<GridMapStatement>();
            foreach (GridMapStatement ActiveStatement in ListStatement)
            {
                switch (ActiveStatement.Tag)
                {
                    case "WATER_VERTEX":
                        ListGrid.Add(ActiveStatement);
                        break;

                    case "WATER_PARAM":
                        ListMotion.Add(ActiveStatement);
                        break;

                    case "WATER_SHAKE":
                        ListShake.Add(ActiveStatement);
                        break;

                    case "WATER_DRAW":
                        int Surface = ActiveStatement.GetInteger(0);
                        Vector3 Place = new Vector3(ActiveStatement.GetNumber(2), ActiveStatement.GetNumber(3), ActiveStatement.GetNumber(4));
                        ListSurface.Add(new DungeonWaterSurface(g, CreateInfo(ListGrid[Surface], ListMotion[Surface], ListShake[Surface], Place)));
                        ListOwnerName.Add(ActiveStatement.GetText(1));
                        break;
                }
            }
        }

        private static DungeonWaterSurfaceInfo CreateInfo(GridMapStatement Grid, GridMapStatement Motion, GridMapStatement Shake, Vector3 Place)
        {
            Vector3 CornerA = new Vector3(Grid.GetNumber(2), Grid.GetNumber(3), Grid.GetNumber(4));
            Vector3 CornerB = new Vector3(Grid.GetNumber(5), Grid.GetNumber(6), Grid.GetNumber(7));
            Vector4 RippleParameters = new Vector4(Motion.GetNumber(0), Motion.GetNumber(1), Motion.GetNumber(2), Motion.GetNumber(3));
            DungeonWaterSurfaceInfo Info = new DungeonWaterSurfaceInfo(string.Empty, Grid.GetInteger(0), Grid.GetInteger(1), CornerA, CornerB, Place, RippleParameters,
                new Vector3(FullColor), new bool[3], DungeonWaterSurfaceInfo.NoPart);
            Info.AddRipple(Shake.GetInteger(0), Shake.GetInteger(1), Shake.GetNumber(2), 0f);
            return Info;
        }

        public void Step(Random GameRandom)
        {
            foreach (DungeonWaterSurface ActiveSurface in ListSurface)
            {
                ActiveSurface.Step(GameRandom);
            }
        }

        /// <summary>
        /// CWaterFrame::Shake: moves the first pool's surface where Position is over it.
        /// </summary>
        public void Shake(Vector3 Position, float Force)
        {
            DungeonWaterSurfaceInfo Info = ListSurface[0].Info;
            float X = (Position.X - Info.CornerA.X) / (Info.CornerB.X - Info.CornerA.X);
            float Z = (Position.Z - Info.CornerA.Z) / (Info.CornerB.Z - Info.CornerA.Z);
            if (X >= 0f && X <= 1f && Z >= 0f && Z <= 1f)
            {
                ListSurface[0].Shake((int)(Info.Rows * X), (int)(Info.Columns * Z), Force);
            }
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, RenderTarget2D ScreenPicture, GridFloor Floor)
        {
            if (ScreenPicture == null)
            {
                return;
            }

            Matrix Eye = Matrix.Invert(View);
            Picture.Copy(g, ScreenPicture);
            for (int S = 0; S < ListSurface.Count; ++S)
            {
                if (ListOwnerName[S] == string.Empty)
                {
                    ListSurface[S].Draw(g, View, Projection, Eye.Translation, Eye.Forward, Picture.Picture);
                    continue;
                }

                ListSurface[S].HasOwner = true;
                foreach (GridRoomPart ActivePart in Floor.GetRoomPartsOfTemplate(ListOwnerName[S]))
                {
                    ListSurface[S].IsOwnerShown = ActivePart.IsShown;
                    ListSurface[S].OwnerWorld = Matrix.CreateTranslation(ListSurface[S].Info.Offset) * ActivePart.GetWorld();
                    ListSurface[S].Draw(g, View, Projection, Eye.Translation, Eye.Forward, Picture.Picture);
                }

                ListSurface[S].IsOwnerShown = true;
            }
        }

        public void Dispose()
        {
            foreach (DungeonWaterSurface ActiveSurface in ListSurface)
            {
                ActiveSurface.Dispose();
            }

            Picture.Dispose();
        }
    }
}
