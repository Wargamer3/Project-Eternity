using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The fog, the dust of a sandstorm and the gusts of a strong wind. They are flat layers of the same clouds, carried by the wind.
    /// </summary>
    public class BoardCloudLayers
    {
        private const int FogLayerCount = 10;
        private const int VeilLayerCount = 3;
        private const float FogLayerStrength = 0.25f;
        private const float VeilLayerStrength = 0.09f;
        private const float GustLayerStrength = 0.28f;
        private const float SandLayerStrength = 0.3f;
        private const float DarkestFogShade = 0.7f;
        // In squares, from the lowest square and from the highest one.
        private const float FogDepth = 3f;
        private const float FogHeight = 0.4f;
        private const float VeilLowestHeight = 0.5f;
        private const float VeilHighestHeight = 1.4f;
        // The fog also moves a little without wind.
        private const float FogSpeed = 0.12f;
        private const float FogWind = 0.09f;
        private const float SandWind = 0.4f;
        private const float GustWind = 0.9f;
        // Sizes of the clouds in the shader, in squares.
        private const double WideFogCloud = 11d;
        private const double FineFogCloud = 4.7d;
        private const double WideGustCloud = 16d;
        private const double FineGustCloud = 9d;

        private BoardWeatherQuads FogQuads;
        private BoardWeatherQuads VeilQuads;
        private Vector2 WindDirection;
        private double FogTraveledX;
        private double FogTraveledY;
        private double GustTraveled;

        public void Update(float ElapsedSeconds, BoardWeatherValues ShownValues)
        {
            float CarriedByWind = MathHelper.Lerp(FogWind, SandWind, ShownValues.Sand);
            Vector2 FogMovement = (new Vector2(FogSpeed, FogSpeed / 2f) + ShownValues.Wind * CarriedByWind) * ElapsedSeconds;
            FogTraveledX += FogMovement.X;
            FogTraveledY += FogMovement.Y;
            GustTraveled += ShownValues.Wind.Length() * GustWind * ElapsedSeconds;
            if (ShownValues.Wind != Vector2.Zero)
            {
                WindDirection = Vector2.Normalize(ShownValues.Wind);
            }
        }

        /// <summary>
        /// The thick fog of the scenery. It is drawn before the squares so it never hides them.
        /// </summary>
        public void DrawFog(GraphicsDevice g, BoardWeatherShader Shader, BoardWeatherValues ShownValues, BoardWeatherSquares Squares)
        {
            CreateQuads(g);
            float LowestLayer = Squares.LowestHeight - FogDepth * Shader.SquareSize;
            float HighestLayer = Squares.HighestHeight + FogHeight * Shader.SquareSize;
            DrawFogLayers(g, Shader, FogQuads, ShownValues, LowestLayer, HighestLayer, FogLayerStrength);
        }

        /// <summary>
        /// The thin part of the fog and of the wind, over the squares and the pieces.
        /// </summary>
        public void DrawVeil(GraphicsDevice g, BoardWeatherShader Shader, BoardWeatherValues ShownValues, BoardWeatherSquares Squares)
        {
            CreateQuads(g);
            Effect WeatherEffect = Shader.WeatherEffect;
            float LowestLayer = Squares.HighestHeight + VeilLowestHeight * Shader.SquareSize;
            float HighestLayer = Squares.HighestHeight + VeilHighestHeight * Shader.SquareSize;
            if (ShownValues.GetFogStrength() > 0)
            {
                DrawFogLayers(g, Shader, VeilQuads, ShownValues, LowestLayer, HighestLayer, VeilLayerStrength);
            }

            float GustStrength = ShownValues.GetGustStrength();
            if (GustStrength > 0)
            {
                WeatherEffect.Parameters["LowestLayer"].SetValue(LowestLayer);
                WeatherEffect.Parameters["HighestLayer"].SetValue(HighestLayer);
                WeatherEffect.Parameters["LayerStrength"].SetValue(MathHelper.Lerp(GustLayerStrength, SandLayerStrength, ShownValues.Sand));
                WeatherEffect.Parameters["GustColor"].SetValue(ShownValues.GetGustColor());
                WeatherEffect.Parameters["WindDirection"].SetValue(WindDirection);
                WeatherEffect.Parameters["WideOffset"].SetValue(new Vector2(GetCloudOffset(GustTraveled, WideGustCloud), 0f));
                WeatherEffect.Parameters["FineOffset"].SetValue(new Vector2(GetCloudOffset(GustTraveled, FineGustCloud), 0f));
                WeatherEffect.Parameters["Strength"].SetValue(GustStrength);
                VeilQuads.Draw(g, WeatherEffect, "Gust", VeilLayerCount);
            }
        }

        private void DrawFogLayers(GraphicsDevice g, BoardWeatherShader Shader, BoardWeatherQuads LayerQuads, BoardWeatherValues ShownValues, float LowestLayer, float HighestLayer, float LayerStrength)
        {
            Effect WeatherEffect = Shader.WeatherEffect;
            WeatherEffect.Parameters["LowestLayer"].SetValue(LowestLayer);
            WeatherEffect.Parameters["HighestLayer"].SetValue(HighestLayer);
            WeatherEffect.Parameters["LayerStrength"].SetValue(LayerStrength);
            WeatherEffect.Parameters["WideOffset"].SetValue(new Vector2(GetCloudOffset(FogTraveledX, WideFogCloud), GetCloudOffset(FogTraveledY, WideFogCloud)));
            WeatherEffect.Parameters["FineOffset"].SetValue(new Vector2(GetCloudOffset(FogTraveledX, FineFogCloud), GetCloudOffset(FogTraveledY, FineFogCloud)));
            WeatherEffect.Parameters["Strength"].SetValue(ShownValues.GetFogStrength());
            WeatherEffect.Parameters["FogColor"].SetValue(ShownValues.GetFogColor() * (1f - ShownValues.CloudDarkness * DarkestFogShade));
            LayerQuads.Draw(g, WeatherEffect, "Fog", LayerQuads.Count);
        }

        // The clouds repeat, so only the part of the travel inside one of them is sent to the shader.
        private static float GetCloudOffset(double Traveled, double CloudSize)
        {
            return Convert.ToSingle(Traveled / CloudSize % 1d);
        }

        private void CreateQuads(GraphicsDevice g)
        {
            if (FogQuads == null)
            {
                FogQuads = CreateLayers(g, FogLayerCount);
                VeilQuads = CreateLayers(g, VeilLayerCount);
            }
        }

        // The highest layers are the closest to each other, so the ground just under the squares also gets some.
        private static BoardWeatherQuads CreateLayers(GraphicsDevice g, int LayerCount)
        {
            List<Vector4> ListSeed = new List<Vector4>(LayerCount);
            for (int L = 0; L < LayerCount; L++)
            {
                ListSeed.Add(new Vector4(MathF.Sqrt(L / (LayerCount - 1f)), 0f, 0f, 0f));
            }

            return new BoardWeatherQuads(g, ListSeed);
        }

        public void Unload()
        {
            if (FogQuads != null)
            {
                FogQuads.Unload();
                VeilQuads.Unload();
            }
        }
    }
}
