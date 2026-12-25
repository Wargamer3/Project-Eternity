using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The rain and the snow that fall over a board, and the splashes of the rain on its squares.
    /// </summary>
    public class BoardPrecipitation
    {
        private const int MaxParticleCount = 24000;
        private const int SplashesPerSquare = 14;
        // In squares per second.
        private const float RainFall = 10f;
        private const float SnowFall = 1.1f;
        // Sideways, for each point of wind speed.
        private const float RainWind = 0.55f;
        private const float SnowWind = 0.2f;
        // A multiple of the sizes of the boxes of the shader, in squares.
        private const float LongestTravel = 1440f;
        private const float LongestTimeInSeconds = 4096f;

        private readonly Random SeedRandom;
        private BoardWeatherQuads ParticleQuads;
        private BoardWeatherQuads SplashQuads;
        private Vector3 RainVelocity;
        private Vector3 SnowVelocity;
        private Vector3 RainTraveled;
        private Vector3 SnowTraveled;
        private float Time;

        public BoardPrecipitation()
        {
            SeedRandom = new Random();
        }

        public void Update(float ElapsedSeconds, BoardWeatherValues ShownValues)
        {
            Time = (Time + ElapsedSeconds) % LongestTimeInSeconds;
            RainVelocity = new Vector3(ShownValues.Wind.X * RainWind, -RainFall, ShownValues.Wind.Y * RainWind);
            SnowVelocity = new Vector3(ShownValues.Wind.X * SnowWind, -SnowFall, ShownValues.Wind.Y * SnowWind);
            RainTraveled = GetNextTraveled(RainTraveled, RainVelocity, ElapsedSeconds);
            SnowTraveled = GetNextTraveled(SnowTraveled, SnowVelocity, ElapsedSeconds);
        }

        private static Vector3 GetNextTraveled(Vector3 Traveled, Vector3 Velocity, float ElapsedSeconds)
        {
            Vector3 NextTraveled = Traveled + Velocity * ElapsedSeconds;

            return new Vector3(NextTraveled.X % LongestTravel, NextTraveled.Y % LongestTravel, NextTraveled.Z % LongestTravel);
        }

        public void Draw(GraphicsDevice g, BoardWeatherShader Shader, BoardWeatherValues ShownValues, BoardWeatherSquares Squares, bool IsBoardIn3D)
        {
            if (ShownValues.Rain <= 0 && ShownValues.Snow <= 0)
            {
                return;
            }

            if (ParticleQuads == null)
            {
                CreateQuads(g, Squares);
            }

            Shader.WeatherEffect.Parameters["Time"].SetValue(Time);
            if (ShownValues.Rain > 0)
            {
                Shader.WeatherEffect.Parameters["Strength"].SetValue(ShownValues.Rain);
                if (IsBoardIn3D)
                {
                    SplashQuads.Draw(g, Shader.WeatherEffect, "Splash", SplashQuads.Count);
                }
                DrawParticles(g, Shader, "Rain", ShownValues.Rain, RainTraveled, RainVelocity);
            }
            if (ShownValues.Snow > 0)
            {
                DrawParticles(g, Shader, "Snow", ShownValues.Snow, SnowTraveled, SnowVelocity);
            }
        }

        private void DrawParticles(GraphicsDevice g, BoardWeatherShader Shader, string Technique, float Strength, Vector3 Traveled, Vector3 Velocity)
        {
            float SquareSize = Shader.SquareSize;
            Shader.WeatherEffect.Parameters["Traveled"].SetValue(Traveled * SquareSize);
            Shader.WeatherEffect.Parameters["Velocity"].SetValue(Velocity);
            ParticleQuads.Draw(g, Shader.WeatherEffect, Technique, Convert.ToInt32(ParticleQuads.Count * MathHelper.Clamp(Strength, 0f, 1f)));
        }

        private void CreateQuads(GraphicsDevice g, BoardWeatherSquares Squares)
        {
            List<Vector4> ListParticleSeed = new List<Vector4>(MaxParticleCount);
            for (int P = 0; P < MaxParticleCount; P++)
            {
                ListParticleSeed.Add(new Vector4(GetRandomSeed(), GetRandomSeed(), GetRandomSeed(), GetRandomSeed()));
            }
            ParticleQuads = new BoardWeatherQuads(g, ListParticleSeed);

            List<Vector4> ListSplashSeed = new List<Vector4>(Squares.ListCenter.Count * SplashesPerSquare);
            foreach (Vector3 SquareCenter in Squares.ListCenter)
            {
                for (int S = 0; S < SplashesPerSquare; S++)
                {
                    ListSplashSeed.Add(new Vector4(SquareCenter, GetRandomSeed()));
                }
            }
            SplashQuads = new BoardWeatherQuads(g, ListSplashSeed);
        }

        private float GetRandomSeed()
        {
            return Convert.ToSingle(SeedRandom.NextDouble());
        }

        public void Unload()
        {
            if (ParticleQuads != null)
            {
                ParticleQuads.Unload();
                SplashQuads.Unload();
            }
        }
    }
}
