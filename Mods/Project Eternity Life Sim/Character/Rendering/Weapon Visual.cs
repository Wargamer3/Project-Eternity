using System;
using System.Collections.Generic;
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
        // The weapon file that a creature's strike is named after is made for two hands, which the strike itself doesn't say.
        public bool TakesBothHands;
        // A shield is tied to the arm: the hand doesn't close on the middle of it.
        public bool IsStrapped;

        // Where the models are laid in the right hand they were made with, in the units of that body, and how long a meter is there. A model that is held elsewhere differs from it.
        private const float UsualOffsetX = .23684311f;
        private const float UsualOffsetY = 2.4931726f;
        private const float UsualOffsetZ = .5484252f;
        private const float UsualMeter = 20.880037f;
        // What there is to hold when the model doesn't tell, in meters, then the thinnest and the thickest that a hand closes on.
        private const float UsualHandleRadius = .013f;
        private const float ThinnestHandleRadius = .008f;
        private const float ThickestHandleRadius = .03f;
        // Half as wide as the fingers side by side, in meters.
        private const float HalfHandWidth = .035f;

        GltfModel LastBody;
        NodeInstance Hand;
        private WeaponVisual LeftHandVisual;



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

        public bool IsInRightHand()
        {
            return IsOnBone("RightHand");
        }

        // True for a launcher on the back or on the forearm, which leaves the hands empty.
        public bool IsWorn()
        {
            return !IsOnBone("RightHand") && !IsOnBone("LeftHand");
        }

        // Of what is worn, a launcher that shoots over the shoulder.
        public bool IsOnBack()
        {
            return IsWorn() && !BoneName.EndsWith("ForeArm", StringComparison.Ordinal);
        }

        private bool IsOnBone(string Name)
        {
            return BoneName == Name || BoneName.EndsWith(":" + Name, StringComparison.Ordinal);
        }

        // The same weapon in the left hand, as a mirror shows it. The turns are the ones of the right hand in that mirror.
        public WeaponVisual GetLeftHandVisual()
        {
            if (LeftHandVisual == null)
            {
                LeftHandVisual = Copy();
                LeftHandVisual.BoneName = BoneName.Replace("Right", "Left");
                LeftHandVisual.Pitch = -Pitch;
                LeftHandVisual.Yaw = 180f - Yaw;
                LeftHandVisual.OffsetX = -OffsetX;
            }

            return LeftHandVisual;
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
                TakesBothHands = TakesBothHands,
                IsStrapped = IsStrapped,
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

        // True for what a hand closes on.
        public bool HasHandle()
        {
            return !IsStrapped && !IsWorn();
        }

        public bool IsInLeftHand()
        {
            return IsOnBone("LeftHand");
        }

        // Half as thick as the weapon is where a hand holds it, in the units of the body. Height: along the model from the hand it was made for, in its own units.
        public float GetHandleRadius(LifeSimModel Body, float Height)
        {
            float Meter = Body.GetHandleHand(IsInLeftHand()).GetMeterLength();
            float Radius = 0f;
            if (HasReadModel(Body.GetRenderResources()))
            {
                Radius = GetHandle(Body.GetRenderResources()).GetRadius(Height, HalfHandWidth * Meter / Scale) * Scale;
            }

            if (Radius == 0f)
            {
                Radius = UsualHandleRadius * Meter;
            }

            return MathHelper.Clamp(Radius, ThinnestHandleRadius * Meter, ThickestHandleRadius * Meter);
        }

        public Matrix AttachmentWorld(LifeSimModel Body, Matrix BodyWorld)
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
            Matrix Turned = GetTurn();
            HandleHand HoldingHand = Body.GetHandleHand(IsInLeftHand());
            if (!HasHandle() || !HoldingHand.HasPalm())
            {
                return Turned * Matrix.CreateTranslation(OffsetX, OffsetY, OffsetZ) * Bone * BodyWorld;
            }

            // Hands are of all sizes, and handles too: the weapon lies in the palm of this one.
            System.Numerics.Vector3 Handle = HoldingHand.GetHandlePlace(GetHandleRadius(Body, GetHeldHeight(Body)));
            Matrix Held = Turned * Matrix.CreateTranslation(GetHeldAside(Body)) * Bone;
            Held.Translation += new Vector3(Handle.X, Handle.Y, Handle.Z) - Bone.Translation;
            return Held * BodyWorld;
        }

        // Where along the model the hand that carries it holds it, in its own units.
        public float GetHeldHeight(LifeSimModel Body)
        {
            Vector3 Along = Vector3.Normalize(GetTurn().Up);
            return -Vector3.Dot(GetHeldAside(Body), Along) / Scale;
        }

        private Matrix GetTurn()
        {
            return Matrix.CreateScale(Scale) * Matrix.CreateFromYawPitchRoll(MathHelper.ToRadians(Yaw), MathHelper.ToRadians(Pitch), MathHelper.ToRadians(Roll));
        }

        // How far from the usual place the model is laid, in the frame of the hand.
        private Vector3 GetHeldAside(LifeSimModel Body)
        {
            Vector3 Usual = new Vector3(UsualOffsetX, UsualOffsetY, UsualOffsetZ);
            if (IsInLeftHand())
            {
                Usual.X = -Usual.X;
            }

            return (new Vector3(OffsetX, OffsetY, OffsetZ) - Usual) * Body.GetHandleHand(IsInLeftHand()).GetMeterLength() / UsualMeter;
        }

        public void Draw(GraphicsDevice Device, LifeSimModel Body, Matrix View, Matrix Projection, Matrix BodyWorld)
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

        // Draws a bow whose string is pulled. Fingers: where they hold it, in the units of the model.
        public void DrawPulled(LifeSimRenderResources Resources, Matrix View, Matrix Projection, Matrix World, ModelLight Light, float Opacity, Vector3 Fingers)
        {
            // Every bow in sight is drawn with the same model.
            LifeSimModel Bow = GetModel(Resources);
            BowString.Pull(Bow, new System.Numerics.Vector3(Fingers.X, Fingers.Y, Fingers.Z));
            DrawAt(Resources, View, Projection, World, Light, Opacity);
            BowString.Release(Bow);
        }

        // Draws a flail or a whip, whose chain is where the motion of the hand has it.
        public void DrawSwung(LifeSimRenderResources Resources, Matrix View, Matrix Projection, Matrix World, ModelLight Light, float Opacity, WeaponChainMotion Chains, Weapon Swung)
        {
            // Every one in sight is drawn with the same model.
            LifeSimModel SwungModel = GetModel(Resources);
            Chains.PoseModel(Swung, this, SwungModel, World);
            DrawAt(Resources, View, Projection, World, Light, Opacity);
            SwungModel.Armature.SetPoseTransforms();
        }

        // True for a model with a chain, a cord or a lash that bends.
        public bool HasChain(LifeSimRenderResources Resources)
        {
            return !string.IsNullOrWhiteSpace(ModelPath) && IsGltf() && WeaponTail.HasTail(GetModel(Resources));
        }

        // True for the model of a bow whose string moves.
        public bool HasString(LifeSimRenderResources Resources)
        {
            return IsGltf() && BowString.HasString(GetModel(Resources));
        }

        // The middle of the string of a bow at rest, in the units of the model.
        public Vector3 GetStringMiddle(LifeSimRenderResources Resources)
        {
            System.Numerics.Vector3 Middle = BowString.GetMiddle(GetModel(Resources));
            return new Vector3(Middle.X, Middle.Y, Middle.Z);
        }

        // How long the glTF model is from its lowest point to its tip, in its own units.
        public float GetModelLength(LifeSimRenderResources Resources)
        {
            return GetModel(Resources).GetUnskinnedHeight();
        }

        // The box around the stiff part of the model, in its own units.
        public BoundingBox GetModelBounds(LifeSimRenderResources Resources)
        {
            BoundingBox ModelBounds;
            if (!Resources.DicWeaponBoundsByModelPath.TryGetValue(ModelPath, out ModelBounds))
            {
                ModelBounds = BoundingBox.CreateFromPoints(GetStiffTriangles(Resources));
                Resources.DicWeaponBoundsByModelPath.Add(ModelPath, ModelBounds);
            }

            return ModelBounds;
        }

        // The model is read when it is first drawn. A body that nobody sees doesn't read it to close its hands.
        public bool HasReadModel(LifeSimRenderResources Resources)
        {
            return Resources.DicWeaponModel.ContainsKey(ModelPath) || Resources.DicWeaponFbxModel.ContainsKey(ModelPath);
        }

        public WeaponHandle GetHandle(LifeSimRenderResources Resources)
        {
            WeaponHandle Handle;
            if (!Resources.DicWeaponHandleByModelPath.TryGetValue(ModelPath, out Handle))
            {
                Handle = new WeaponHandle(GetStiffTriangles(Resources));
                Resources.DicWeaponHandleByModelPath.Add(ModelPath, Handle);
            }

            return Handle;
        }

        // The stiff part of the model, three points for each triangle.
        private List<Vector3> GetStiffTriangles(LifeSimRenderResources Resources)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            if (IsGltf())
            {
                BoundingBox Everything = new BoundingBox(new Vector3(float.MinValue), new Vector3(float.MaxValue));
                LifeSimModel Model = GetModel(Resources);
                WeaponTail.Fold(Model);
                Model.CopyBodyContactTriangles(ListPoint, Matrix.Identity, Everything);
                Model.Armature.SetPoseTransforms();
                return ListPoint;
            }

            List<Vector3> ListVertex = new List<Vector3>();
            List<int> ListIndex = new List<int>();
            GetFbxModel(Resources).CollectTriangles(ListVertex, ListIndex);
            foreach (int VertexIndex in ListIndex)
            {
                ListPoint.Add(ListVertex[VertexIndex]);
            }

            return ListPoint;
        }

        // True for a gun whose model has the node where its fire comes out. One that shoots with air or with a spring has none.
        public bool HasMuzzle(LifeSimRenderResources Resources)
        {
            return IsGltf() && FindMuzzle(Resources) != null;
        }

        // The mouth of the barrel in the model, with +Y along the barrel. Its scale is the size of the fire.
        public Matrix GetMuzzle(LifeSimRenderResources Resources)
        {
            System.Numerics.Matrix4x4 Muzzle = FindMuzzle(Resources).ModelMatrix;
            return new Matrix(Muzzle.M11, Muzzle.M12, Muzzle.M13, Muzzle.M14, Muzzle.M21, Muzzle.M22, Muzzle.M23, Muzzle.M24, Muzzle.M31, Muzzle.M32, Muzzle.M33, Muzzle.M34,
                Muzzle.M41, Muzzle.M42, Muzzle.M43, Muzzle.M44);
        }

        private NodeInstance FindMuzzle(LifeSimRenderResources Resources)
        {
            foreach (NodeInstance ActiveNode in GetModel(Resources).Armature.LogicalNodes)
            {
                if (ActiveNode.Name == "Muzzle")
                {
                    return ActiveNode;
                }
            }

            return null;
        }

        private bool IsGltf()
        {
            return Path.GetExtension(ModelPath).Equals(".glb", StringComparison.OrdinalIgnoreCase);
        }

        private LifeSimModel GetModel(LifeSimRenderResources Resources)
        {
            LifeSimModel Model;
            if (!Resources.DicWeaponModel.TryGetValue(ModelPath, out Model))
            {
                string FilePath = Path.Combine("Content", "Life Sim", "Assets", "Models", "Weapons", ModelPath);
                GltfModelImportOptions Options = new GltfModelImportOptions { UseRigidLighting = true, SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset, LoadMaterialMaps = true };
                Model = new LifeSimModel(Resources.Device, Resources.Content, FilePath, Options);
                Model.CharacterDraw = true;
                Resources.DicWeaponModel.Add(ModelPath, Model);
            }

            return Model;
        }

        private FbxModel GetFbxModel(LifeSimRenderResources Resources)
        {
            FbxModel FbxWeapon;
            if (!Resources.DicWeaponFbxModel.TryGetValue(ModelPath, out FbxWeapon))
            {
                FbxWeapon = new FbxModel(Resources.Device, Resources.Content, Path.Combine("Content", "Life Sim", "Assets", "Models", "Weapons", ModelPath));
                Resources.DicWeaponFbxModel.Add(ModelPath, FbxWeapon);
            }

            return FbxWeapon;
        }

        // Below 1, a glTF weapon is drawn in a screen pattern as the body that holds it, and an FBX one is blended at that opacity. 1 draws all of it.
        public void DrawAt(LifeSimRenderResources Resources, Matrix View, Matrix Projection, Matrix World, ModelLight Light, float Opacity)
        {
            if (string.IsNullOrWhiteSpace(ModelPath))
            {
                return;
            }
        
            if (IsGltf())
            {
                LifeSimModel Model = GetModel(Resources);
                Model.Light = Light;
                Model.SetOpacity(Opacity);
                Model.Draw(View, Projection, World);
                return;
            }

            FbxModel FbxWeapon = GetFbxModel(Resources);
            FbxWeapon.Light = Light;
            FbxWeapon.Opacity = Opacity;
            FbxWeapon.Draw(View, Projection, World);
        }

    }
}
