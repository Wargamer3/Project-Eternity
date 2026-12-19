using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A cluster bomb's mesh in the race effects, along its velocity, and the explosion that plays where it throws its magnets.
    /// The race drops a bomb the moment it explodes, so the explosion plays as its mesh is taken away.
    /// </summary>
    public class ClusterBombEffect
    {
        private readonly ClusterBombSettings Settings;
        private readonly SceneryInstance BombMeshInstance;
        private System.Numerics.Vector3 Forward;

        public ClusterBombEffect(ClusterBombSettings Settings, ClusterBomb EffectBomb, RaceEffects Effects)
        {
            this.Settings = Settings;

            Forward = EffectBomb.Velocity;
            BombMeshInstance = Effects.PlaceMesh(Settings.BombMesh, GetBombToSimulation(EffectBomb));
        }

        public void Update(ClusterBomb EffectBomb)
        {
            if (EffectBomb.Velocity.LengthSquared() > 0f)
            {
                Forward = EffectBomb.Velocity;
            }

            if (BombMeshInstance != null)
            {
                RaceEffects.MoveMesh(BombMeshInstance, GetBombToSimulation(EffectBomb));
            }
        }

        public void Remove(ClusterBomb EffectBomb, RaceEffects Effects)
        {
            if (BombMeshInstance != null)
            {
                Effects.RemoveMesh(BombMeshInstance);
            }

            if (EffectBomb.State == ClusterBomb.ClusterBombStates.Exploded)
            {
                Effects.PlaySystem(Settings.ExplosionEffect, RaceEffects.GetActorToSimulation(EffectBomb.Position, Forward, Vector3.One));
            }
        }

        private Matrix GetBombToSimulation(ClusterBomb EffectBomb)
        {
            return RaceEffects.GetActorToSimulation(EffectBomb.Position, Forward, new Vector3(Settings.DrawScale));
        }
    }
}
