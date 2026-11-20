using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class RideBike
    {
        public const float MetersPerSecond = 12f;
        public static readonly float UnitsPerSecond = MetersPerSecond * PracticeMath.UnitsPerMeter;
        public const float Seat = 18f;

        public static void Draw(GraphicsDevice Device, PlayerCharacter ActivePlayer, Matrix View, Matrix Projection, Vector3 ChunkShift)
        {
            if (Device == null || ActivePlayer == null)
            {
                return;
            }
            LifeSimRenderResources Resources;
            if (ActivePlayer.Animation.BodyModel == null)
            {
                Resources = LifeSimRenderResources.Get(Device);
            }
            else
            {
                Resources = LifeSimRenderResources.Get(Device, ActivePlayer.Animation.BodyModel.ModelContent);
            }
            GltfModel Bike = Load(Resources);
            if (Bike == null)
            {
                return;
            }

            Vector3 Place = ChunkOrigin.ModelWorld(ActivePlayer.Position, ChunkShift);
            Place.Y -= ActivePlayer.Position.Z - HeightOf(ActivePlayer);
            Place += Vector3.Transform(new Vector3(0f, 0f, 8f), ActivePlayer.RotationMatrix);

            Matrix World = Matrix.CreateScale(1.3f * PracticeMath.UnitsPerMeter) * Matrix.CreateRotationY(MathHelper.PiOver2) * ActivePlayer.RotationMatrix * Matrix.CreateTranslation(Place);

            Bike.Draw(View, Projection, World);
        }

        public static void Ahead(PlayerCharacter Who)
        {
            MapInfo Here;
            if (Who == null || Who.SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = Who.SharedMapContex.CurrentMapInfo;
            }
            if (Here == null || Here.MapMapContainer == null || WorldStream.Slot == null)
            {
                return;
            }

            float Lead = UnitsPerSecond * 2.5f;
            float SpanX = Here.MapMapContainer.SpanX;
            float SpanY = Here.MapMapContainer.SpanY;
            int StepX = 0;
            int StepZ = 0;
            if (Who.Position.X < Lead)
            {
                StepX = -1;
            }
            else if (Who.Position.X > SpanX - Lead)
            {
                StepX = 1;
            }

            if (Who.Position.Y < Lead)
            {
                StepZ = -1;
            }
            else if (Who.Position.Y > SpanY - Lead)
            {
                StepZ = 1;
            }

            if (StepX != 0)
            {
                WorldStream.Survey(Here.ChunkX + StepX, Here.ChunkZ);
            }

            if (StepZ != 0)
            {
                WorldStream.Survey(Here.ChunkX, Here.ChunkZ + StepZ);
            }

            if (StepX != 0 && StepZ != 0)
            {
                WorldStream.Survey(Here.ChunkX + StepX, Here.ChunkZ + StepZ);
            }

            RoadRibbon.SurveyAhead(Who, Lead);
            RideGuide.Survey(Who, Lead);
        }

        static float HeightOf(PlayerCharacter Who)
        {
            float Above = Who.Position.Z - Who.Movement.TownGround(Who.Position.X, Who.Position.Y).Height;
            if (Above <= 0f)
            {
                return Who.Position.Z;
            }

            if (Above < HeightField.StandClearance)
            {
                return Who.Position.Z - Above;
            }
            else
            {
                return Who.Position.Z - HeightField.StandClearance;
            }
        }

        private static GltfModel Load(LifeSimRenderResources Resources)
        {
            if (Resources.BikeModel != null || Resources.BikeUnavailable)
            {
                return Resources.BikeModel;
            }

            string PathName = Path.Combine(Resources.Content.RootDirectory, "Life Sim", "Vehicules", "Models", "Bike.glb");
            if (!File.Exists(PathName))
            {
                Resources.BikeUnavailable = true;
                return null;
            }

            try
            {
                Resources.BikeModel = new LifeSimModel(Resources.Device, Resources.Content, PathName, false);
            }
            catch (Exception)
            {
                Resources.BikeUnavailable = true;
            }

            return Resources.BikeModel;
        }
    }
}
