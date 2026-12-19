using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A magnet's mesh and trail in the race effects. The trail plays while the magnet flies, and its explosion on a ship plays the explosion system
    /// with the blast mesh. The magnet points the way it last moved.
    /// </summary>
    public class MagnetEffect
    {
        private readonly MagnetSettings Settings;
        private readonly SceneryInstance MagnetMeshInstance;
        private SceneryParticleSystem TrailSystem;
        private System.Numerics.Vector3 LastPosition;
        private System.Numerics.Vector3 Forward;
        private bool HasPlayedExplosion;

        public MagnetEffect(MagnetSettings Settings, Magnet EffectMagnet, RaceEffects Effects)
        {
            this.Settings = Settings;

            LastPosition = EffectMagnet.Position;
            Forward = System.Numerics.Vector3.Zero;
            HasPlayedExplosion = false;
            MagnetMeshInstance = Effects.PlaceMesh(Settings.MagnetMesh, GetMagnetToSimulation(EffectMagnet));
        }

        public void Update(Magnet EffectMagnet, RaceEffects Effects, List<MagnetBlastEffect> ListMagnetBlast, float DeltaTime)
        {
            System.Numerics.Vector3 Movement = EffectMagnet.Position - LastPosition;
            if (Movement.LengthSquared() > 0f)
            {
                Forward = Movement;
            }

            LastPosition = EffectMagnet.Position;
            Matrix MagnetToSimulation = GetMagnetToSimulation(EffectMagnet);
            if (MagnetMeshInstance != null)
            {
                RaceEffects.MoveMesh(MagnetMeshInstance, MagnetToSimulation);
            }

            if (EffectMagnet.State == Magnet.MagnetStates.Flying)
            {
                if (TrailSystem == null)
                {
                    TrailSystem = Effects.StartSystem(Settings.TrailEffect, MagnetToSimulation);
                }
                else
                {
                    TrailSystem.MoveTo(MagnetToSimulation, DeltaTime);
                }
            }
            else
            {
                ReleaseTrail(Effects);
            }

            if (EffectMagnet.HasExploded && !HasPlayedExplosion)
            {
                HasPlayedExplosion = true;
                Effects.PlaySystem(Settings.ExplosionEffect, RaceEffects.GetActorToSimulation(EffectMagnet.Position, Forward, new Vector3(Settings.ExplosionScale)));
                ListMagnetBlast.Add(new MagnetBlastEffect(Settings, Effects, ShipSimulationSpace.ToSimulationUnits(EffectMagnet.Position)));
            }
        }

        private void ReleaseTrail(RaceEffects Effects)
        {
            if (TrailSystem != null)
            {
                Effects.ReleaseSystem(TrailSystem);
                TrailSystem = null;
            }
        }

        public void Remove(RaceEffects Effects)
        {
            if (MagnetMeshInstance != null)
            {
                Effects.RemoveMesh(MagnetMeshInstance);
            }

            ReleaseTrail(Effects);
        }

        private Matrix GetMagnetToSimulation(Magnet EffectMagnet)
        {
            return RaceEffects.GetActorToSimulation(EffectMagnet.Position, Forward, new Vector3(Settings.DrawScale));
        }
    }
}
