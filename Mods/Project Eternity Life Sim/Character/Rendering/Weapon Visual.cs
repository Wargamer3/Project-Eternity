using System;
using System.IO;
using System.Text.Json.Nodes;
using ProjectEternity.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class WeaponVisual
    {
        public string ModelPath { get; set; } = "";
        public string BoneName { get; set; } = "RightHand";
        public float Scale { get; set; } = 1f;
        public float Pitch { get; set; }
        public float Yaw { get; set; }
        public float Roll { get; set; }
        public float OffsetX { get; set; }
        public float OffsetY { get; set; }
        public float OffsetZ { get; set; }

        GltfModel LastBody;
        NodeInstance Hand;



        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(ModelPath))
            {
                return;
            }
        
            if (string.IsNullOrWhiteSpace(BoneName) || !float.IsFinite(Scale) || Scale <= 0f || !float.IsFinite(Pitch) || !float.IsFinite(Yaw) || !float.IsFinite(Roll) || !float.IsFinite(OffsetX)
                || !float.IsFinite(OffsetY) || !float.IsFinite(OffsetZ))
            {
                throw new InvalidDataException("A weapon visual requires a bone, positive scale and finite transforms.");
            }
        
            string Extension = Path.GetExtension(ModelPath);
            if (Path.IsPathRooted(ModelPath) || (!Extension.Equals(".fbx", StringComparison.OrdinalIgnoreCase) && !Extension.Equals(".glb", StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidDataException("Weapon visuals use an FBX or GLB path relative to Life Sim/Assets/Models/Weapons.");
            }
        
            string Root = Path.GetFullPath(Path.Combine("Content", "Life Sim", "Assets", "Models", "Weapons"));
            string FullPath = Path.GetFullPath(Path.Combine(Root, ModelPath));
            if (!FullPath.StartsWith(Root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Weapon visual path must stay inside Life Sim/Assets/Models/Weapons.");
            }
        }

        public WeaponVisual Copy()
        {
            return new WeaponVisual
            {
                ModelPath = ModelPath,
                BoneName = BoneName,
                Scale = Scale,
                Pitch = Pitch,
                Yaw = Yaw,
                Roll = Roll,
                OffsetX = OffsetX,
                OffsetY = OffsetY,
                OffsetZ = OffsetZ,
            };
        }

        public static WeaponVisual Read(BinaryReader BR)
        {
            if (!BR.ReadBoolean())
            {
                return null;
            }

            WeaponVisual Visual = new WeaponVisual
            {
                ModelPath = BR.ReadString(),
                BoneName = BR.ReadString(),
                Scale = BR.ReadSingle(),
                Pitch = BR.ReadSingle(),
                Yaw = BR.ReadSingle(),
                Roll = BR.ReadSingle(),
                OffsetX = BR.ReadSingle(),
                OffsetY = BR.ReadSingle(),
                OffsetZ = BR.ReadSingle(),
            };
            Visual.Validate();
            return Visual;
        }

        public void Write(BinaryWriter BW)
        {
            Validate();
            BW.Write(ModelPath);
            BW.Write(BoneName);
            BW.Write(Scale);
            BW.Write(Pitch);
            BW.Write(Yaw);
            BW.Write(Roll);
            BW.Write(OffsetX);
            BW.Write(OffsetY);
            BW.Write(OffsetZ);
        }

        public static WeaponVisual LoadModelGrip(string ModelFilePath)
        {
            ModelRoot WeaponModel = ModelRoot.Load(ContentPaths.GetReadPath(ModelFilePath));
            JsonNode Grip = WeaponModel.Extras["weaponGrip"];
            WeaponVisual Visual = new WeaponVisual
            {
                ModelPath = Path.GetFileName(ModelFilePath),
                BoneName = Grip["BoneName"].GetValue<string>(),
                Scale = Grip["Scale"].GetValue<float>(),
                Pitch = Grip["Pitch"].GetValue<float>(),
                Yaw = Grip["Yaw"].GetValue<float>(),
                Roll = Grip["Roll"].GetValue<float>(),
                OffsetX = Grip["OffsetX"].GetValue<float>(),
                OffsetY = Grip["OffsetY"].GetValue<float>(),
                OffsetZ = Grip["OffsetZ"].GetValue<float>(),
            };
            Visual.Validate();
            return Visual;
        }

        public Matrix AttachmentWorld(GltfModel Body, Matrix BodyWorld)
        {
            if (Body == null)
            {
                throw new ArgumentNullException(nameof(Body));
            }
        
            if (LastBody != Body)
            {
                Validate();
                Hand = null;
                foreach (NodeInstance ActiveNode in Body.Armature.LogicalNodes)
                {
                    if (ActiveNode.Name == BoneName || (ActiveNode.Name != null && ActiveNode.Name.EndsWith(":" + BoneName, StringComparison.Ordinal) == true))
                    {
                        Hand = ActiveNode;
                        break;
                    }
                }
        
                if (Hand == null)
                {
                    throw new InvalidDataException("Character skeleton has no weapon attachment bone '" + BoneName + "'.");
                }
        
                LastBody = Body;
            }
        
        
            if (!System.Numerics.Matrix4x4.Decompose(Hand.ModelMatrix, out System.Numerics.Vector3 BoneScale, out System.Numerics.Quaternion BoneRotation, out System.Numerics.Vector3 BonePosition))
            {
                throw new InvalidDataException("Weapon attachment bone has an invalid transform.");
            }
        
            // Imported armatures can contain a unit-conversion scale. The weapon's authored scale is in body model units.
            Matrix Bone = Matrix.CreateFromQuaternion(new Quaternion(BoneRotation.X, BoneRotation.Y, BoneRotation.Z, BoneRotation.W)) * Matrix.CreateTranslation(BonePosition.X, BonePosition.Y,
                BonePosition.Z);
            return Matrix.CreateScale(Scale) * Matrix.CreateFromYawPitchRoll(MathHelper.ToRadians(Yaw), MathHelper.ToRadians(Pitch), MathHelper.ToRadians(Roll)) * Matrix.CreateTranslation(OffsetX,
                OffsetY, OffsetZ) * Bone * BodyWorld;
        }

        public void Draw(GraphicsDevice Device, GltfModel Body, Matrix View, Matrix Projection, Matrix BodyWorld)
        {
            if (string.IsNullOrWhiteSpace(ModelPath))
            {
                return;
            }
        
            DrawAt(LifeSimRenderResources.Get(Device, Body.ModelContent), View, Projection, AttachmentWorld(Body, BodyWorld), Body.Light);
        }

        public void DrawAt(LifeSimRenderResources Resources, Matrix View, Matrix Projection, Matrix World, ModelLight Light)
        {
            DrawAt(Resources, View, Projection, World, Light, 1f);
        }

        // Below 1, a glTF weapon is drawn in a screen pattern as the body that holds it, and an FBX one is blended at that opacity. 1 draws all of it.
        public void DrawAt(LifeSimRenderResources Resources, Matrix View, Matrix Projection, Matrix World, ModelLight Light, float Opacity)
        {
            if (string.IsNullOrWhiteSpace(ModelPath))
            {
                return;
            }
        
            GraphicsDevice Device = Resources.Device;
            if (Path.GetExtension(ModelPath).Equals(".glb", StringComparison.OrdinalIgnoreCase))
            {
                LifeSimModel Model;
                if (!Resources.DicWeaponModel.TryGetValue(ModelPath, out Model))
                {
                    string FilePath = Path.Combine("Content", "Life Sim", "Assets", "Models", "Weapons", ModelPath);
                    Model = new LifeSimModel(Device, Resources.Content, FilePath, new GltfModelImportOptions { UseRigidLighting = true, SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset });
                    Model.CharacterDraw = true;
                    Resources.DicWeaponModel.Add(ModelPath, Model);
                }
                Model.Light = Light;
                Model.SetOpacity(Opacity);
                Model.Draw(View, Projection, World);
                return;
            }
        
        
            FbxModel FbxWeapon;
            if (!Resources.DicWeaponFbxModel.TryGetValue(ModelPath, out FbxWeapon))
            {
                FbxWeapon = new FbxModel(Device, Resources.Content, Path.Combine("Content", "Life Sim", "Assets", "Models", "Weapons", ModelPath));
                Resources.DicWeaponFbxModel.Add(ModelPath, FbxWeapon);
            }
            FbxWeapon.Light = Light;
            FbxWeapon.Opacity = Opacity;
            FbxWeapon.Draw(View, Projection, World);
        }

    }
}
