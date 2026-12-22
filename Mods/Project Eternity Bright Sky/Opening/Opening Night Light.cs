using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The bonfire's light on the festival's night (LightSet, game/title/op_c.cpp): each thing drawn is lit from the fire at the village's north and
    /// from the opposite side, less red the farther it stands, and flickering.
    /// </summary>
    public class OpeningNightLight
    {
        private const float FireZ = 299.99f;
        private const float FireHeight = 50.1f;
        private const float ShadowFireHeight = 250.1f;
        private const float BackHeight = 70.1f;
        private const int FireFalloff = 20;
        private const int FireMaximumLoss = 60;
        private const int FlickerRange = 20;
        private const int FlickerHalf = 10;
        private const int AmbientFalloff = 10;
        private const int AmbientMaximumLoss = 20;
        private const float AmbientGain = 20f;

        private static readonly Vector3 BurningAmbient = new Vector3(25f, 10f, 0f);

        public readonly DungeonLighting Lighting;
        private readonly DungeonLighting SceneLighting;
        private readonly Random Randomizer;

        public OpeningNightLight(DungeonLighting SceneLighting, Random Randomizer)
        {
            this.SceneLighting = SceneLighting;
            this.Randomizer = Randomizer;
            Lighting = new DungeonLighting();
        }

        /// <summary>
        /// Lighting becomes that of a thing standing at Position.
        /// </summary>
        public void SetPlace(Vector3 Position, bool IsBurning)
        {
            Lighting.CopyFrom(SceneLighting);
            Lighting.ArrayLightDirection[0] = Vector3.Normalize(new Vector3(-Position.X, FireHeight, FireZ - Position.Z));
            Lighting.ArrayLightDirection[1] = Vector3.Normalize(new Vector3(Position.X, BackHeight, Position.Z - FireZ));
            int Distance = (int)Vector3.Distance(Position, new Vector3(0f, 0f, FireZ));
            Lighting.ArrayLightColor[0].X += Randomizer.Next(FlickerRange) - FlickerHalf - Math.Min(Distance / FireFalloff, FireMaximumLoss);
            if (IsBurning)
            {
                Lighting.Ambient += BurningAmbient;
            }
            else
            {
                Lighting.Ambient.X += AmbientGain - Math.Min(Distance / AmbientFalloff, AmbientMaximumLoss);
            }
        }

        /// <summary>
        /// The light an actor's shadow falls from is higher than the one it is lit by.
        /// </summary>
        public static Vector3 GetActorShadowLight(Vector3 Position)
        {
            return new Vector3(-Position.X, ShadowFireHeight, FireZ - Position.Z);
        }

        public static Vector3 GetSceneryShadowLight(Vector3 Position)
        {
            return new Vector3(-Position.X, FireHeight, FireZ - Position.Z);
        }
    }
}
