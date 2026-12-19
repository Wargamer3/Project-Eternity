using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A cannon ball's mesh and trail in the race effects while it flies, pointing the way it last moved. Its blast takes the ball away, plays the explosion
    /// where it blew, and shows the blast mesh at the blast's radius in the blast colour, fading with the blast's opacity.
    /// </summary>
    public class CannonBallEffect
    {
        private readonly CannonBallSettings Settings;
        private SceneryInstance BallMeshInstance;
        private SceneryParticleSystem TrailSystem;
        private SceneryInstance BlastMeshInstance;
        private System.Numerics.Vector3 LastPosition;
        private System.Numerics.Vector3 Forward;

        public CannonBallEffect(CannonBallSettings Settings, CannonBall EffectCannonBall, RaceEffects Effects)
        {
            this.Settings = Settings;

            LastPosition = EffectCannonBall.Position;
            Forward = System.Numerics.Vector3.Zero;
            Matrix BallToSimulation = GetBallToSimulation(EffectCannonBall);
            BallMeshInstance = Effects.PlaceMesh(Settings.BallMesh, BallToSimulation);
            TrailSystem = Effects.StartSystem(Settings.TrailEffect, BallToSimulation);
        }

        public void Update(CannonBall EffectCannonBall, RaceEffects Effects, float DeltaTime)
        {
            if (EffectCannonBall.State == CannonBall.CannonBallStates.Blasting)
            {
                UpdateBlast(EffectCannonBall, Effects);
                return;
            }

            System.Numerics.Vector3 Movement = EffectCannonBall.Position - LastPosition;
            if (Movement.LengthSquared() > 0f)
            {
                Forward = Movement;
            }

            LastPosition = EffectCannonBall.Position;
            Matrix BallToSimulation = GetBallToSimulation(EffectCannonBall);
            if (BallMeshInstance != null)
            {
                RaceEffects.MoveMesh(BallMeshInstance, BallToSimulation);
            }

            if (TrailSystem != null)
            {
                TrailSystem.MoveTo(BallToSimulation, DeltaTime);
            }
        }

        private void UpdateBlast(CannonBall EffectCannonBall, RaceEffects Effects)
        {
            System.Numerics.Vector3 WorldBlastCenter = ShipSimulationSpace.ToWorldUnits(EffectCannonBall.BlastCenter);
            if (BallMeshInstance != null || TrailSystem != null)
            {
                RemoveBall(Effects);
                Matrix ExplosionToSimulation = RaceEffects.GetActorToSimulation(WorldBlastCenter, Forward, new Vector3(Settings.ExplosionScale));
                Effects.PlaySystem(Settings.ExplosionEffect, ExplosionToSimulation);
            }

            Matrix BlastToSimulation = RaceEffects.GetActorToSimulation(WorldBlastCenter, Forward, new Vector3(GetDrawnBlastRadius(EffectCannonBall) / Settings.BlastMeshRadius));
            if (BlastMeshInstance == null)
            {
                BlastMeshInstance = Effects.PlaceMesh(Settings.BlastMesh, BlastToSimulation);
                if (BlastMeshInstance == null)
                {
                    return;
                }

                BlastMeshInstance.SetMaterialParameter(Settings.BlastColourParameter, new Vector4(Settings.BlastColour, 1f));
            }

            RaceEffects.MoveMesh(BlastMeshInstance, BlastToSimulation);
            BlastMeshInstance.SetMaterialParameter(Settings.OpacityParameter, EffectCannonBall.Opacity);
        }

        /// <summary>
        /// The blast starts from a point; a radius of one keeps its placement invertible.
        /// </summary>
        private static float GetDrawnBlastRadius(CannonBall EffectCannonBall)
        {
            return System.MathF.Max(EffectCannonBall.BlastRadius, 1f);
        }

        private void RemoveBall(RaceEffects Effects)
        {
            if (BallMeshInstance != null)
            {
                Effects.RemoveMesh(BallMeshInstance);
                BallMeshInstance = null;
            }

            if (TrailSystem != null)
            {
                Effects.ReleaseSystem(TrailSystem);
                TrailSystem = null;
            }
        }

        public void Remove(RaceEffects Effects)
        {
            RemoveBall(Effects);
            if (BlastMeshInstance != null)
            {
                Effects.RemoveMesh(BlastMeshInstance);
                BlastMeshInstance = null;
            }
        }

        private Matrix GetBallToSimulation(CannonBall EffectCannonBall)
        {
            return RaceEffects.GetActorToSimulation(EffectCannonBall.Position, Forward, new Vector3(Settings.BallScale));
        }
    }
}
