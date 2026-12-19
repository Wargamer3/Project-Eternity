using BepuPhysics;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What is left of a sploded ship: a loose box in the ship world that stays on the track for the rest of the race, smoking.
    /// It shows the ship's broken body and plays the ship's explosion once and its smoke for the rest of the race.
    /// </summary>
    public class ShipWreck
    {
        public readonly BodyHandle Body;
        public readonly ShipEffectSettings EffectSettings;
        /// <summary>
        /// Where the ship's origin was from the box's center, on the box's axes in simulation units, where the broken body is placed.
        /// </summary>
        public readonly Vector3 ShipOriginOffset;
        /// <summary>
        /// Started on the wreck's first effects update; each stays null when the effects file does not have it.
        /// </summary>
        public bool HasStartedEffects;
        public SceneryInstance BrokenBodyInstance;
        public SceneryParticleSystem ExplosionSystem;
        public SceneryParticleSystem SmokeSystem;

        public ShipWreck(BodyHandle Body, ShipEffectSettings EffectSettings, Vector3 ShipOriginOffset)
        {
            this.Body = Body;
            this.EffectSettings = EffectSettings;
            this.ShipOriginOffset = ShipOriginOffset;
        }
    }
}
