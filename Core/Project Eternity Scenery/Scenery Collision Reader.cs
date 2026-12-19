using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Reads the physical materials and shape sets of a PE_collision extension, and makes the SceneryCollider of each node's PE_collider from them.
    /// Every collider placing a set shares its list of shapes. A material's impactSounds give its sound files relative to the scenery file's folder.
    /// </summary>
    public sealed class SceneryCollisionReader
    {
        private const int MatrixValueCount = 16;

        private readonly List<SceneryPhysicalMaterial> ListPhysicalMaterial;
        private readonly List<List<SceneryCollisionShape>> ListShapeSet;
        private readonly List<string> ListShapeSetName;

        public SceneryCollisionReader(ModelRoot Root, JsonObject CollisionContent, string SceneryFolder)
        {
            ListPhysicalMaterial = new List<SceneryPhysicalMaterial>();
            ListShapeSet = new List<List<SceneryCollisionShape>>();
            ListShapeSetName = new List<string>();
            foreach (JsonNode MaterialNode in CollisionContent["physicalMaterials"].AsArray())
            {
                JsonNode TerrainParameter = MaterialNode["terrainParameter"];
                JsonArray ArrayTerrainParameterValue = TerrainParameter["value"].AsArray();
                Vector3 TerrainParameterValue = new Vector3(ArrayTerrainParameterValue[0].GetValue<float>(), ArrayTerrainParameterValue[1].GetValue<float>(), ArrayTerrainParameterValue[2].GetValue<float>());
                ListPhysicalMaterial.Add(new SceneryPhysicalMaterial(MaterialNode["name"].GetValue<string>(), MaterialNode["friction"].GetValue<float>(), MaterialNode["restitution"].GetValue<float>(),
                    MaterialNode["density"].GetValue<float>(), MaterialNode["linearDamping"].GetValue<float>(), MaterialNode["angularDamping"].GetValue<float>(),
                    MaterialNode["impactType"].GetValue<string>(), ReadImpactSounds(MaterialNode["impactSounds"].AsObject(), SceneryFolder), ReadImpactEffects(MaterialNode["impactEffects"].AsObject()),
                    MaterialNode["terrainWindEffect"].GetValue<string>(), MaterialNode["terrainHoverEffect"].GetValue<string>(), TerrainParameter["name"].GetValue<string>(), TerrainParameterValue));
            }

            foreach (JsonNode ShapeSetNode in CollisionContent["shapeSets"].AsArray())
            {
                List<SceneryCollisionShape> ListShape = new List<SceneryCollisionShape>();
                foreach (JsonNode ShapeNode in ShapeSetNode["shapes"].AsArray())
                {
                    ListShape.Add(CreateShape(Root, ShapeNode));
                }

                ListShapeSet.Add(ListShape);
                ListShapeSetName.Add(ShapeSetNode["name"].GetValue<string>());
            }
        }

        public SceneryCollider CreateCollider(Node ColliderNode, JsonObject ColliderContent)
        {
            int ShapeSetIndex = ColliderContent["shapeSet"].GetValue<int>();
            SceneryPhysicalMaterial PhysicalMaterial = ListPhysicalMaterial[ColliderContent["physicalMaterial"].GetValue<int>()];

            return new SceneryCollider(ColliderNode.Name, ListShapeSetName[ShapeSetIndex], ListShapeSet[ShapeSetIndex], PhysicalMaterial, ColliderContent["dynamic"].GetValue<bool>(), SceneryGltfReader.ToXna(ColliderNode.WorldMatrix));
        }

        private static Dictionary<string, List<string>> ReadImpactSounds(JsonObject ImpactSoundsContent, string SceneryFolder)
        {
            Dictionary<string, List<string>> DicImpactSoundByHitter = new Dictionary<string, List<string>>();
            foreach (KeyValuePair<string, JsonNode> HitterSounds in ImpactSoundsContent)
            {
                List<string> ListSoundFilePath = new List<string>();
                foreach (JsonNode SoundUri in HitterSounds.Value.AsArray())
                {
                    ListSoundFilePath.Add(Path.GetFullPath(Path.Combine(SceneryFolder, SoundUri.GetValue<string>())));
                }

                DicImpactSoundByHitter.Add(HitterSounds.Key, ListSoundFilePath);
            }

            return DicImpactSoundByHitter;
        }

        private static Dictionary<string, List<string>> ReadImpactEffects(JsonObject ImpactEffectsContent)
        {
            Dictionary<string, List<string>> DicImpactEffectByHitter = new Dictionary<string, List<string>>();
            foreach (KeyValuePair<string, JsonNode> HitterEffects in ImpactEffectsContent)
            {
                List<string> ListSystemName = new List<string>();
                foreach (JsonNode SystemName in HitterEffects.Value.AsArray())
                {
                    ListSystemName.Add(SystemName.GetValue<string>());
                }

                DicImpactEffectByHitter.Add(HitterEffects.Key, ListSystemName);
            }

            return DicImpactEffectByHitter;
        }

        private static SceneryCollisionShape CreateShape(ModelRoot Root, JsonNode ShapeNode)
        {
            Matrix ShapeToNode = ReadMatrix(ShapeNode["matrix"].AsArray());
            switch (ShapeNode["type"].GetValue<string>())
            {
                case "box":
                    Vector3 Size = SceneryLightMapReader.ReadVector3(ShapeNode["size"].AsArray());
                    return new SceneryCollisionShape(SceneryCollisionShape.Shapes.Box, ShapeToNode, Size, 0f, 0f, null, null);

                case "sphere":
                    return new SceneryCollisionShape(SceneryCollisionShape.Shapes.Sphere, ShapeToNode, Vector3.Zero, ShapeNode["radius"].GetValue<float>(), 0f, null, null);

                case "capsule":
                    float CapsuleRadius = ShapeNode["radius"].GetValue<float>();
                    float CapsuleLength = ShapeNode["length"].GetValue<float>();
                    return new SceneryCollisionShape(SceneryCollisionShape.Shapes.Capsule, ShapeToNode, Vector3.Zero, CapsuleRadius, CapsuleLength, null, null);

                case "convex":
                    Vector3[] ArrayHullPoint = ReadPoints(Root, ShapeNode["points"].GetValue<int>());
                    return new SceneryCollisionShape(SceneryCollisionShape.Shapes.Convex, ShapeToNode, Vector3.Zero, 0f, 0f, ArrayHullPoint, null);

                default:
                    Vector3[] ArrayCorner = ReadPoints(Root, ShapeNode["positions"].GetValue<int>());
                    uint[] ArrayIndex = ReadIndices(Root, ShapeNode["indices"].GetValue<int>());
                    return new SceneryCollisionShape(SceneryCollisionShape.Shapes.Triangles, ShapeToNode, Vector3.Zero, 0f, 0f, ArrayCorner, ArrayIndex);
            }
        }

        private static Matrix ReadMatrix(JsonArray ArrayValueNode)
        {
            float[] ArrayValue = new float[MatrixValueCount];
            for (int V = 0; V < MatrixValueCount; V++)
            {
                ArrayValue[V] = ArrayValueNode[V].GetValue<float>();
            }

            return new Matrix(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3], ArrayValue[4], ArrayValue[5], ArrayValue[6], ArrayValue[7],
                ArrayValue[8], ArrayValue[9], ArrayValue[10], ArrayValue[11], ArrayValue[12], ArrayValue[13], ArrayValue[14], ArrayValue[15]);
        }

        private static Vector3[] ReadPoints(ModelRoot Root, int AccessorIndex)
        {
            IList<System.Numerics.Vector3> ListSourcePoint = Root.LogicalAccessors[AccessorIndex].AsVector3Array();
            Vector3[] ArrayPoint = new Vector3[ListSourcePoint.Count];
            for (int P = 0; P < ArrayPoint.Length; P++)
            {
                ArrayPoint[P] = new Vector3(ListSourcePoint[P].X, ListSourcePoint[P].Y, ListSourcePoint[P].Z);
            }

            return ArrayPoint;
        }

        private static uint[] ReadIndices(ModelRoot Root, int AccessorIndex)
        {
            IList<uint> ListSourceIndex = Root.LogicalAccessors[AccessorIndex].AsIndicesArray();
            uint[] ArrayIndex = new uint[ListSourceIndex.Count];
            ListSourceIndex.CopyTo(ArrayIndex, 0);

            return ArrayIndex;
        }
    }
}
