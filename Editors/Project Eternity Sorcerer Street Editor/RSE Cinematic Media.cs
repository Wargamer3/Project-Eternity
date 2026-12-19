using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json.Nodes;
using ProjectEternity.Core.Scene;
using ProjectEternity.Core.Rendering;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public static class RseCinematicMedia
    {
        private const float MetersPerInch = 0.0254f;

        public static CinematicScene LoadScene(string SourcePath, out string PlaybackError, string EffectDirectory = "", string CutsceneModelDirectory = "", string PortraitDirectory = "", string AudioDirectory = "")
        {
            PlaybackError = string.Empty;
            RseCinematic SourceScene = new RseCinematic(SourcePath);
            string MediaDirectory = Path.GetDirectoryName(Path.GetFullPath(SourcePath));
            if (string.IsNullOrEmpty(EffectDirectory))
            {
                string SceneFolder = "Scene " + SourceScene.SceneNumber.ToString("D3", CultureInfo.InvariantCulture);
                EffectDirectory = Path.GetFullPath(Path.Combine("Content", "Animations", "Sorcerer Street", "Cutscenes", SceneFolder));
            }
            if (string.IsNullOrEmpty(CutsceneModelDirectory))
            {
                CutsceneModelDirectory = RseCutsceneModels.GetDefaultDirectory();
            }

            if (string.IsNullOrEmpty(AudioDirectory))
            {
                AudioDirectory = RseStoryBank.GetStoryAudioDirectory();
            }

            if (string.IsNullOrEmpty(PortraitDirectory))
            {
                PortraitDirectory = Path.GetFullPath(Path.Combine("Content", "Animations", "Sorcerer Street", "Dialogue", "Portraits"));
            }

            string MappedImagePath = Path.Combine(MediaDirectory, "Mapped Text.bin");
            RseStoryBank StoryBank = null;
            if (File.Exists(MappedImagePath))
            {
                StoryBank = new RseStoryBank(MappedImagePath);
            }

            Dictionary<string, string> DicModelPath = new Dictionary<string, string>();
            Dictionary<string, HashSet<string>> DicClipNameByModel = new Dictionary<string, HashSet<string>>();
            foreach (KeyValuePair<int, string> SceneObject in SourceScene.DicObjectName)
            {
                string ObjectName = SceneObject.Value;
                string ModelName = SourceScene.DicObjectSourceName[SceneObject.Key];
                bool IsCharacter = ModelName.StartsWith(RseCutsceneModels.CharacterPrefix, StringComparison.OrdinalIgnoreCase);
                if (IsCharacter || ModelName.EndsWith(".rsm", StringComparison.OrdinalIgnoreCase))
                {
                    SceneModel Placement = new SceneModel
                    {
                        Name = ObjectName,
                        ModelPath = RseCutsceneModels.GetObjectModelPath(CutsceneModelDirectory, ModelName),
                        Scale = MetersPerInch,
                        LightingGroup = "Stage"
                    };
                    if (IsCharacter)
                    {
                        Placement.LightingGroup = "Characters";
                    }
                    if (!File.Exists(Placement.ModelPath))
                    {
                        PlaybackError = "Missing model " + Path.GetFileName(Placement.ModelPath);
                        return null;
                    }

                    DicModelPath.Add(ObjectName, Placement.ModelPath);
                    SourceScene.Scene.ListModel.Add(Placement);
                    if (ModelName == "DUMMY_CHARA_109")
                    {
                        string AccessoryPath = RseCutsceneModels.GetCharacterAccessoryPath(CutsceneModelDirectory, RseCutsceneModels.GetCharacterId(ModelName));
                        if (!File.Exists(AccessoryPath))
                        {
                            PlaybackError = "Missing model " + Path.GetFileName(AccessoryPath);
                            return null;
                        }
                        string AccessoryName = ObjectName + " Accessory";
                        SourceScene.Scene.ListModel.Add(new SceneModel
                        {
                            Name = AccessoryName,
                            ModelPath = AccessoryPath,
                            ParentModelName = ObjectName,
                            ParentNodeIndex = 8,
                            Scale = 1,
                            LightingGroup = "Characters",
                            IdleClip = "DATA06_0258"
                        });
                        SourceScene.Scene.ListModelClip.Add(new SceneModelClip
                        {
                            ModelName = AccessoryName,
                            Clip = "DATA06_0258",
                            Frame = 0,
                            EndFrame = 10,
                            BlendFrames = 10,
                            Loop = true
                        });
                    }
                }
            }

            Dictionary<int, SceneAnimation> DicActiveEffect = new Dictionary<int, SceneAnimation>();
            Dictionary<string, Dictionary<int, string>> DicMaterialNameBySlotByModel = new Dictionary<string, Dictionary<int, string>>();
            foreach (RseCinematicCommand Cue in SourceScene.ListResourceCommand)
            {
                string[] ArrayValue = Cue.ArrayValue;
                bool TargetsObject = Cue.Name == "QUAT" || Cue.Name == "MOTION" || Cue.Name == "TEXTURE" || Cue.Name == "OPACITY" || Cue.Name == "MOPA" || Cue.Name == "UVANIM";
                if (TargetsObject && !SourceScene.DicObjectName.ContainsKey(ReadInt(ArrayValue[0])))
                {
                    continue;
                }

                switch (Cue.Name)
                {
                    case "QUAT":
                        string ObjectName = SourceScene.DicObjectName[ReadInt(ArrayValue[0])];
                        float X = ReadFloat(ArrayValue[1]);
                        float Y = ReadFloat(ArrayValue[2]);
                        float Z = -ReadFloat(ArrayValue[3]);
                        float W = ReadFloat(ArrayValue[4]);
                        AddRotation(SourceScene.Scene, Cue.Frame, ObjectName, new Quaternion(X, Y, Z, W));
                        break;

                    case "MOTION":
                        string MotionObjectName = SourceScene.DicObjectName[ReadInt(ArrayValue[0])];
                        int MotionId = ReadInt(ArrayValue[1]);
                        if (MotionId == 1140000)
                        {
                            break;
                        }
                        if (!SourceScene.DicObjectSourceName[ReadInt(ArrayValue[0])].StartsWith("DUMMY_CHARA_", StringComparison.OrdinalIgnoreCase) && !SourceScene.DicMotionName.ContainsKey(MotionId))
                        {
                            break;
                        }

                        if (!DicModelPath.TryGetValue(MotionObjectName, out string MotionModelPath))
                        {
                            PlaybackError = "Missing model for " + MotionObjectName;
                            return null;
                        }

                        if (!DicClipNameByModel.TryGetValue(MotionObjectName, out HashSet<string> SetClipName))
                        {
                            SetClipName = new HashSet<string>(StringComparer.Ordinal);
                            foreach (Animation ExportedClip in ModelRoot.Load(MotionModelPath).LogicalAnimations)
                            {
                                SetClipName.Add(ExportedClip.Name);
                            }

                            DicClipNameByModel.Add(MotionObjectName, SetClipName);
                        }

                        SourceScene.DicMotionName.TryGetValue(MotionId, out string ListedClipName);
                        string ClipName = GetExportedMotionName(MotionId, ListedClipName, SetClipName);
                        if (ClipName == null && ListedClipName != null && IsEmptyMotion(Path.Combine(MediaDirectory, ListedClipName + ".RSA")) && !HasNodeAnimation(MotionModelPath))
                        {
                            break;
                        }
                        if (ClipName == null)
                        {
                            PlaybackError = "Missing motion " + MotionId + " on " + MotionObjectName;
                            return null;
                        }

                        SourceScene.Scene.ListModelClip.Add(new SceneModelClip
                        {
                            Frame = Cue.Frame,
                            ModelName = MotionObjectName,
                            Clip = ClipName,
                            BlendFrames = ReadInt(ArrayValue[2]),
                            Loop = ArrayValue[3].Trim() == "LOOP"
                        });
                        break;

                    case "EFFECT":
                        int GeneratorId = ReadInt(ArrayValue[0]);
                        if (!SourceScene.DicObjectName.TryGetValue(GeneratorId, out string GeneratorName)
                            || !GeneratorName.StartsWith("DUMMY_EFFECT_GENERATOR_", StringComparison.Ordinal))
                        {
                            break;
                        }

                        if (DicActiveEffect.Remove(GeneratorId, out SceneAnimation PreviousEffect))
                        {
                            PreviousEffect.StopFrame = Cue.Frame;
                        }

                        int EffectId = ReadInt(ArrayValue[1]);
                        if (EffectId == -1)
                        {
                            break;
                        }

                        if (!SourceScene.DicEffectName.TryGetValue(EffectId, out string EffectName))
                        {
                            if (EffectId < 700 || EffectId >= 800)
                            {
                                PlaybackError = "Missing effect binding " + EffectId;
                                return null;
                            }

                            EffectName = Path.Combine("data", "EFFECT", "EE_" + EffectId.ToString("D3", CultureInfo.InvariantCulture) + ".RSE");
                        }

                        string EffectAnimationPath = Path.Combine(EffectDirectory, Path.ChangeExtension(EffectName.Replace('\\', Path.DirectorySeparatorChar), ".pea"));
                        if (!File.Exists(EffectAnimationPath))
                        {
                            PlaybackError = "Missing child animation " + EffectAnimationPath;
                            return null;
                        }

                        SceneAnimation EffectCue = new SceneAnimation { Frame = Cue.Frame, Name = GeneratorName, AnimationPath = EffectAnimationPath, LightingGroup = "Effects" };
                        SourceScene.Scene.ListAnimation.Add(EffectCue);
                        DicActiveEffect.Add(GeneratorId, EffectCue);
                        break;

                    case "OPACITY":
                        SourceScene.Scene.ListOpacity.Add(new SceneOpacity
                        {
                            Frame = Cue.Frame,
                            ObjectName = SourceScene.DicObjectName[ReadInt(ArrayValue[0])],
                            Percent = ReadInt(ArrayValue[1])
                        });
                        break;

                    case "MOPA":
                    case "UVANIM":
                        string MaterialModelName = SourceScene.DicObjectName[ReadInt(ArrayValue[0])];
                        if (!DicModelPath.TryGetValue(MaterialModelName, out string MaterialModelPath))
                        {
                            PlaybackError = "Missing model for " + MaterialModelName;
                            return null;
                        }

                        if (!DicMaterialNameBySlotByModel.TryGetValue(MaterialModelName, out Dictionary<int, string> DicMaterialNameBySlot))
                        {
                            DicMaterialNameBySlot = ReadMaterialNameBySlot(MaterialModelPath);
                            DicMaterialNameBySlotByModel.Add(MaterialModelName, DicMaterialNameBySlot);
                        }

                        int MaterialSlot = ReadInt(ArrayValue[1]);
                        if (!DicMaterialNameBySlot.TryGetValue(MaterialSlot, out string MaterialName))
                        {
                            PlaybackError = "Missing material slot " + MaterialSlot + " on " + MaterialModelName;
                            return null;
                        }

                        if (Cue.Name == "MOPA")
                        {
                            SourceScene.Scene.ListOpacity.Add(new SceneOpacity { Frame = Cue.Frame, ObjectName = MaterialModelName, Material = MaterialName, Percent = ReadInt(ArrayValue[2]) });
                        }
                        else
                        {
                            SourceScene.Scene.ListMaterialUv.Add(new SceneMaterialUvKey
                            {
                                Frame = Cue.Frame,
                                ModelName = MaterialModelName,
                                Material = MaterialName,
                                UOffset = ReadFloat(ArrayValue[2]),
                                VOffset = ReadFloat(ArrayValue[3])
                            });
                        }
                        break;

                    case "POLYSET":
                        int PolygonNumber = ReadInt(ArrayValue[0]);
                        SceneOverlay PolygonPlacement = new SceneOverlay
                        {
                            Frame = Cue.Frame,
                            Name = GetOverlayName(PolygonNumber),
                            CenterX = ReadInt(ArrayValue[1]),
                            CenterY = ReadInt(ArrayValue[2]),
                            Width = ReadInt(ArrayValue[3]),
                            Height = ReadInt(ArrayValue[4]),
                            Layer = PolygonNumber
                        };
                        if (PolygonPlacement.Width > 0 && PolygonPlacement.Height > 0)
                        {
                            PolygonPlacement.TexturePath = Path.Combine(MediaDirectory, "Overlays", SourceScene.DicOverlayImageName[PolygonNumber] + ".png");
                            if (!File.Exists(PolygonPlacement.TexturePath))
                            {
                                PlaybackError = "Missing overlay image " + PolygonPlacement.TexturePath;
                                return null;
                            }
                        }

                        SourceScene.Scene.ListOverlay.Add(PolygonPlacement);
                        break;

                    case "POLYOPA":
                        SourceScene.Scene.ListOpacity.Add(new SceneOpacity { Frame = Cue.Frame, ObjectName = GetOverlayName(ReadInt(ArrayValue[0])), Percent = ReadInt(ArrayValue[1]) });
                        break;

                    case "TEXTURE":
                        string TextureModelName = SourceScene.DicObjectSourceName[ReadInt(ArrayValue[0])];
                        if (!TextureModelName.StartsWith("DUMMY_CHARA_", StringComparison.OrdinalIgnoreCase) || TextureModelName == "DUMMY_CHARA_115")
                        {
                            break;
                        }
                        string TextureFolder = Path.Combine(MediaDirectory, "Textures", ArrayValue[1].Trim());
                        if (!Directory.Exists(TextureFolder))
                        {
                            PlaybackError = "Missing texture set " + Path.GetFileName(TextureFolder);
                            return null;
                        }

                        string ObjectNameForTexture = SourceScene.DicObjectName[ReadInt(ArrayValue[0])];
                        HashSet<string> SetTextureMaterial = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (Material ModelMaterial in ModelRoot.Load(DicModelPath[ObjectNameForTexture]).LogicalMaterials)
                        {
                            SetTextureMaterial.Add(ModelMaterial.Name);
                        }
                        int BoundTextureCount = 0;
                        foreach (string TextureFile in Directory.GetFiles(TextureFolder, "*.png"))
                        {
                            if (!SetTextureMaterial.Contains(Path.GetFileName(TextureFile)))
                            {
                                continue;
                            }
                            BoundTextureCount++;
                            SourceScene.Scene.ListTexture.Add(new SceneTexture
                            {
                                Frame = Cue.Frame,
                                ModelName = ObjectNameForTexture,
                                Material = Path.GetFileName(TextureFile),
                                TexturePath = TextureFile
                            });
                        }
                        if (BoundTextureCount == 0)
                        {
                            PlaybackError = "No texture bound to a model material in " + TextureFolder;
                            return null;
                        }
                        break;

                    case "MESSAGE":
                        int MessageNumber = ReadInt(ArrayValue[0]);
                        if (MessageNumber > 0)
                        {
                            if (StoryBank == null)
                            {
                                PlaybackError = "Missing mapped dialogue image";
                                return null;
                            }

                            SceneDialogue Dialogue = StoryBank.ReadDialogue(SourceScene.SceneNumber, MessageNumber, Cue.Frame, AudioDirectory, PortraitDirectory);
                            if (Dialogue == null)
                            {
                                PlaybackError = "Missing mapped dialogue message " + MessageNumber;
                                return null;
                            }

                            SourceScene.Scene.ListDialogue.Add(Dialogue);
                        }
                        break;

                    case "PLIGHT":
                        break;

                    case "PROC":
                        int Procedure = ReadInt(ArrayValue[0]);
                        int ProcedureMode = ReadInt(ArrayValue[1]);
                        if (Procedure == 101 && ProcedureMode >= -1)
                        {
                            SourceScene.Scene.ListShake.Add(new SceneShake
                            {
                                Frame = Cue.Frame,
                                Duration = ProcedureMode,
                                Strength = ReadFloat(ArrayValue[2]) * MetersPerInch
                            });
                            break;
                        }
                        if (Procedure == 102 && ProcedureMode >= 0 && ProcedureMode <= 1)
                        {
                            if (SourceScene.DicObjectName.TryGetValue(ReadInt(ArrayValue[2]), out string FogModelName) && DicModelPath.ContainsKey(FogModelName))
                            {
                                SourceScene.Scene.ListObjectFog.Add(new SceneObjectFog { Frame = Cue.Frame, ModelName = FogModelName, Enabled = ProcedureMode != 0 });
                            }
                            break;
                        }
                        if (Procedure == 104 && ProcedureMode >= 0)
                        {
                            SourceScene.Scene.ListLightingTransition.Add(new SceneLightingTransition { Frame = Cue.Frame, Duration = Math.Max(1, ProcedureMode), LightingGroup = "Stage" });
                            SourceScene.Scene.ListLightingTransition.Add(new SceneLightingTransition { Frame = Cue.Frame, Duration = Math.Max(1, ProcedureMode), LightingGroup = "Characters" });
                            break;
                        }
                        if (Procedure == 105 && ProcedureMode == 9999)
                        {
                            SourceScene.Scene.ListSignalWait.Add(new SceneSignalWait { Frame = Cue.Frame, SignalName = "Stage selection" });
                            break;
                        }
                        if (Procedure == 103)
                        {
                            ModelTransparencyModes TransparencyMode = ModelTransparencyModes.SeparatePasses;
                            switch (ReadInt(ArrayValue[1]))
                            {
                                case 0:
                                    continue;

                                case 1:
                                    TransparencyMode = ModelTransparencyModes.SortedDepthWrite;
                                    break;

                                case 2:
                                    TransparencyMode = ModelTransparencyModes.SortedDepthRead;
                                    break;

                                case 3:
                                    break;

                                default:
                                    PlaybackError = "Unsupported RSE transparency mode " + ArrayValue[1].Trim();
                                    return null;
                            }

                            SourceScene.Scene.ListTransparency.Add(new SceneTransparency { Frame = Cue.Frame, TransparencyMode = TransparencyMode });
                            break;
                        }

                        PlaybackError = "Unsupported RSE procedure " + ArrayValue[0].Trim();
                        return null;

                    default:
                        PlaybackError = "Unsupported RSE cue " + Cue.Name;
                        return null;
                }
            }

            if (SourceScene.DicLightPreset.TryGetValue("MAP", out string StagePreset))
            {
                string StagePresetPath = Path.Combine(MediaDirectory, Path.ChangeExtension(StagePreset, ".LG"));
                if (!File.Exists(StagePresetPath))
                {
                    PlaybackError = "Missing lighting preset " + Path.GetFileName(StagePresetPath);
                    return null;
                }

                RseLighting.Load(SourceScene.Scene, StagePresetPath, "Stage", true);
            }
            if (SourceScene.DicLightPreset.TryGetValue("CHARA", out string CharacterPreset))
            {
                string CharacterPresetPath = Path.Combine(MediaDirectory, Path.ChangeExtension(CharacterPreset, ".LG"));
                if (!File.Exists(CharacterPresetPath))
                {
                    PlaybackError = "Missing lighting preset " + Path.GetFileName(CharacterPresetPath);
                    return null;
                }

                RseLighting.Load(SourceScene.Scene, CharacterPresetPath, "Characters", false);
            }

            if (SourceScene.DicLightPreset.TryGetValue("EFFECT", out string EffectPreset))
            {
                string EffectPresetPath = Path.Combine(MediaDirectory, Path.ChangeExtension(EffectPreset, ".LG"));
                if (!File.Exists(EffectPresetPath))
                {
                    PlaybackError = "Missing lighting preset " + Path.GetFileName(EffectPresetPath);
                    return null;
                }

                RseLighting.Load(SourceScene.Scene, EffectPresetPath, "Effects", false);
            }

            AddPointLightCues(SourceScene);

            if (StoryBank != null)
            {
                PlaybackError = StoryBank.LoadAudio(SourceScene.Scene, SourceScene.SceneNumber, AudioDirectory);
                if (PlaybackError.Length != 0)
                {
                    return null;
                }
            }

            return SourceScene.Scene;
        }

        public static int GetPointLightSlot(string ObjectName)
        {
            const string Prefix = "DUMMY_POINT_LIGHT";
            if (ObjectName.Length == Prefix.Length + 2 && ObjectName.StartsWith(Prefix, StringComparison.Ordinal)
                && int.TryParse(ObjectName.Substring(Prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int SlotIndex)
                && SlotIndex < ScenePointLight.SlotCount)
            {
                return SlotIndex + 1;
            }
            return 0;
        }

        private static void AddPointLightCues(RseCinematic SourceScene)
        {
            foreach (string ObjectName in SourceScene.DicObjectName.Values)
            {
                int Slot = GetPointLightSlot(ObjectName);
                if (Slot == 0)
                {
                    continue;
                }
                foreach (string LightingGroup in new string[] { "Stage", "Characters" })
                {
                    ScenePointLight NodeLight = new ScenePointLight { Slot = Slot, LightingGroup = LightingGroup, PositionNode = ObjectName, Position = "0, 0, 0", Color = "0, 0, 0", Radius = 0 };
                    foreach (ScenePointLight PresetLight in SourceScene.Scene.ListPointLight)
                    {
                        if (PresetLight.Frame == 0 && PresetLight.Slot == Slot && PresetLight.LightingGroup == LightingGroup)
                        {
                            NodeLight.Color = PresetLight.Color;
                            NodeLight.Radius = PresetLight.Radius;
                        }
                    }
                    SourceScene.Scene.ListPointLight.Add(NodeLight);
                }
            }
            foreach (RseCinematicCommand Cue in SourceScene.ListResourceCommand)
            {
                if (Cue.Name != "PLIGHT" || !SourceScene.DicObjectName.TryGetValue(ReadInt(Cue.ArrayValue[0]), out string ObjectName))
                {
                    continue;
                }
                int Slot = GetPointLightSlot(ObjectName);
                if (Slot == 0)
                {
                    continue;
                }
                foreach (string LightingGroup in new string[] { "Stage", "Characters" })
                {
                    SourceScene.Scene.ListPointLight.Add(new ScenePointLight
                    {
                        Frame = Cue.Frame,
                        LightingGroup = LightingGroup,
                        Slot = Slot,
                        PositionNode = ObjectName,
                        Position = "0, 0, 0",
                        Radius = ReadFloat(Cue.ArrayValue[1]),
                        Color = FormattableString.Invariant($"{ReadFloat(Cue.ArrayValue[2])}, {ReadFloat(Cue.ArrayValue[3])}, {ReadFloat(Cue.ArrayValue[4])}")
                    });
                }
            }
        }

        private static bool HasNodeAnimation(string ModelPath)
        {
            foreach (Animation ExportedClip in ModelRoot.Load(ModelPath).LogicalAnimations)
            {
                foreach (AnimationChannel ClipChannel in ExportedClip.Channels)
                {
                    if (ClipChannel.TargetNode != null)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static string GetOverlayName(int PolygonNumber)
        {
            return "Overlay " + PolygonNumber.ToString(CultureInfo.InvariantCulture);
        }

        private static Dictionary<int, string> ReadMaterialNameBySlot(string ModelPath)
        {
            Dictionary<int, string> DicMaterialNameBySlot = new Dictionary<int, string>();
            foreach (Material ModelMaterial in ModelRoot.Load(ModelPath).LogicalMaterials)
            {
                if (ModelMaterial.Extras == null || ModelMaterial.Extras["source"] == null || ModelMaterial.Extras["source"]["culdceptSaga"] == null)
                {
                    continue;
                }

                JsonNode ModelData = ModelMaterial.Extras["source"]["culdceptSaga"]["modelData"];
                if (ModelData != null && ModelData["slot"] != null)
                {
                    DicMaterialNameBySlot.Add(ModelData["slot"].GetValue<int>(), ModelMaterial.Name);
                }
            }

            return DicMaterialNameBySlot;
        }

        private static bool IsEmptyMotion(string MotionPath)
        {
            if (!File.Exists(MotionPath))
            {
                return false;
            }
            byte[] ArrayMotionByte = File.ReadAllBytes(MotionPath);
            return ArrayMotionByte.Length == 32 && BinaryPrimitives.ReadUInt32BigEndian(ArrayMotionByte.AsSpan(0, 4)) == 0x72736100
                && BinaryPrimitives.ReadUInt32BigEndian(ArrayMotionByte.AsSpan(4, 4)) == 1 && BinaryPrimitives.ReadUInt16BigEndian(ArrayMotionByte.AsSpan(8, 2)) == 1
                && BinaryPrimitives.ReadUInt64BigEndian(ArrayMotionByte.AsSpan(24, 8)) == 0;
        }

        public static int GetArchiveMotionSlot(int MotionId, int FirstMotionSlot)
        {
            int MotionNumber = MotionId % 10000;
            if (MotionNumber == 1)
            {
                return FirstMotionSlot;
            }

            if (MotionId / 10000 == 105 && MotionNumber >= 3)
            {
                return FirstMotionSlot + MotionNumber;
            }

            return FirstMotionSlot + 1 + MotionNumber;
        }

        private static string GetExportedMotionName(int MotionId, string ListedClipName, HashSet<string> SetClipName)
        {
            if (!string.IsNullOrEmpty(ListedClipName))
            {
                if (SetClipName.Contains(ListedClipName))
                {
                    return ListedClipName;
                }

                return null;
            }

            int FirstMotionSlot = int.MaxValue;
            string FirstMotionName = null;
            foreach (string ExportedClipName in SetClipName)
            {
                if (string.IsNullOrEmpty(ExportedClipName) || !ExportedClipName.StartsWith("DATA", StringComparison.Ordinal))
                {
                    continue;
                }

                int Separator = ExportedClipName.LastIndexOf('_');
                if (Separator >= 0 && int.TryParse(ExportedClipName.Substring(Separator + 1), out int ArchiveSlot) && ArchiveSlot < FirstMotionSlot)
                {
                    FirstMotionSlot = ArchiveSlot;
                    FirstMotionName = ExportedClipName;
                }
            }

            if (FirstMotionName == null || MotionId % 10000 <= 0)
            {
                return null;
            }

            int SlotStart = FirstMotionName.LastIndexOf('_') + 1;
            string CatalogPrefix = FirstMotionName.Substring(0, SlotStart);
            string SlotFormat = "D" + (FirstMotionName.Length - SlotStart).ToString(CultureInfo.InvariantCulture);
            string ArchiveClipName = CatalogPrefix + GetArchiveMotionSlot(MotionId, FirstMotionSlot).ToString(SlotFormat, CultureInfo.InvariantCulture);
            if (SetClipName.Contains(ArchiveClipName))
            {
                return ArchiveClipName;
            }

            return null;
        }

        private static void AddRotation(CinematicScene Scene, int Frame, string ObjectName, Quaternion Orientation)
        {
            Matrix Rotation = Matrix.CreateFromQuaternion(Quaternion.Normalize(Orientation));
            float Pitch = MathF.Asin(Math.Clamp(-Rotation.M32, -1f, 1f));
            float Yaw = MathF.Atan2(Rotation.M31, Rotation.M33);
            float Roll = MathF.Atan2(Rotation.M12, Rotation.M22);
            Scene.ListRotation.Add(new SceneRotation
            {
                Frame = Frame,
                ObjectName = ObjectName,
                Yaw = MathHelper.ToDegrees(Yaw),
                Pitch = MathHelper.ToDegrees(Pitch),
                Roll = MathHelper.ToDegrees(Roll)
            });
        }

        private static int ReadInt(string Text)
        {
            return int.Parse(Text, CultureInfo.InvariantCulture);
        }

        private static float ReadFloat(string Text)
        {
            return float.Parse(Text, CultureInfo.InvariantCulture);
        }
    }
}
