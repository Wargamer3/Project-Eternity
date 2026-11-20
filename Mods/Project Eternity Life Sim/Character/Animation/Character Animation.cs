using System.Collections.Generic;
using ProjectEternity.Core;
using System.Text;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using static ProjectEternity.Core.Characters.Character;
using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Graphics.Importing;

namespace ProjectEternity.GameScreens.LifeSimScreen
{

    public sealed class CharacterAnimation
    {
        private readonly PlayerCharacter Character;

        public LifeSimModel BodyModel;
        public BodySprings BodySprings;
        public float BodyScale = 1f;

        internal CharacterAnimation(PlayerCharacter Character)
        {
            this.Character = Character;

        }

        public void WearSelectedBodyModel(GraphicsDevice Device)
        {
            string Models = Path.Combine("Content", "Life Sim", "Characters", "Models");
            string ModelPath;
            if (string.IsNullOrWhiteSpace(Character.Model3DPath))
            {
                string Racoon = Path.Combine(Models, "Vampire Slayer.glb");
                string Forest = Path.Combine(Models, "Forest Girl.glb");
                if (File.Exists(Racoon))
                {
                    ModelPath = Racoon;
                }
                else
                {
                    ModelPath = Forest;
                }
            }
            else
            {
                if (Path.IsPathRooted(Character.Model3DPath) || Character.Model3DPath.StartsWith("Content" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                    || Character.Model3DPath.StartsWith("Content" + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    ModelPath = Character.Model3DPath;
                }
                else
                {
                    ModelPath = Path.Combine(Models, Character.Model3DPath);
                }
                if (string.IsNullOrEmpty(Path.GetExtension(ModelPath)))
                {
                    ModelPath += ".glb";
                }
            }

            if (!File.Exists(ModelPath))
            {
                throw new FileNotFoundException("Character model was not found.", ModelPath);
            }
            WearBody(Device, ModelPath);
            // The Mixamo body is about as tall as a dungeon doorway. Two thirds leaves headroom.
            BodyScale = 2f / 3f;
        }

        public void WearBody(GraphicsDevice Device, string ModelPath)
        {
            if (BodyModel != null)
            {
                BodyModel.Dispose();
                BodyModel = null;
            }

            BodySprings = null;
            string Folder = Path.Combine("Content", "Life Sim", "Characters", "Animations");
            string[] ArrayClips;
            if (Directory.Exists(Folder))
            {
                ArrayClips = Directory.GetFiles(Folder, "*.fbx", SearchOption.AllDirectories);
            }
            else
            {
                ArrayClips = Array.Empty<string>();
            }
            Array.Sort(ArrayClips, StringComparer.OrdinalIgnoreCase);
            GltfModelImportOptions Import = MixamoGltfImport.CreateOptions(ArrayClips, (Done, Total, Name) => LifeSimLoadScreen.Report("Reading " + Name, Done, Total));
            Import.SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset;
            BodyModel = new LifeSimModel(Device, LifeSimRenderResources.Get(Device).Content, ModelPath, Import);
            BodyModel.CharacterDraw = true;
            BodyModel.Light = LifeSimModelLighting.Character;
            GroundFootprints.Register(BodyModel, ModelPath);
            PlayClip("Idle");
            BodySprings = new BodySprings();
            BodySprings.SourcePath = ModelPath;
            if (Character.DungeonMind != null)
            {
                Character.DungeonMind.RefreshSpellAnimation();
            }
        }

        public void PoseBody(GameTime gameTime)
        {
            if (gameTime == null || Character.Movement.DungeonPose)
            {
                return;
            }

            Vector3 Shift = ChunkOrigin.Near(Character.SharedMapContex.CurrentMapInfo);
            if (BodyModel != null)
            {
                if (BodySprings != null)
                {
                    BodySprings.World = Character.Rendering.GetBodyWorld(Shift);
                    BodySprings.Seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
                }

                BodyModel.Update(gameTime);
                PoseParkourAnimation();
                if (Character.Movement.Parkour != null && Character.Movement.Parkour.IsActive && !Character.Movement.TraversalEquipment.Preparing
                    && Character.Movement.Parkour.Kind == Traversal.LedgeClimb)
                {
                    ParkourLedgeFeet.Apply(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                }
                Character.Movement.Swimming.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.Seating.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.BedRest.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.Pickup.PoseBody(Character);
                if (Character.Movement.HandingItem)
                {
                    Character.Movement.Handover.PoseBody(Character);
                }
                Character.Movement.Locomotion.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.Sneak.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds), Shift, null);
                Character.Movement.Jumping.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.OneHandedMovement.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.TwoHandedMovement.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.ShieldMovement.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.TraversalEquipment.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                FootPlant.Apply(Character, Shift);
                Character.Movement.WallBrace.PoseBody(Character);
                ParkourLedgeFeet.BlendStanding(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                if (BodySprings != null)
                {
                    BodySprings.GatherFurniture(Character);
                    BodySprings.Pose(BodyModel);
                }
                GroundBodyContacts.Update(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
            }

            if (Character.Unit3DModel != null)
            {
                Character.Unit3DModel.Update(gameTime);
            }
        }

        internal static string FindClip(GltfModel Model, string ClipName)
        {
            if (Model == null || string.IsNullOrEmpty(ClipName))
            {
                return null;
            }

            string Loose = null;
            for (int A = 0; A < Model.AnimationNames.Count; A++)
            {
                string Name = Model.AnimationNames[A];
                if (string.Equals(Name, ClipName, StringComparison.OrdinalIgnoreCase))
                {
                    return Name;
                }

                if (Loose == null && IsSameMotion(ClipName, Name))
                {
                    Loose = Name;
                }
            }

            return Loose;
        }

        static bool IsSameMotion(string Wanted, string Name)
        {
            if (string.IsNullOrEmpty(Wanted) || string.IsNullOrEmpty(Name))
            {
                return false;
            }

            if (Wanted.Equals("Idle", StringComparison.OrdinalIgnoreCase))
            {
                return Name.Contains("Idle", StringComparison.OrdinalIgnoreCase) && !Name.Contains("Walk", StringComparison.OrdinalIgnoreCase);
            }

            if (Wanted.Equals("Walking", StringComparison.OrdinalIgnoreCase) || Wanted.Equals("Walk", StringComparison.OrdinalIgnoreCase))
            {
                return Name.Contains("Walk", StringComparison.OrdinalIgnoreCase);
            }

            if (Wanted.Equals("Refuse", StringComparison.OrdinalIgnoreCase))
            {
                return Name.Contains("Refus", StringComparison.OrdinalIgnoreCase) || Name.Contains("Head Shake", StringComparison.OrdinalIgnoreCase)
                    || Name.Contains("Shaking Head", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        internal double BeginDungeonStrikeAnimation()
        {
            string Clip;

            string SelectedString = FindClip(BodyModel, "Standing Melee Attack Horizontal");

            if (SelectedString != null)
            {
                Clip = SelectedString;
            }
            else
            {
                Clip = FindClip(BodyModel, "Strike");
            }
            if (Clip == null)
            {
                PlayClip("Strike");
                return 0d;
            }

            double Duration = BodyModel.AnimationDuration(Clip);
            if (!double.IsFinite(Duration) || Duration <= 0d)
            {
                throw new InvalidDataException("The melee animation must have a positive duration: " + Clip);
            }

            BodyModel.IsLooping = false;
            BodyModel.PlayAnimation(Clip);
            return Duration;
        }

        internal double BeginDungeonSpellAnimation(bool Release)
        {
            string Name;
            if (Release)
            {
                Name = "Standing 1H Magic Attack 01";
            }
            else
            {
                Name = "standing 1H cast spell 01";
            }
            string Clip = FindClip(BodyModel, Name);
            if (Clip == null)
            {
                if (BodyModel != null)
                {
                    string SelectedString2;

                    if (Release)
                    {
                        SelectedString2 = "release";
                    }
                    else
                    {
                        SelectedString2 = "cast";
                    }

                    Character.Logs.AddLog("No dungeon spell " + (SelectedString2) + " animation: " + Name);
                }

                return 0d;
            }

            double Duration = BodyModel.AnimationDuration(Clip);
            if (!double.IsFinite(Duration) || Duration <= 0d)
            {
                throw new InvalidDataException("The spell animation must have a positive duration: " + Clip);
            }

            BodyModel.IsLooping = false;
            BodyModel.PlayAnimation(Clip);
            return Duration;
        }

        internal void EndDungeonActionAnimation()
        {
            if (BodyModel != null)
            {
                BodyModel.IsLooping = true;
            }

            string SelectedClipName;

            if (Character.Movement.MovementSpeed.X * Character.Movement.MovementSpeed.X + Character.Movement.MovementSpeed.Y * Character.Movement.MovementSpeed.Y > 0.0001f)
            {
                SelectedClipName = "Walking";
            }
            else
            {
                SelectedClipName = "Idle";
            }

            PlayClip(SelectedClipName);
        }

        internal void AdvanceDungeonAnimation(GameTime Time)
        {
            if ((Character.DungeonMind != null && Character.DungeonMind.SpellAnimationPlaying == true))
            {
                AdvanceDungeonSpellAnimation(Time.ElapsedGameTime.TotalSeconds);
            }
            else
 if (BodyModel != null)
                {
                    BodyModel.Update(Time);
                }

            if (Character.Unit3DModel != null)
            {
                Character.Unit3DModel.Update(Time);
            }
        }

        internal void AdvanceDungeonSpellAnimation(double Seconds)
        {
            if (BodyModel != null)
            {
                BodyModel.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(Seconds * Character.DungeonMind.SpellAnimationRate)));
            }
        }

        internal void PlayPace(bool Moving, double Strength)
        {
            if (Character.DungeonMind != null && (Character.DungeonMind.StrikeAnimationPlaying || Character.DungeonMind.SpellAnimationPlaying))
            {
                return;
            }

            if (Character.Movement.CurrentPose == Pose.MidAir)
            {
                return;
            }

            if (LandingClipPlaying())
            {
                return;
            }

            string Clip = "Idle";
            if (Character.Movement.OnBike && !Character.Movement.DungeonPose)
            {
                Clip = "Sitting Idle";
            }
            else if (Moving && Strength > 2d)
            {
                Clip = "Locomotion Sprint";
            }
            else if (Moving && Strength > 1.2d)
            {
                Clip = "Locomotion Run";
            }
            else if (Moving)
            {
                Clip = "Locomotion Walk";
            }

            if (BodyModel == null && Moving && !Character.Movement.OnBike)
            {
                Clip = "Walking";
                if (Strength > 1.2d)
                {
                    Clip = "Running";
                }
            }

            PlayClip(Clip);
            if (BodyModel != null)
            {
                BodyModel.IsLooping = true;
            }
        }

        internal void PoseParkourAnimation()
        {
            if (BodyModel == null || Character.Movement.Parkour == null || !Character.Movement.Parkour.IsActive)
            {
                return;
            }

            string Name = Character.Movement.Parkour.AnimationName;
            string Clip = FindClip(BodyModel, Name);
            if (Clip == null)
            {
                return;
            }

            BodyModel.IsLooping = false;
            if (BodyModel.ActiveAnimationName != Clip)
            {
                BodyModel.PlayAnimation(Clip);
            }

            BodyModel.SetAnimationSeconds(BodyModel.AnimationDuration(Clip) * Character.Movement.Parkour.AnimationProgress);
            Character.Movement.TraversalEquipment.PosePreparationBody(Character);
            if (!Character.Movement.TraversalEquipment.Preparing)
            {
                ParkourHandPlant.Apply(Character);
            }
        }

        internal void PlayMotion(string ClipName, bool Loop)
        {
            if (Character.DungeonMind != null && (Character.DungeonMind.StrikeAnimationPlaying || Character.DungeonMind.SpellAnimationPlaying))
            {
                return;
            }

            string Clip = FindClip(BodyModel, ClipName);
            if (Clip == null)
            {
                return;
            }

            BodyModel.IsLooping = Loop;
            if (BodyModel.ActiveAnimationName != Clip)
            {
                BodyModel.PlayAnimation(Clip);
            }
        }

        internal bool LandingClipPlaying()
        {
            if (BodyModel == null || BodyModel.IsLooping)
            {
                return false;
            }

            string Name = BodyModel.ActiveAnimationName;
            if (string.IsNullOrEmpty(Name) || Name.IndexOf("Falling", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            double Duration = BodyModel.AnimationDuration(Name);
            if (!double.IsFinite(Duration) || Duration <= 0d)
            {
                return false;
            }

            return BodyModel.AnimationSeconds < Duration - 0.05d;
        }

        public void PlayClip(string ClipName)
        {
            if ((Character.DungeonMind != null && Character.DungeonMind.StrikeAnimationPlaying == true) || (Character.DungeonMind != null && Character.DungeonMind.SpellAnimationPlaying == true))
            {
                return;
            }

            if (BodyModel != null)
            {
                string Clip = FindClip(BodyModel, ClipName);
                if (Clip == null)
                {
                    int Index = MovementClips.IndexFor(ClipName, BodyModel.AnimationNames.Count);
                    if (Index < 0)
                    {
                        return;
                    }

                    if (Index == MovementClips.Idle)
                    {
                        string SelectedString3 = FindClip(BodyModel, "Idle");

                        if (SelectedString3 != null)
                        {
                            Clip = SelectedString3;
                        }
                        else
                        {
                            Clip = BodyModel.AnimationNames[Index];
                        }
                    }
                    else
                    {
                        Clip = BodyModel.AnimationNames[Index];
                    }
                }

                if (BodyModel.ActiveAnimationName != Clip)
                {
                    BodyModel.PlayAnimation(Clip);
                }

                return;
            }

            if (Character.Unit3DModel == null || string.IsNullOrEmpty(ClipName))
            {
                return;
            }

            if (!Character.Unit3DModel.HasAnimation(ClipName))
            {
                ClipName = "Idle";
            }

            if (!Character.Unit3DModel.HasAnimation(ClipName))
            {
                return;
            }

            Character.Unit3DModel.PlayAnimation(ClipName);
        }
    }
}
