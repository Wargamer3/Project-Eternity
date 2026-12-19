using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Reads the particle systems of a scene's PE_particle_systems: each emitter with its kind, its material, a mesh emitter's mesh, a trail's settings,
    /// its spawn settings, its bursts and its modules, each module made from its "type" with its settings, and each distribution with its baked table
    /// or the particle parameter it reads. An emitter's "sound" is the file of its sound cue, from the scenery file's folder.
    /// </summary>
    public static class SceneryParticleReader
    {
        public static List<SceneryParticleSystemTemplate> CreateSystems(JsonObject SystemsContent, Dictionary<int, SceneryMaterial> DicMaterialByIndex, Dictionary<int, SceneryMesh> DicMeshByIndex,
            string SceneryFolder)
        {
            List<SceneryParticleSystemTemplate> ListSystem = new List<SceneryParticleSystemTemplate>();
            foreach (JsonNode SystemNode in SystemsContent["systems"].AsArray())
            {
                JsonObject SystemContent = SystemNode.AsObject();
                List<SceneryParticleEmitterTemplate> ListEmitter = new List<SceneryParticleEmitterTemplate>();
                foreach (JsonNode EmitterNode in SystemContent["emitters"].AsArray())
                {
                    ListEmitter.Add(CreateEmitter(EmitterNode.AsObject(), DicMaterialByIndex, DicMeshByIndex, SceneryFolder));
                }

                ListSystem.Add(new SceneryParticleSystemTemplate(SystemContent["name"].GetValue<string>(), SystemContent["warmupTime"].GetValue<float>(), ListEmitter));
            }

            return ListSystem;
        }

        private static SceneryParticleEmitterTemplate CreateEmitter(JsonObject EmitterContent, Dictionary<int, SceneryMaterial> DicMaterialByIndex, Dictionary<int, SceneryMesh> DicMeshByIndex,
            string SceneryFolder)
        {
            SceneryMaterial EmitterMaterial = null;
            JsonNode MaterialNode;
            if (EmitterContent.TryGetPropertyValue("material", out MaterialNode))
            {
                EmitterMaterial = DicMaterialByIndex[MaterialNode.GetValue<int>()];
            }

            SceneryParticleEmitterTemplate.EmitterKinds Kind = Enum.Parse<SceneryParticleEmitterTemplate.EmitterKinds>(EmitterContent["kind"].GetValue<string>());
            SceneryMesh EmitterMesh = null;
            bool OverrideMeshMaterial = false;
            JsonNode MeshNode;
            if (EmitterContent.TryGetPropertyValue("mesh", out MeshNode))
            {
                EmitterMesh = DicMeshByIndex[MeshNode.GetValue<int>()];
                OverrideMeshMaterial = GetBool(EmitterContent, "overrideMeshMaterial");
            }

            int TrailTessellationFactor = 0;
            float TrailTessellationStrength = 0f;
            float TrailTextureTile = 1f;
            int TrailMaxParticleCount = 0;
            if (Kind == SceneryParticleEmitterTemplate.EmitterKinds.Trail)
            {
                TrailTessellationFactor = GetInt(EmitterContent, "trailTessellationFactor");
                TrailTessellationStrength = GetFloat(EmitterContent, "trailTessellationStrength");
                TrailTextureTile = GetFloat(EmitterContent, "trailTextureTile");
                TrailMaxParticleCount = GetInt(EmitterContent, "trailMaxParticleCount");
            }

            string SoundFilePath = string.Empty;
            JsonNode SoundNode;
            if (EmitterContent.TryGetPropertyValue("sound", out SoundNode))
            {
                SoundFilePath = Path.GetFullPath(Path.Combine(SceneryFolder, SoundNode.GetValue<string>()));
            }

            List<SceneryParticleBurst> ListBurst = new List<SceneryParticleBurst>();
            foreach (JsonNode BurstNode in EmitterContent["bursts"].AsArray())
            {
                ListBurst.Add(new SceneryParticleBurst(BurstNode["count"].GetValue<int>(), BurstNode["countLow"].GetValue<int>(), BurstNode["time"].GetValue<float>()));
            }

            List<SceneryParticleModule> ListModule = new List<SceneryParticleModule>();
            bool HasMeshRotation = false;
            foreach (JsonNode ModuleNode in EmitterContent["modules"].AsArray())
            {
                ListModule.Add(CreateModule(ModuleNode.AsObject()));
                string ModuleType = ModuleNode["type"].GetValue<string>();
                if (ModuleType == "MeshRotation" || ModuleType == "MeshRotationRate")
                {
                    HasMeshRotation = true;
                }
            }

            return new SceneryParticleEmitterTemplate(EmitterContent["name"].GetValue<string>(), Kind, EmitterMaterial, EmitterMesh, OverrideMeshMaterial, TrailTessellationFactor,
                TrailTessellationStrength, TrailTextureTile, TrailMaxParticleCount,
                Enum.Parse<SceneryParticleEmitterTemplate.ScreenAlignments>(EmitterContent["screenAlignment"].GetValue<string>()),
                Enum.Parse<SceneryParticleEmitterTemplate.LockAxes>(EmitterContent["lockAxis"].GetValue<string>()), GetBool(EmitterContent, "useLocalSpace"), SoundFilePath,
                GetFloat(EmitterContent, "duration"), GetFloat(EmitterContent, "durationLow"), GetBool(EmitterContent, "useDurationRange"), GetFloat(EmitterContent, "delay"),
                GetInt(EmitterContent, "loops"), CreateDistribution(EmitterContent, "spawnRate"), ListBurst, GetInt(EmitterContent, "subImagesHorizontal"),
                GetInt(EmitterContent, "subImagesVertical"), Enum.Parse<SceneryParticleEmitterTemplate.SubImageMethods>(EmitterContent["subImageMethod"].GetValue<string>()),
                GetFloat(EmitterContent, "randomImageTime"), GetInt(EmitterContent, "maxDrawCount"), GetInt(EmitterContent, "moduleVectorCount"), ListModule, HasMeshRotation);
        }

        private static SceneryParticleModule CreateModule(JsonObject ModuleContent)
        {
            switch (ModuleContent["type"].GetValue<string>())
            {
                case "Lifetime":
                    return new SceneryParticleLifetimeModule(CreateDistribution(ModuleContent, "lifetime"));

                case "Size":
                    return new SceneryParticleSizeModule(CreateDistribution(ModuleContent, "startSize"));

                case "Velocity":
                    return new SceneryParticleVelocityModule(CreateDistribution(ModuleContent, "startVelocity"), CreateDistribution(ModuleContent, "startVelocityRadial"),
                        GetBool(ModuleContent, "inWorldSpace"));

                case "Acceleration":
                    return new SceneryParticleAccelerationModule(CreateDistribution(ModuleContent, "acceleration"), GetInt(ModuleContent, "moduleVectorIndex"));

                case "AccelerationOverLifetime":
                    return new SceneryParticleAccelerationOverLifetimeModule(CreateDistribution(ModuleContent, "accelerationOverLife"));

                case "VelocityOverLifetime":
                    return new SceneryParticleVelocityOverLifetimeModule(CreateDistribution(ModuleContent, "velocityOverLife"), GetBool(ModuleContent, "absolute"));

                case "ColorOverLife":
                    return new SceneryParticleColorOverLifeModule(CreateDistribution(ModuleContent, "colorOverLife"), CreateDistribution(ModuleContent, "alphaOverLife"),
                        GetBool(ModuleContent, "clampAlpha"));

                case "SizeMultiply":
                    return new SceneryParticleSizeMultiplyModule(CreateDistribution(ModuleContent, "multiplier"), GetBool(ModuleContent, "byVelocity"), GetBool(ModuleContent, "multiplyX"),
                        GetBool(ModuleContent, "multiplyY"), GetBool(ModuleContent, "multiplyZ"));

                case "Rotation":
                    return new SceneryParticleRotationModule(CreateDistribution(ModuleContent, "startRotation"));

                case "RotationRate":
                    return new SceneryParticleRotationRateModule(CreateDistribution(ModuleContent, "startRotationRate"));

                case "SubImage":
                    return new SceneryParticleSubImageModule(CreateDistribution(ModuleContent, "subImageIndex"));

                case "Location":
                    return new SceneryParticleLocationModule(CreateDistribution(ModuleContent, "startLocation"));

                case "LocationCylinder":
                    return new SceneryParticleLocationCylinderModule(GetBool(ModuleContent, "positiveX"), GetBool(ModuleContent, "positiveY"), GetBool(ModuleContent, "positiveZ"),
                        GetBool(ModuleContent, "negativeX"), GetBool(ModuleContent, "negativeY"), GetBool(ModuleContent, "negativeZ"), GetBool(ModuleContent, "surfaceOnly"),
                        GetBool(ModuleContent, "velocity"), CreateDistribution(ModuleContent, "velocityScale"), CreateDistribution(ModuleContent, "startLocation"),
                        CreateDistribution(ModuleContent, "startRadius"), CreateDistribution(ModuleContent, "startHeight"), GetInt(ModuleContent, "heightAxis"),
                        GetBool(ModuleContent, "radialVelocity"));

                case "MeshRotation":
                    return new SceneryParticleMeshRotationModule(CreateDistribution(ModuleContent, "startRotation"));

                case "MeshRotationRate":
                    return new SceneryParticleMeshRotationRateModule(CreateDistribution(ModuleContent, "startRotationRate"));

                case "ColorScaleOverLife":
                    return new SceneryParticleColorScaleOverLifeModule(CreateDistribution(ModuleContent, "colorScaleOverLife"), CreateDistribution(ModuleContent, "alphaScaleOverLife"),
                        GetBool(ModuleContent, "emitterTime"));

                case "VelocityInheritParent":
                    return new SceneryParticleVelocityInheritParentModule(CreateDistribution(ModuleContent, "scale"));

                case "LocationSphere":
                    return new SceneryParticleLocationSphereModule(GetBool(ModuleContent, "positiveX"), GetBool(ModuleContent, "positiveY"), GetBool(ModuleContent, "positiveZ"),
                        GetBool(ModuleContent, "negativeX"), GetBool(ModuleContent, "negativeY"), GetBool(ModuleContent, "negativeZ"), GetBool(ModuleContent, "surfaceOnly"),
                        GetBool(ModuleContent, "velocity"), CreateDistribution(ModuleContent, "velocityScale"), CreateDistribution(ModuleContent, "startLocation"),
                        CreateDistribution(ModuleContent, "startRadius"));

                default:
                    return new SceneryParticleLocationEmitterModule(ModuleContent["sourceEmitter"].GetValue<string>(), GetBool(ModuleContent, "sequential"),
                        GetBool(ModuleContent, "inheritSourceVelocity"), GetFloat(ModuleContent, "inheritSourceVelocityScale"), GetBool(ModuleContent, "inheritSourceRotation"),
                        GetFloat(ModuleContent, "inheritSourceRotationScale"));
            }
        }

        private static SceneryParticleDistribution CreateDistribution(JsonObject OwnerContent, string PropertyName)
        {
            JsonObject DistributionContent = OwnerContent[PropertyName].AsObject();
            JsonArray TableContent = DistributionContent["table"].AsArray();
            float[] ArrayTable = new float[TableContent.Count];
            for (int T = 0; T < ArrayTable.Length; T++)
            {
                ArrayTable[T] = TableContent[T].GetValue<float>();
            }

            SceneryParticleParameterMapping Parameter = null;
            JsonNode ParameterNode;
            if (DistributionContent.TryGetPropertyValue("parameter", out ParameterNode))
            {
                Parameter = CreateParameter(ParameterNode.AsObject());
            }

            return new SceneryParticleDistribution(ArrayTable, Enum.Parse<SceneryParticleDistribution.Operations>(DistributionContent["operation"].GetValue<string>()),
                GetInt(DistributionContent, "valueCount"), GetInt(DistributionContent, "elementCount"), GetInt(DistributionContent, "chunkSize"),
                GetFloat(DistributionContent, "timeScale"), GetFloat(DistributionContent, "startTime"), Parameter);
        }

        private static SceneryParticleParameterMapping CreateParameter(JsonObject ParameterContent)
        {
            JsonArray ModesContent = ParameterContent["modes"].AsArray();
            SceneryParticleParameterMapping.Modes[] ArrayMode = new SceneryParticleParameterMapping.Modes[ModesContent.Count];
            for (int M = 0; M < ArrayMode.Length; M++)
            {
                ArrayMode[M] = Enum.Parse<SceneryParticleParameterMapping.Modes>(ModesContent[M].GetValue<string>());
            }

            return new SceneryParticleParameterMapping(ParameterContent["name"].GetValue<string>(), ArrayMode, GetVector(ParameterContent, "minInput"), GetVector(ParameterContent, "maxInput"),
                GetVector(ParameterContent, "minOutput"), GetVector(ParameterContent, "maxOutput"), GetVector(ParameterContent, "constant"));
        }

        private static Vector3 GetVector(JsonObject OwnerContent, string PropertyName)
        {
            JsonArray VectorContent = OwnerContent[PropertyName].AsArray();
            return new Vector3(VectorContent[0].GetValue<float>(), VectorContent[1].GetValue<float>(), VectorContent[2].GetValue<float>());
        }

        private static bool GetBool(JsonObject OwnerContent, string PropertyName)
        {
            return OwnerContent[PropertyName].GetValue<bool>();
        }

        private static int GetInt(JsonObject OwnerContent, string PropertyName)
        {
            return OwnerContent[PropertyName].GetValue<int>();
        }

        private static float GetFloat(JsonObject OwnerContent, string PropertyName)
        {
            return OwnerContent[PropertyName].GetValue<float>();
        }
    }
}
