using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A cable's spears and rope in the race effects. Each spear shows its mesh and its spikes on the spear's axes. The rope runs from the front spear
    /// through the nodes to the back spear, one segment mesh between each pair of points, stretched along the segment and widened to the rope radius;
    /// the original bends its rope's mesh along curves through the same points.
    /// </summary>
    public class CableEffect
    {
        private readonly CableSettings Settings;
        private readonly string SegmentMesh;
        private readonly SceneryInstance FrontSpearMeshInstance;
        private readonly SceneryInstance FrontSpikesMeshInstance;
        private readonly SceneryInstance BackSpearMeshInstance;
        private readonly SceneryInstance BackSpikesMeshInstance;
        private readonly List<SceneryInstance> ListSegmentMeshInstance;
        private readonly List<System.Numerics.Vector3> ListRopePoint;

        public CableEffect(CableSettings Settings, Cable EffectCable, RaceEffects Effects)
        {
            this.Settings = Settings;

            SegmentMesh = Settings.SegmentMesh;
            if (EffectCable.IsVampireCable)
            {
                SegmentMesh = Settings.VampireSegmentMesh;
            }

            ListSegmentMeshInstance = new List<SceneryInstance>();
            ListRopePoint = new List<System.Numerics.Vector3>();
            Matrix FrontSpearToSimulation = GetSpearToSimulation(EffectCable.FrontSpear);
            Matrix BackSpearToSimulation = GetSpearToSimulation(EffectCable.BackSpear);
            FrontSpearMeshInstance = Effects.PlaceMesh(Settings.SpearMesh, FrontSpearToSimulation);
            FrontSpikesMeshInstance = Effects.PlaceMesh(Settings.SpikesMesh, GetSpikesToSimulation(FrontSpearToSimulation));
            BackSpearMeshInstance = Effects.PlaceMesh(Settings.SpearMesh, BackSpearToSimulation);
            BackSpikesMeshInstance = Effects.PlaceMesh(Settings.SpikesMesh, GetSpikesToSimulation(BackSpearToSimulation));
        }

        public void Update(Cable EffectCable, RaceEffects Effects)
        {
            MoveSpear(EffectCable.FrontSpear, FrontSpearMeshInstance, FrontSpikesMeshInstance);
            MoveSpear(EffectCable.BackSpear, BackSpearMeshInstance, BackSpikesMeshInstance);

            ListRopePoint.Clear();
            ListRopePoint.Add(EffectCable.FrontSpear.Position);
            foreach (CableNode RopeNode in EffectCable.ListNode)
            {
                ListRopePoint.Add(RopeNode.Position);
            }

            ListRopePoint.Add(EffectCable.BackSpear.Position);
            for (int P = 0; P < ListRopePoint.Count - 1; ++P)
            {
                Matrix SegmentToSimulation = GetSegmentToSimulation(ListRopePoint[P], ListRopePoint[P + 1]);
                if (P < ListSegmentMeshInstance.Count)
                {
                    RaceEffects.MoveMesh(ListSegmentMeshInstance[P], SegmentToSimulation);
                    continue;
                }

                SceneryInstance SegmentMeshInstance = Effects.PlaceMesh(SegmentMesh, SegmentToSimulation);
                if (SegmentMeshInstance == null)
                {
                    return;
                }

                ListSegmentMeshInstance.Add(SegmentMeshInstance);
            }
        }

        private void MoveSpear(CableSpear MovedSpear, SceneryInstance SpearMeshInstance, SceneryInstance SpikesMeshInstance)
        {
            Matrix SpearToSimulation = GetSpearToSimulation(MovedSpear);
            if (SpearMeshInstance != null)
            {
                RaceEffects.MoveMesh(SpearMeshInstance, SpearToSimulation);
            }

            if (SpikesMeshInstance != null)
            {
                RaceEffects.MoveMesh(SpikesMeshInstance, GetSpikesToSimulation(SpearToSimulation));
            }
        }

        public void Remove(RaceEffects Effects)
        {
            RemoveMesh(Effects, FrontSpearMeshInstance);
            RemoveMesh(Effects, FrontSpikesMeshInstance);
            RemoveMesh(Effects, BackSpearMeshInstance);
            RemoveMesh(Effects, BackSpikesMeshInstance);
            foreach (SceneryInstance SegmentMeshInstance in ListSegmentMeshInstance)
            {
                Effects.RemoveMesh(SegmentMeshInstance);
            }

            ListSegmentMeshInstance.Clear();
        }

        private static void RemoveMesh(RaceEffects Effects, SceneryInstance RemovedMeshInstance)
        {
            if (RemovedMeshInstance != null)
            {
                Effects.RemoveMesh(RemovedMeshInstance);
            }
        }

        private static Matrix GetSpearToSimulation(CableSpear PlacedSpear)
        {
            return RaceEffects.GetActorToSimulation(PlacedSpear.Position, PlacedSpear.Orientation, Vector3.One);
        }

        private Matrix GetSpikesToSimulation(Matrix SpearToSimulation)
        {
            return RaceEffects.GetComponentToSimulation(SpearToSimulation, Settings.SpikesOffset, new Vector3(Settings.SpikesScale));
        }

        /// <summary>
        /// The segment mesh lies along its Y axis, centered on its origin. A segment of no length keeps the segment mesh's own length along the simulation's Y axis.
        /// </summary>
        private Matrix GetSegmentToSimulation(System.Numerics.Vector3 WorldStart, System.Numerics.Vector3 WorldEnd)
        {
            Vector3 SimulationStart = Vector3.Transform(new Vector3(WorldStart.X, WorldStart.Y, WorldStart.Z), RaceEffects.WorldToSimulation);
            Vector3 SimulationEnd = Vector3.Transform(new Vector3(WorldEnd.X, WorldEnd.Y, WorldEnd.Z), RaceEffects.WorldToSimulation);
            Vector3 Along = SimulationEnd - SimulationStart;
            float SegmentLength = Along.Length();
            Vector3 SegmentAxis = Vector3.UnitY;
            if (SegmentLength > 0f)
            {
                SegmentAxis = Along / SegmentLength;
            }
            else
            {
                SegmentLength = Settings.SegmentLength;
            }

            Vector3 Side = Vector3.Cross(SegmentAxis, Vector3.UnitZ);
            if (Side.LengthSquared() < 1E-06f)
            {
                Side = Vector3.UnitX;
            }

            Side.Normalize();
            Vector3 Normal = Vector3.Cross(Side, SegmentAxis);
            float WidthScale = Settings.RopeRadius / Settings.SegmentRadius;

            Matrix SegmentToSimulation = Matrix.Identity;
            SegmentToSimulation.Right = Side * WidthScale;
            SegmentToSimulation.Up = SegmentAxis * (SegmentLength / Settings.SegmentLength);
            SegmentToSimulation.Backward = Normal * WidthScale;
            SegmentToSimulation.Translation = (SimulationStart + SimulationEnd) * 0.5f;
            return SegmentToSimulation;
        }
    }
}
