using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// How a collider's contacts behave: a contact takes the product of its two frictions and the lower of its two restitutions. A body made of
    /// the material weighs Density per unit of volume and loses LinearDamping and AngularDamping of its velocities each second.
    /// The material's own objects have its impact type, and an object that hits it plays the sound files and spawns the particle systems of
    /// the hitter's impact type: the game names the types, and finds the systems by name, each in its place, an empty name spawning nothing.
    /// A body flying over the material trails its terrain systems, one while fast and one while slow, empty for none, with its terrain parameter set,
    /// an empty name for none.
    /// </summary>
    public sealed class SceneryPhysicalMaterial
    {
        public readonly string Name;
        public readonly float Friction;
        public readonly float Restitution;
        public readonly float Density;
        public readonly float LinearDamping;
        public readonly float AngularDamping;
        /// <summary>
        /// The impact type of the material's own objects, empty when it has none.
        /// </summary>
        public readonly string ImpactType;
        private readonly Dictionary<string, List<string>> DicImpactSoundByHitter;
        private readonly Dictionary<string, List<string>> DicImpactEffectByHitter;
        public readonly string TerrainWindEffect;
        public readonly string TerrainHoverEffect;
        public readonly string TerrainParameterName;
        public readonly Vector3 TerrainParameterValue;

        /// <param name="DicImpactSoundByHitter">The full paths of the sound files a hit plays, by the impact type of the object that hits.</param>
        /// <param name="DicImpactEffectByHitter">The names of the particle systems a hit spawns, by the impact type of the object that hits.</param>
        public SceneryPhysicalMaterial(string Name, float Friction, float Restitution, float Density, float LinearDamping, float AngularDamping, string ImpactType,
            Dictionary<string, List<string>> DicImpactSoundByHitter, Dictionary<string, List<string>> DicImpactEffectByHitter,
            string TerrainWindEffect, string TerrainHoverEffect, string TerrainParameterName, Vector3 TerrainParameterValue)
        {
            this.Name = Name;
            this.Friction = Friction;
            this.Restitution = Restitution;
            this.Density = Density;
            this.LinearDamping = LinearDamping;
            this.AngularDamping = AngularDamping;
            this.ImpactType = ImpactType;
            this.DicImpactSoundByHitter = DicImpactSoundByHitter;
            this.DicImpactEffectByHitter = DicImpactEffectByHitter;
            this.TerrainWindEffect = TerrainWindEffect;
            this.TerrainHoverEffect = TerrainHoverEffect;
            this.TerrainParameterName = TerrainParameterName;
            this.TerrainParameterValue = TerrainParameterValue;
        }

        public bool HasImpactSounds(string HitterImpactType)
        {
            return DicImpactSoundByHitter.ContainsKey(HitterImpactType);
        }

        /// <summary>
        /// The full paths of the sound files a hit by an object of the impact type plays, all of them together.
        /// </summary>
        public List<string> GetImpactSounds(string HitterImpactType)
        {
            return DicImpactSoundByHitter[HitterImpactType];
        }

        public bool HasImpactEffects(string HitterImpactType)
        {
            return DicImpactEffectByHitter.ContainsKey(HitterImpactType);
        }

        /// <summary>
        /// The names of the particle systems a hit by an object of the impact type spawns, in their places.
        /// </summary>
        public List<string> GetImpactEffects(string HitterImpactType)
        {
            return DicImpactEffectByHitter[HitterImpactType];
        }
    }
}
