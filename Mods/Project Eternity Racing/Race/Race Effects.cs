using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The effects the race starts: the particle systems and meshes of the effects file, which the map's scenery draws and ticks with its own,
    /// through its lights and fog. A placement is in simulation space, the original's coordinates in its units, which the scenery's axes hold
    /// with Y and Z swapped, and a mesh lies in the scenery's axes as the file keeps it. A system played once is dropped when it is done;
    /// one the race keeps is moved and stopped by its owner. A name the file does not have, or an empty one, starts nothing.
    /// The race also places meshes of the map's scenery, and takes the shapes of the effects file's or the scenery's shape sets.
    /// </summary>
    public class RaceEffects : IDisposable
    {
        public const string EffectsFilePath = "Content/Racing/Effects/Race Effects.glb";

        /// <summary>
        /// Takes a point or direction of simulation space to the scenery's axes, which swap Y and Z, as a row times the matrix.
        /// </summary>
        private static readonly Matrix SimulationToScenery = new Matrix(1f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 1f);
        /// <summary>
        /// Takes a world point or direction to simulation space, the original's coordinates in its units, as a row times the matrix.
        /// </summary>
        public static readonly Matrix WorldToSimulation = new Matrix(0f, ShipSimulationSpace.UnitsPerWorldUnit, 0f, 0f, 0f, 0f, -ShipSimulationSpace.UnitsPerWorldUnit, 0f,
            -ShipSimulationSpace.UnitsPerWorldUnit, 0f, 0f, 0f, 0f, 0f, 0f, 1f);

        private readonly SceneryModel EffectsModel;
        private readonly SceneryModel MapScenery;
        private readonly List<SceneryParticleSystem> ListPlayedSystem;
        /// <summary>
        /// The recorder of the race's replay, which keeps every system and mesh the race starts; null when the race records none.
        /// </summary>
        public RaceReplayEffectRecorder EffectRecorder;

        public RaceEffects(GraphicsDevice g, SceneryModel MapScenery)
        {
            this.MapScenery = MapScenery;
            EffectsModel = new SceneryModel(g, EffectsFilePath);
            ListPlayedSystem = new List<SceneryParticleSystem>();
            EffectRecorder = null;
        }

        /// <summary>
        /// The systems the race's effects play.
        /// </summary>
        public List<SceneryParticleSystemTemplate> GetListParticleSystemTemplate()
        {
            return EffectsModel.ListParticleSystemTemplate;
        }

        /// <summary>
        /// Starts a system the race keeps at the placement, or returns null.
        /// </summary>
        public SceneryParticleSystem StartSystem(string SystemName, Matrix ComponentToSimulation)
        {
            return StartSystem(SystemName, ComponentToSimulation, 0f);
        }

        /// <summary>
        /// Starts a system the race keeps at the placement as if it had already run for the seconds, or returns null.
        /// </summary>
        public SceneryParticleSystem StartSystem(string SystemName, Matrix ComponentToSimulation, float PrerollTime)
        {
            SceneryParticleSystemTemplate StartedTemplate = EffectsModel.FindParticleSystemTemplate(SystemName);
            if (StartedTemplate == null)
            {
                return null;
            }

            SceneryParticleSystem StartedSystem = new SceneryParticleSystem(StartedTemplate, ComponentToSimulation, PrerollTime);
            MapScenery.ListParticleSystem.Add(StartedSystem);
            if (EffectRecorder != null)
            {
                EffectRecorder.StartSystem(StartedSystem, SystemName);
            }

            return StartedSystem;
        }

        /// <summary>
        /// Starts a system that plays once where it starts, or returns null; it is dropped once it is done.
        /// </summary>
        public SceneryParticleSystem PlaySystem(string SystemName, Matrix ComponentToSimulation)
        {
            SceneryParticleSystem PlayedSystem = StartSystem(SystemName, ComponentToSimulation);
            if (PlayedSystem != null)
            {
                ListPlayedSystem.Add(PlayedSystem);
            }

            return PlayedSystem;
        }

        public void RemoveSystem(SceneryParticleSystem RemovedSystem)
        {
            MapScenery.ListParticleSystem.Remove(RemovedSystem);
            ListPlayedSystem.Remove(RemovedSystem);
            if (EffectRecorder != null)
            {
                EffectRecorder.EndSystem(RemovedSystem);
            }
        }

        /// <summary>
        /// Lets a kept system's particles live out their lives, then drops it.
        /// </summary>
        public void ReleaseSystem(SceneryParticleSystem ReleasedSystem)
        {
            ReleasedSystem.Deactivate();
            ListPlayedSystem.Add(ReleasedSystem);
        }

        /// <summary>
        /// Places the mesh of the effects file's instance of that name, or returns null.
        /// </summary>
        public SceneryInstance PlaceMesh(string MeshName, Matrix MeshToSimulation)
        {
            SceneryMesh PlacedMesh = EffectsModel.FindInstanceMesh(MeshName);
            if (PlacedMesh == null)
            {
                return null;
            }

            SceneryInstance PlacedInstance = new SceneryInstance(MeshName, PlacedMesh, GetMeshToScenery(MeshToSimulation), null, SceneryInstance.SortedPass, 0f);
            MapScenery.ListPlacedInstance.Add(PlacedInstance);
            if (EffectRecorder != null)
            {
                EffectRecorder.StartMesh(PlacedInstance, MeshName, false);
            }

            return PlacedInstance;
        }

        /// <summary>
        /// Places the map scenery's mesh of that name, or returns null.
        /// </summary>
        public SceneryInstance PlaceMapMesh(string MeshName, Matrix MeshToSimulation)
        {
            SceneryMesh PlacedMesh = MapScenery.FindMesh(MeshName);
            if (PlacedMesh == null)
            {
                return null;
            }

            SceneryInstance PlacedInstance = new SceneryInstance(MeshName, PlacedMesh, GetMeshToScenery(MeshToSimulation), null, SceneryInstance.SortedPass, 0f);
            MapScenery.ListPlacedInstance.Add(PlacedInstance);
            if (EffectRecorder != null)
            {
                EffectRecorder.StartMesh(PlacedInstance, MeshName, true);
            }

            return PlacedInstance;
        }

        /// <summary>
        /// The effects file's collider of the shape set of that name, or null.
        /// </summary>
        public SceneryCollider FindCollider(string ShapeSetName)
        {
            return EffectsModel.FindShapeSetCollider(ShapeSetName);
        }

        /// <summary>
        /// The map scenery's first collider of the shape set of that name, or null.
        /// </summary>
        public SceneryCollider FindMapCollider(string ShapeSetName)
        {
            return MapScenery.FindShapeSetCollider(ShapeSetName);
        }

        public static void MoveMesh(SceneryInstance MovedInstance, Matrix MeshToSimulation)
        {
            MovedInstance.MoveTo(GetMeshToScenery(MeshToSimulation));
        }

        public void RemoveMesh(SceneryInstance RemovedInstance)
        {
            MapScenery.ListPlacedInstance.Remove(RemovedInstance);
            if (EffectRecorder != null)
            {
                EffectRecorder.EndMesh(RemovedInstance);
            }
        }

        /// <summary>
        /// Takes a placement in simulation space to the scenery's axes, where its meshes and shapes lie.
        /// </summary>
        public static Matrix GetMeshToScenery(Matrix MeshToSimulation)
        {
            return SimulationToScenery * MeshToSimulation * SimulationToScenery;
        }

        /// <summary>
        /// Takes a mesh's placement in the scenery's axes back to simulation space, which swapping Y and Z again does.
        /// </summary>
        public static Matrix GetMeshToSimulation(Matrix MeshToScenery)
        {
            return SimulationToScenery * MeshToScenery * SimulationToScenery;
        }

        /// <summary>
        /// Takes a frame in the world, such as a socket's, to simulation space, unscaled, where the original attaches a particle component.
        /// </summary>
        public static Matrix ToSimulationFrame(Matrix FrameToWorld)
        {
            Matrix FrameToSimulation = FrameToWorld * WorldToSimulation;
            FrameToSimulation.Right = Vector3.Normalize(FrameToSimulation.Right);
            FrameToSimulation.Up = Vector3.Normalize(FrameToSimulation.Up);
            FrameToSimulation.Backward = Vector3.Normalize(FrameToSimulation.Backward);
            return FrameToSimulation;
        }

        /// <summary>
        /// Places an actor of the original at a world point, its X axis along the world direction and its Z axis as near the simulation's up as it can,
        /// scaled on its own axes. A direction with no length leaves the actor along the simulation's X axis.
        /// </summary>
        public static Matrix GetActorToSimulation(System.Numerics.Vector3 WorldPosition, System.Numerics.Vector3 WorldForward, Vector3 ActorScale)
        {
            Vector3 SimulationForward = Vector3.TransformNormal(new Vector3(WorldForward.X, WorldForward.Y, WorldForward.Z), WorldToSimulation);
            Vector3 SimulationPosition = Vector3.Transform(new Vector3(WorldPosition.X, WorldPosition.Y, WorldPosition.Z), WorldToSimulation);
            return Matrix.CreateScale(ActorScale) * GetFrameAlong(SimulationForward, SimulationPosition);
        }

        /// <summary>
        /// The frame of an actor of the original at a point of simulation space, unscaled, as the rotation of a direction places it: its X axis along
        /// the direction, its Y axis level and its Z axis, the matrix's Backward row, as near the simulation's up as it can. A direction with no length
        /// leaves the actor along the simulation's X axis.
        /// </summary>
        public static Matrix GetFrameAlong(Vector3 SimulationForward, Vector3 SimulationPosition)
        {
            Vector3 Forward = SimulationForward;
            if (Forward.LengthSquared() == 0f)
            {
                Forward = Vector3.UnitX;
            }

            Forward.Normalize();
            Vector3 Right = Vector3.Cross(Vector3.UnitZ, Forward);
            if (Right.LengthSquared() < 1E-06f)
            {
                Right = Vector3.UnitY;
            }

            Right.Normalize();
            Vector3 Up = Vector3.Cross(Forward, Right);

            Matrix ActorToSimulation = Matrix.Identity;
            ActorToSimulation.Right = Forward;
            ActorToSimulation.Up = Right;
            ActorToSimulation.Backward = Up;
            ActorToSimulation.Translation = SimulationPosition;
            return ActorToSimulation;
        }

        /// <summary>
        /// Places an actor of the original at a world point with the orientation of a body of the race, which turns the simulation's axes
        /// as the world holds them, scaled on its own axes.
        /// </summary>
        public static Matrix GetActorToSimulation(System.Numerics.Vector3 WorldPosition, System.Numerics.Quaternion WorldOrientation, Vector3 ActorScale)
        {
            Matrix ActorToSimulation = Matrix.Identity;
            ActorToSimulation.Right = GetSimulationAxis(System.Numerics.Vector3.UnitX, WorldOrientation) * ActorScale.X;
            ActorToSimulation.Up = GetSimulationAxis(System.Numerics.Vector3.UnitY, WorldOrientation) * ActorScale.Y;
            ActorToSimulation.Backward = GetSimulationAxis(System.Numerics.Vector3.UnitZ, WorldOrientation) * ActorScale.Z;
            ActorToSimulation.Translation = Vector3.Transform(new Vector3(WorldPosition.X, WorldPosition.Y, WorldPosition.Z), WorldToSimulation);
            return ActorToSimulation;
        }

        private static Vector3 GetSimulationAxis(System.Numerics.Vector3 SimulationAxis, System.Numerics.Quaternion WorldOrientation)
        {
            System.Numerics.Vector3 WorldAxis = System.Numerics.Vector3.Transform(ShipSimulationSpace.ToWorldAxes(SimulationAxis), WorldOrientation);
            return Vector3.Normalize(Vector3.TransformNormal(new Vector3(WorldAxis.X, WorldAxis.Y, WorldAxis.Z), WorldToSimulation));
        }

        /// <summary>
        /// Places a component attached to an actor at an offset and scale on the actor's axes, as the original attaches one to a socket or with a translation.
        /// </summary>
        public static Matrix GetComponentToSimulation(Matrix ActorToSimulation, Vector3 ComponentOffset, Vector3 ComponentScale)
        {
            return Matrix.CreateScale(ComponentScale) * Matrix.CreateTranslation(ComponentOffset) * ActorToSimulation;
        }

        /// <summary>
        /// Drops the systems played once that are done.
        /// </summary>
        public void Update()
        {
            for (int S = ListPlayedSystem.Count - 1; S >= 0; --S)
            {
                if (ListPlayedSystem[S].IsFinished())
                {
                    if (EffectRecorder != null)
                    {
                        EffectRecorder.EndSystem(ListPlayedSystem[S]);
                    }

                    MapScenery.ListParticleSystem.Remove(ListPlayedSystem[S]);
                    ListPlayedSystem.RemoveAt(S);
                }
            }
        }

        public void Dispose()
        {
            EffectsModel.Dispose();
        }
    }
}
