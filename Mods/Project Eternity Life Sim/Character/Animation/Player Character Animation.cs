using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Graphics.Importing;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class PlayerCharacter
    {
        public void WearSelectedBodyModel(GraphicsDevice Device)
        {
            string Models = Path.Combine("Content", "Life Sim", "Characters", "Models");
            string ModelPath;
            if (string.IsNullOrWhiteSpace(Model3DPath))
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
                if (Path.IsPathRooted(Model3DPath) || Model3DPath.StartsWith("Content" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                    || Model3DPath.StartsWith("Content" + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    ModelPath = Model3DPath;
                }
                else
                {
                    ModelPath = Path.Combine(Models, Model3DPath);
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
            if (DungeonMind != null)
            {
                DungeonMind.RefreshSpellAnimation();
            }
        }

        public void PoseBody(GameTime gameTime)
        {
            if (gameTime == null || DungeonPose || SharedMapContex == null)
            {
                return;
            }

            Vector3 Shift = ChunkOrigin.Near(SharedMapContex.CurrentMapInfo);
            if (BodyModel != null)
            {
                if (BodySprings != null)
                {
                    BodySprings.World = BodyDrawWorld(Shift);
                    BodySprings.Seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
                }

                BodyModel.Update(gameTime);
                PoseParkourAnimation();
                if (Parkour != null && Parkour.IsActive && !TraversalEquipment.Preparing && Parkour.Kind == Traversal.LedgeClimb)
                {
                    ParkourLedgeFeet.Apply(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                }
                Swimming.PoseBody(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Seating.PoseBody(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                BedRest.PoseBody(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Pickup.PoseBody(this);
                if (HandingItem)
                {
                    Handover.PoseBody(this);
                }
                Locomotion.PoseBody(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Sneak.PoseBody(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds), Shift, null);
                Jumping.PoseBody(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                OneHandedMovement.PoseBody(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                TwoHandedMovement.PoseBody(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                ShieldMovement.PoseBody(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                TraversalEquipment.PoseBody(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                FootPlant.Apply(this, Shift);
                WallBrace.PoseBody(this);
                if (BodySprings != null)
                {
                    BodySprings.GatherFurniture(this);
                    BodySprings.Pose(BodyModel);
                }
                GroundBodyContacts.Update(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
            }

            if (Unit3DModel != null)
            {
                Unit3DModel.Update(gameTime);
            }
        }

        internal static string ClipNamed(GltfModel Model, string ClipName)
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

                if (Loose == null && SameMotion(ClipName, Name))
                {
                    Loose = Name;
                }
            }

            return Loose;
        }

        static bool SameMotion(string Wanted, string Name)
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

            string SelectedString = ClipNamed(BodyModel, "Standing Melee Attack Horizontal");

            if (SelectedString != null)
            {
                Clip = SelectedString;
            }
            else
            {
                Clip = ClipNamed(BodyModel, "Strike");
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
            string Clip = ClipNamed(BodyModel, Name);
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

                    Logs.AddLog("No dungeon spell " + (SelectedString2) + " animation: " + Name);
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

            if (MovementSpeed.X * MovementSpeed.X + MovementSpeed.Y * MovementSpeed.Y > 0.0001f)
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
            if ((DungeonMind != null && DungeonMind.SpellAnimationPlaying == true))
            {
                AdvanceDungeonSpellAnimation(Time.ElapsedGameTime.TotalSeconds);
            }
            else
 if (BodyModel != null)
                {
                    BodyModel.Update(Time);
                }

            if (Unit3DModel != null)
            {
                Unit3DModel.Update(Time);
            }
        }

        internal void AdvanceDungeonSpellAnimation(double Seconds)
        {
            if (BodyModel != null)
            {
                BodyModel.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(Seconds * DungeonMind.SpellAnimationRate)));
            }
        }

        void PlayPace(bool Moving, double Strength)
        {
            if (DungeonMind != null && (DungeonMind.StrikeAnimationPlaying || DungeonMind.SpellAnimationPlaying))
            {
                return;
            }

            if (CurrentPose == Pose.MidAir)
            {
                return;
            }

            if (LandingClipPlaying())
            {
                return;
            }

            string Clip = "Idle";
            if (OnBike && !DungeonPose)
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

            if (BodyModel == null && Moving && !OnBike)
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
            if (BodyModel == null || Parkour == null || !Parkour.IsActive)
            {
                return;
            }
        
            string Name = Parkour.AnimationName;
            string Clip = ClipNamed(BodyModel, Name);
            if (Clip == null)
            {
                return;
            }
        
            BodyModel.IsLooping = false;
            if (BodyModel.ActiveAnimationName != Clip)
            {
                BodyModel.PlayAnimation(Clip);
            }
        
            BodyModel.SetAnimationSeconds(BodyModel.AnimationDuration(Clip) * Parkour.AnimationProgress);
            TraversalEquipment.PosePreparationBody(this);
            if (!TraversalEquipment.Preparing)
            {
                ParkourHandPlant.Apply(this);
            }
        }

        internal void PlayMotion(string ClipName, bool Loop)
        {
            if (DungeonMind != null && (DungeonMind.StrikeAnimationPlaying || DungeonMind.SpellAnimationPlaying))
            {
                return;
            }

            string Clip = ClipNamed(BodyModel, ClipName);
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
            if ((DungeonMind != null && DungeonMind.StrikeAnimationPlaying == true) || (DungeonMind != null && DungeonMind.SpellAnimationPlaying == true))
            {
                return;
            }

            if (BodyModel != null)
            {
                string Clip = ClipNamed(BodyModel, ClipName);
                if (Clip == null)
                {
                    int Index = MovementClips.IndexFor(ClipName, BodyModel.AnimationNames.Count);
                    if (Index < 0)
                    {
                        return;
                    }

                    if (Index == MovementClips.Idle)
                    {
                        string SelectedString3 = ClipNamed(BodyModel, "Idle");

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

            if (Unit3DModel == null || string.IsNullOrEmpty(ClipName))
            {
                return;
            }

            if (!Unit3DModel.HasAnimation(ClipName))
            {
                ClipName = "Idle";
            }

            if (!Unit3DModel.HasAnimation(ClipName))
            {
                return;
            }

            Unit3DModel.PlayAnimation(ClipName);
        }

    }
}
