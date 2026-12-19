using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The scenery of a map, read from a glTF file: its materials, its meshes and the instances placing them, in the file's axes and units,
    /// and the lights reaching what has no light map, or null when the file has none; its height fog's layers, highest first, its planar reflections,
    /// and the post-process its frame gets, or null; its SpeedTree models and their placements, the colliders blocking rigid bodies, and its placed particle systems,
    /// which the game runs with TickParticles, and every particle system of the file, placed or not, which a game can start where it wants.
    /// A game places the whole scenery in its world with SceneryDrawer. A game adds the particle systems it starts to ListParticleSystem and the meshes
    /// it moves to ListPlacedInstance, drawn with the scenery's own, through its lights and fog, and takes them out when they are done.
    /// A file of effects names its meshes by their instances, which a game finds with FindInstanceMesh. A game finds a mesh by its own name with FindMesh,
    /// and the shapes of a shape set with FindShapeSetCollider.
    /// </summary>
    public sealed class SceneryModel : IDisposable
    {
        public readonly List<SceneryMaterial> ListMaterial;
        public readonly List<SceneryMesh> ListMesh;
        public readonly List<SceneryInstance> ListInstance;
        public readonly List<Texture2D> ListTexture;
        public readonly List<TextureCube> ListEnvironment;
        public readonly List<SceneryFogLayer> ListFogLayer;
        public readonly List<SceneryReflection> ListReflection;
        public readonly List<ScenerySpeedTreeModel> ListSpeedTreeModel;
        public readonly List<ScenerySpeedTree> ListSpeedTree;
        public readonly List<SceneryCollider> ListCollider;
        public readonly List<SceneryParticleSystem> ListParticleSystem;
        public readonly List<SceneryParticleSystemTemplate> ListParticleSystemTemplate;
        public readonly List<SceneryInstance> ListPlacedInstance;

        /// <summary>
        /// Zero light map samples for as many vertices as a tree part has at most, drawn for a part without a light map.
        /// </summary>
        public VertexBuffer NoSpeedTreeLightMap;
        public SceneryLighting Lighting;
        public SceneryPostProcessSettings PostProcess;

        public SceneryModel(GraphicsDevice GraphicsDevice, string FilePath)
        {
            ListMaterial = new List<SceneryMaterial>();
            ListMesh = new List<SceneryMesh>();
            ListInstance = new List<SceneryInstance>();
            ListTexture = new List<Texture2D>();
            ListEnvironment = new List<TextureCube>();
            ListFogLayer = new List<SceneryFogLayer>();
            ListReflection = new List<SceneryReflection>();
            ListSpeedTreeModel = new List<ScenerySpeedTreeModel>();
            ListSpeedTree = new List<ScenerySpeedTree>();
            ListCollider = new List<SceneryCollider>();
            ListParticleSystem = new List<SceneryParticleSystem>();
            ListParticleSystemTemplate = new List<SceneryParticleSystemTemplate>();
            ListPlacedInstance = new List<SceneryInstance>();
            SceneryGltfReader Reader = new SceneryGltfReader(GraphicsDevice, this);
            Reader.ReadScenery(FilePath);
        }

        /// <summary>
        /// Runs the particle systems for the frame's seconds, at most SceneryParticleSystem.MaxDeltaTime.
        /// </summary>
        public void TickParticles(float ElapsedSeconds)
        {
            float DeltaTime = Math.Clamp(ElapsedSeconds, 0f, SceneryParticleSystem.MaxDeltaTime);
            if (DeltaTime <= 0f)
            {
                return;
            }

            foreach (SceneryParticleSystem ActiveSystem in ListParticleSystem)
            {
                ActiveSystem.Tick(DeltaTime);
            }
        }

        public SceneryParticleSystemTemplate FindParticleSystemTemplate(string SystemName)
        {
            foreach (SceneryParticleSystemTemplate ActiveTemplate in ListParticleSystemTemplate)
            {
                if (ActiveTemplate.Name == SystemName)
                {
                    return ActiveTemplate;
                }
            }

            return null;
        }

        /// <summary>
        /// The mesh of the instance of that name.
        /// </summary>
        public SceneryMesh FindInstanceMesh(string InstanceName)
        {
            foreach (SceneryInstance ActiveInstance in ListInstance)
            {
                if (ActiveInstance.Name == InstanceName)
                {
                    return ActiveInstance.Mesh;
                }
            }

            return null;
        }

        /// <summary>
        /// The mesh of that name, or null.
        /// </summary>
        public SceneryMesh FindMesh(string MeshName)
        {
            foreach (SceneryMesh ActiveMesh in ListMesh)
            {
                if (ActiveMesh.Name == MeshName)
                {
                    return ActiveMesh;
                }
            }

            return null;
        }

        /// <summary>
        /// The first collider placing the shape set of that name, whose shapes and physical material another placement of the set can take, or null.
        /// </summary>
        public SceneryCollider FindShapeSetCollider(string ShapeSetName)
        {
            foreach (SceneryCollider ActiveCollider in ListCollider)
            {
                if (ActiveCollider.ShapeSetName == ShapeSetName)
                {
                    return ActiveCollider;
                }
            }

            return null;
        }

        public void Dispose()
        {
            foreach (SceneryMesh ActiveMesh in ListMesh)
            {
                foreach (SceneryPrimitive ActivePrimitive in ActiveMesh.ListPrimitive)
                {
                    ActivePrimitive.Vertices.Dispose();
                    ActivePrimitive.Indices.Dispose();
                    if (ActivePrimitive.LayerWeights != null)
                    {
                        ActivePrimitive.LayerWeights.Dispose();
                    }
                }
            }

            foreach (SceneryInstance ActiveInstance in ListInstance)
            {
                if (ActiveInstance.LightMap != null && ActiveInstance.LightMap.Storage == SceneryLightMap.Storages.Vertices)
                {
                    foreach (VertexBuffer PrimitiveSamples in ActiveInstance.LightMap.ListPrimitiveSamples)
                    {
                        PrimitiveSamples.Dispose();
                    }
                }
            }

            List<SceneryLightMap> ListTreeLightMap = new List<SceneryLightMap>();
            foreach (ScenerySpeedTree ActiveTree in ListSpeedTree)
            {
                AddLightMap(ListTreeLightMap, ActiveTree.Branches);
                AddLightMap(ListTreeLightMap, ActiveTree.Fronds);
                AddLightMap(ListTreeLightMap, ActiveTree.LeafCards);
                AddLightMap(ListTreeLightMap, ActiveTree.MeshLeaves);
                AddLightMap(ListTreeLightMap, ActiveTree.Billboards);
            }

            foreach (SceneryLightMap TreeLightMap in ListTreeLightMap)
            {
                TreeLightMap.ListPrimitiveSamples[0].Dispose();
            }

            foreach (ScenerySpeedTreeModel ActiveModel in ListSpeedTreeModel)
            {
                ActiveModel.Dispose();
            }

            if (NoSpeedTreeLightMap != null)
            {
                NoSpeedTreeLightMap.Dispose();
            }

            foreach (Texture2D ActiveTexture in ListTexture)
            {
                ActiveTexture.Dispose();
            }

            foreach (TextureCube ActiveEnvironment in ListEnvironment)
            {
                ActiveEnvironment.Dispose();
            }

            foreach (SceneryReflection ActiveReflection in ListReflection)
            {
                ActiveReflection.Target.Dispose();
            }
        }

        /// <summary>
        /// Keeps a tree part's light map once, as the branches and fronds share theirs.
        /// </summary>
        private static void AddLightMap(List<SceneryLightMap> ListTreeLightMap, ScenerySpeedTreePart ActivePart)
        {
            if (ActivePart != null && ActivePart.LightMap != null && !ListTreeLightMap.Contains(ActivePart.LightMap))
            {
                ListTreeLightMap.Add(ActivePart.LightMap);
            }
        }
    }
}
