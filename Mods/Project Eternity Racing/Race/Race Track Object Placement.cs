using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Places what a track's objects draw and block the ships with, as the original spawns them in UFITrackInfo::CreateObjectFromInfo (82C9E660):
    /// each object is scaled by its class's draw scale and its own scale, and each component of its class is placed on it. The first checkpoint
    /// is of the start class, the others of the checkpoint class. The weapon gates are placed when the race has them. A track guide is of the
    /// curved class for the curved arrows and of the normal class for the others; one with an override mesh draws that mesh of the map's scenery
    /// in place of its class's, and blocks the ships with the scenery's shape set of that name, as the original sets it on the guide's component
    /// outside network games. A particle system an object turns on from a flag runs only when the object sets it, such as a weapon gate's water
    /// ripple. Beacons draw nothing, as the original spawns them only in its editor. The meshes and systems go into the map's scenery, and the
    /// shapes into the ship world, until Remove takes them out.
    /// </summary>
    public class RaceTrackObjectPlacement
    {
        private const string KindField = "kind";
        private const string OverrideMeshField = "overrideMesh";
        private const string CurvedArrowLeftKind = "curvedArrowL";
        private const string CurvedArrowRightKind = "curvedArrowR";

        private readonly RaceEffects Effects;
        private readonly ShipWorld World;
        private readonly Matrix SceneryToWorld;
        private readonly List<SceneryInstance> ListPlacedInstance;
        private readonly List<SceneryParticleSystem> ListStartedSystem;

        public RaceTrackObjectPlacement(RaceEffects Effects, ShipWorld World, Matrix SceneryToWorld)
        {
            this.Effects = Effects;
            this.World = World;
            this.SceneryToWorld = SceneryToWorld;
            ListPlacedInstance = new List<SceneryInstance>();
            ListStartedSystem = new List<SceneryParticleSystem>();
        }

        public void Place(RaceTrackScenery TrackScenery, RaceTrackLayout Layout, bool HasWeaponDepots)
        {
            for (int C = 0; C < Layout.ListCheckpoint.Count; ++C)
            {
                RaceTrackObjectClass CheckpointClass = TrackScenery.CheckpointClass;
                if (C == 0)
                {
                    CheckpointClass = TrackScenery.StartCheckpointClass;
                }

                PlaceObject(Layout.ListCheckpoint[C], CheckpointClass, string.Empty);
            }

            if (HasWeaponDepots)
            {
                foreach (RaceTrackObject PlacedWeaponGate in Layout.ListWeaponGate)
                {
                    PlaceObject(PlacedWeaponGate, TrackScenery.WeaponGateClass, string.Empty);
                }
            }

            foreach (RaceTrackObject PlacedRepairBay in Layout.ListRepairBay)
            {
                PlaceObject(PlacedRepairBay, TrackScenery.RepairBayClass, string.Empty);
            }

            foreach (RaceTrackObject PlacedTrackGuide in Layout.ListTrackGuide)
            {
                string GuideKind = PlacedTrackGuide.GetText(KindField, string.Empty);
                RaceTrackObjectClass GuideClass = TrackScenery.TrackGuideClass;
                if (GuideKind == CurvedArrowLeftKind || GuideKind == CurvedArrowRightKind)
                {
                    GuideClass = TrackScenery.CurvedTrackGuideClass;
                }

                PlaceObject(PlacedTrackGuide, GuideClass, GetObjectName(PlacedTrackGuide.GetText(OverrideMeshField, string.Empty)));
            }
        }

        public void Remove()
        {
            foreach (SceneryInstance PlacedInstance in ListPlacedInstance)
            {
                Effects.RemoveMesh(PlacedInstance);
            }

            foreach (SceneryParticleSystem StartedSystem in ListStartedSystem)
            {
                Effects.RemoveSystem(StartedSystem);
            }

            ListPlacedInstance.Clear();
            ListStartedSystem.Clear();
            World.RemoveTrackObjects();
        }

        /// <summary>
        /// Places the components of the object's class on the object; a mesh component draws the scenery's override mesh in place of its own when one is named.
        /// </summary>
        private void PlaceObject(RaceTrackObject PlacedObject, RaceTrackObjectClass ObjectClass, string OverrideMeshName)
        {
            Matrix ActorToSimulation = GetActorToSimulation(PlacedObject, ObjectClass.DrawScale * PlacedObject.Scale);
            foreach (RaceTrackObjectComponent PlacedComponent in ObjectClass.ListComponent)
            {
                Matrix ComponentToSimulation = ToXna(PlacedComponent.ComponentToActor) * ActorToSimulation;
                if (PlacedComponent.IsParticleSystem)
                {
                    if (PlacedComponent.ActivatingField.Length > 0 && !PlacedObject.HasFlag(PlacedComponent.ActivatingField))
                    {
                        continue;
                    }

                    SceneryParticleSystem StartedSystem = Effects.StartSystem(PlacedComponent.ObjectName, ComponentToSimulation);
                    if (StartedSystem != null)
                    {
                        ListStartedSystem.Add(StartedSystem);
                    }

                    continue;
                }

                if (!PlacedComponent.IsHidden)
                {
                    SceneryInstance PlacedInstance = PlaceComponentMesh(PlacedComponent.ObjectName, OverrideMeshName, ComponentToSimulation);
                    if (PlacedInstance != null)
                    {
                        ListPlacedInstance.Add(PlacedInstance);
                    }
                }

                if (PlacedComponent.BlocksRigidBodies)
                {
                    SceneryCollider ComponentCollider = FindComponentCollider(PlacedComponent.ObjectName, OverrideMeshName);
                    if (ComponentCollider != null)
                    {
                        SceneryCollisionPlacement.AddPlacedCollider(World, ComponentCollider, RaceEffects.GetMeshToScenery(ComponentToSimulation) * SceneryToWorld);
                    }
                }
            }
        }

        /// <summary>
        /// Places the scenery's override mesh when one is named, or else the effects file's mesh of the component; null when the file has none.
        /// </summary>
        private SceneryInstance PlaceComponentMesh(string ComponentMeshName, string OverrideMeshName, Matrix ComponentToSimulation)
        {
            if (OverrideMeshName.Length > 0)
            {
                return Effects.PlaceMapMesh(OverrideMeshName, ComponentToSimulation);
            }

            return Effects.PlaceMesh(ComponentMeshName, ComponentToSimulation);
        }

        /// <summary>
        /// The scenery's shapes of the override mesh when one is named, or else the effects file's shapes of the component's mesh; null when there are none.
        /// </summary>
        private SceneryCollider FindComponentCollider(string ComponentMeshName, string OverrideMeshName)
        {
            if (OverrideMeshName.Length > 0)
            {
                return Effects.FindMapCollider(OverrideMeshName);
            }

            return Effects.FindCollider(ComponentMeshName);
        }

        /// <summary>
        /// The object's frame in simulation space, its axes as its rotation turns them, scaled alike.
        /// </summary>
        private static Matrix GetActorToSimulation(RaceTrackObject PlacedObject, float ActorScale)
        {
            System.Numerics.Vector3 AxisX;
            System.Numerics.Vector3 AxisY;
            System.Numerics.Vector3 AxisZ;
            PlacedObject.GetAxes(out AxisX, out AxisY, out AxisZ);

            Matrix ActorToSimulation = Matrix.Identity;
            ActorToSimulation.Right = new Vector3(AxisX.X, AxisX.Y, AxisX.Z) * ActorScale;
            ActorToSimulation.Up = new Vector3(AxisY.X, AxisY.Y, AxisY.Z) * ActorScale;
            ActorToSimulation.Backward = new Vector3(AxisZ.X, AxisZ.Y, AxisZ.Z) * ActorScale;
            ActorToSimulation.Translation = new Vector3(PlacedObject.Location.X, PlacedObject.Location.Y, PlacedObject.Location.Z);
            return ActorToSimulation;
        }

        private static Matrix ToXna(System.Numerics.Matrix4x4 Value)
        {
            return new Matrix(Value.M11, Value.M12, Value.M13, Value.M14, Value.M21, Value.M22, Value.M23, Value.M24, Value.M31, Value.M32, Value.M33, Value.M34,
                Value.M41, Value.M42, Value.M43, Value.M44);
        }

        /// <summary>
        /// The last part of an object path, the object's own name.
        /// </summary>
        private static string GetObjectName(string ObjectPath)
        {
            return ObjectPath.Substring(ObjectPath.LastIndexOf('.') + 1);
        }
    }
}
