using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The random particles that every kind of weather draws in its own way: some around the board, the others on its squares.
    /// </summary>
    public class BoardWeatherParticles
    {
        private const int MaxParticleCount = 24000;
        private const int ParticlesPerSquare = 14;
        private const float LongestTimeInSeconds = 4096f;

        private readonly Random SeedRandom;
        private BoardWeatherQuads AirQuads;
        private BoardWeatherQuads SquareQuads;
        private float Time;

        public BoardWeatherParticles()
        {
            SeedRandom = new Random();
        }

        public void Update(float ElapsedSeconds)
        {
            Time = (Time + ElapsedSeconds) % LongestTimeInSeconds;
        }

        public void BeginDraw(GraphicsDevice g, BoardWeatherShader Shader, BoardWeatherSquares Squares)
        {
            if (AirQuads == null)
            {
                CreateQuads(g, Squares);
            }

            Shader.WeatherEffect.Parameters["Time"].SetValue(Time);
        }

        /// <summary>
        /// Draws a share of the particles around the board, from 0 to 1.
        /// </summary>
        public void DrawInAir(GraphicsDevice g, BoardWeatherShader Shader, string Technique, float Share, BoardWeatherMovement Movement)
        {
            Shader.WeatherEffect.Parameters["Traveled"].SetValue(Movement.Traveled * Shader.SquareSize);
            Shader.WeatherEffect.Parameters["Velocity"].SetValue(Movement.Velocity);
            AirQuads.Draw(g, Shader.WeatherEffect, Technique, Convert.ToInt32(AirQuads.Count * MathHelper.Clamp(Share, 0f, 1f)));
        }

        public void DrawOnSquares(GraphicsDevice g, BoardWeatherShader Shader, string Technique, float Strength, BoardWeatherMovement Movement)
        {
            Shader.WeatherEffect.Parameters["Strength"].SetValue(Strength);
            Shader.WeatherEffect.Parameters["Velocity"].SetValue(Movement.Velocity);
            SquareQuads.Draw(g, Shader.WeatherEffect, Technique, SquareQuads.Count);
        }

        private void CreateQuads(GraphicsDevice g, BoardWeatherSquares Squares)
        {
            List<Vector4> ListAirSeed = new List<Vector4>(MaxParticleCount);
            for (int P = 0; P < MaxParticleCount; P++)
            {
                ListAirSeed.Add(new Vector4(GetRandomSeed(), GetRandomSeed(), GetRandomSeed(), GetRandomSeed()));
            }
            AirQuads = new BoardWeatherQuads(g, ListAirSeed);

            List<Vector4> ListSquareSeed = new List<Vector4>(Squares.ListCenter.Count * ParticlesPerSquare);
            foreach (Vector3 SquareCenter in Squares.ListCenter)
            {
                for (int P = 0; P < ParticlesPerSquare; P++)
                {
                    ListSquareSeed.Add(new Vector4(SquareCenter, GetRandomSeed()));
                }
            }
            SquareQuads = new BoardWeatherQuads(g, ListSquareSeed);
        }

        private float GetRandomSeed()
        {
            return Convert.ToSingle(SeedRandom.NextDouble());
        }

        public void Unload()
        {
            if (AirQuads != null)
            {
                AirQuads.Unload();
                SquareQuads.Unload();
            }
        }
    }
}
