using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A particle system a ship keeps trailing over the ground, as one of the original's WindEffects components: shown with another system's name,
    /// it drops the one it had for a new one, as SetTemplate resets the component; shown again, it moves and starts anew once deactivated.
    /// It carries the vector parameter of the ground's material, when the material names one.
    /// </summary>
    public class ShipTerrainTrail
    {
        private string SystemName = "";
        /// <summary>
        /// The trail's system, null before it is first shown or when the effects file has no system of its name.
        /// </summary>
        private SceneryParticleSystem TrailSystem;

        public void Show(RaceEffects Effects, string ShownSystemName, Matrix TrailToSimulation, SceneryPhysicalMaterial GroundMaterial, float DeltaTime)
        {
            if (TrailSystem == null || SystemName != ShownSystemName)
            {
                if (TrailSystem != null)
                {
                    Effects.RemoveSystem(TrailSystem);
                }

                TrailSystem = Effects.StartSystem(ShownSystemName, TrailToSimulation);
                SystemName = ShownSystemName;
            }
            else
            {
                TrailSystem.MoveTo(TrailToSimulation, DeltaTime);
                if (!TrailSystem.IsActive)
                {
                    TrailSystem.Activate();
                }
            }

            if (TrailSystem != null && GroundMaterial.TerrainParameterName.Length > 0)
            {
                TrailSystem.SetParameter(GroundMaterial.TerrainParameterName, GroundMaterial.TerrainParameterValue);
            }
        }

        /// <summary>
        /// Stops the trail's spawning, its particles living out their lives.
        /// </summary>
        public void Deactivate()
        {
            if (TrailSystem != null && TrailSystem.IsActive)
            {
                TrailSystem.Deactivate();
            }
        }
    }
}
