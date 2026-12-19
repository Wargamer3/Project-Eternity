using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The mesh of a blast the race grows, such as an air blast or an EMP, placed at the blast's center and scaled from the mesh's radius
    /// to the blast's, with the blast's opacity. Centers and radii are in simulation units on the world's axes.
    /// </summary>
    public class BlastMeshEffect
    {
        /// <summary>
        /// Keeps the mesh's placement invertible when the blast starts from a point.
        /// </summary>
        private const float MinBlastRadius = 1f;

        private readonly SceneryInstance BlastMeshInstance;
        private readonly float BlastMeshRadius;
        private readonly string OpacityParameter;

        public BlastMeshEffect(RaceEffects Effects, string BlastMesh, float BlastMeshRadius, string OpacityParameter, System.Numerics.Vector3 SimulationCenter, float BlastRadius)
        {
            this.BlastMeshRadius = BlastMeshRadius;
            this.OpacityParameter = OpacityParameter;

            BlastMeshInstance = Effects.PlaceMesh(BlastMesh, GetBlastToSimulation(SimulationCenter, BlastRadius));
        }

        public void Update(System.Numerics.Vector3 SimulationCenter, float BlastRadius, float Opacity)
        {
            if (BlastMeshInstance == null)
            {
                return;
            }

            RaceEffects.MoveMesh(BlastMeshInstance, GetBlastToSimulation(SimulationCenter, BlastRadius));
            BlastMeshInstance.SetMaterialParameter(OpacityParameter, Opacity);
        }

        public void Remove(RaceEffects Effects)
        {
            if (BlastMeshInstance != null)
            {
                Effects.RemoveMesh(BlastMeshInstance);
            }
        }

        private Matrix GetBlastToSimulation(System.Numerics.Vector3 SimulationCenter, float BlastRadius)
        {
            float DrawnBlastRadius = System.MathF.Max(BlastRadius, MinBlastRadius);
            return RaceEffects.GetActorToSimulation(ShipSimulationSpace.ToWorldUnits(SimulationCenter), System.Numerics.Vector3.Zero, new Vector3(DrawnBlastRadius / BlastMeshRadius));
        }
    }
}
