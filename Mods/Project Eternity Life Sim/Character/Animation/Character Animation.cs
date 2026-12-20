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
        // The draw ends at full draw, where the arrow leaves; it then flies to the target at this speed, in units per second.
        const float ArrowSpeed = 60f * PracticeMath.UnitsPerMeter;

        private readonly PlayerCharacter Character;
        private string CombatMotionClip;
        // The weapon whose strike clip plays, shown in hand until the clip ends, such as a bow drawn for a shot.
        private Weapon StrikeClipWeapon;
        private string StrikeClip;
        private bool CombatMotionPaused;
        internal SwingBuiltDoorAction DoorMotion;
        internal bool DoorMotionPlaying => DoorMotion != null;
        private ParkourContactPose ParkourEntryPose;
        // A one-shot clip a step shows until it ends it, such as a refusal or a door being opened.
        private string GestureClip;
        private bool GestureStarting;
        // A hit's reaction waits for the swing that struck it to reach the body, then the flinch plays or the body falls.
        private float ReactionDelaySeconds;
        private string DelayedReactionClip;
        // A landed hit whose sparks wait for the swing to reach the body, as its reaction does.
        private bool HitSparksPending;
        // The arrows of this body's bow Strikes, from the draw until they stop showing.
        public readonly List<ArrowFlight> ListArrowFlight;
        // Set while the body lies downed: the collapse, then the downed idle, pose every bone, so the walking layers leave it alone.
        internal bool Downed;
        // How fast the feet actually crossed the ground, measured between two poses, so the pace clip follows what the body did
        // whether physics, a path or the player moved it.
        private Vector3 MeasuredFeet;
        private MapInfo MeasuredChunk;
        private bool HasMeasuredFeet;
        public float GroundSpeed;
        private bool MovingOnGround;
        private int LadderHips = -1;
        private Vector3 StandingLadderHips;
        internal bool LadderDescending;

        public LifeSimModel BodyModel;
        // A body read in the background; the character goes on without one until it is worn.
        private CharacterBodyLoad PendingBody;
        // The steps of the character's plan whose clips were already read ahead on the worn body.
        private readonly List<AutomatedAction> ListPreparedStep;
        internal bool LoadingBody
        {
            get
            {
                return PendingBody != null;
            }
        }
        public BodySprings BodySprings;
        public float BodyScale = 1f;
        internal DrinkAleAction Drinking;

        internal bool CombatMotionPlaying => BodyModel != null && CombatMotionClip != null && BodyModel.ActiveAnimationName == CombatMotionClip
            && BodyModel.AnimationSeconds < BodyModel.AnimationDuration(CombatMotionClip);

        internal CharacterAnimation(PlayerCharacter Character)
        {
            this.Character = Character;
            ListPreparedStep = new List<AutomatedAction>();
            ListArrowFlight = new List<ArrowFlight>();
        }

        public void WearSelectedBodyModel(GraphicsDevice Device)
        {
            WearBody(Device, GetSelectedBodyPath());
            ScaleBody();
        }

        // Starts reading the selected body in the background. The character wears it a few frames later, once it is read.
        public void LoadSelectedBodyModel(GraphicsDevice Device)
        {
            PendingBody = new CharacterBodyLoad(Device, GetSelectedBodyPath());
        }

        // Starts reading this body in the background. The character wears it a few frames later, once it is read.
        public void LoadBody(GraphicsDevice Device, string ModelPath)
        {
            PendingBody = new CharacterBodyLoad(Device, ModelPath);
        }

        // Each frame: wears the body read in the background once it is ready.
        internal void AdvanceBodyLoad()
        {
            if (PendingBody == null || !PendingBody.AdvanceReading())
            {
                return;
            }

            CharacterBodyLoad ReadBody = PendingBody;
            PendingBody = null;
            Wear(ReadBody.Body, ReadBody.ModelPath);
            ScaleBody();
        }

        string GetSelectedBodyPath()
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
            return ModelPath;
        }

        void ScaleBody()
        {
            float UnskinnedHeight = BodyModel.GetUnskinnedHeight();
            if (UnskinnedHeight > 0f)
            {
                // A model without a skeleton, such as a raw creature export, has no roster height: it stands as tall as its creature's size.
                BodyScale = GetSizeHeight(Character.CreatureSize.GetSize()) / UnskinnedHeight;
            }
            else
            {
                // The roster importer exports a standard standing body at 35.42 model units tall.
                const float RosterReferenceHeight = 35.42f;
                BodyScale = PhysicsManager.CharacterLength / RosterReferenceHeight;
            }
        }

        // The standing height of a creature of this size in world units: a Medium creature is as tall as the physics body,
        // Small and Tiny ones about half and a third of that, and Large, Huge and Gargantuan ones grow with the side of their space, 10, 15 and 20 feet against 5.
        static float GetSizeHeight(CharacterAncestry.CharacterSizes Size)
        {
            switch (Size)
            {
                case CharacterAncestry.CharacterSizes.Tiny:
                    return PhysicsManager.CharacterLength * .3f;

                case CharacterAncestry.CharacterSizes.Small:
                    return PhysicsManager.CharacterLength * .55f;

                case CharacterAncestry.CharacterSizes.Large:
                    return PhysicsManager.CharacterLength * 2f;

                case CharacterAncestry.CharacterSizes.Huge:
                    return PhysicsManager.CharacterLength * 3f;

                case CharacterAncestry.CharacterSizes.Gargantuan:
                    return PhysicsManager.CharacterLength * 4f;

                default:
                    return PhysicsManager.CharacterLength;
            }
        }

        public void WearBody(GraphicsDevice Device, string ModelPath)
        {
            Wear(new LifeSimModel(Device, LifeSimRenderResources.Get(Device).Content, ModelPath, CharacterBodyLoad.CreateImportOptions(Device)), ModelPath);
        }

        void Wear(LifeSimModel Body, string ModelPath)
        {
            if (BodyModel != null)
            {
                BodyModel.Dispose();
                BodyModel = null;
            }

            PendingBody = null;
            BodySprings = null;
            CombatMotionClip = null;
            BodyModel = Body;
            BodyModel.CharacterDraw = true;
            BodyModel.Light = LifeSimModelLighting.Character;
            GroundFootprints.Register(BodyModel, ModelPath);
            // Every body stands, walks, turns and jumps, crouches, vaults and mantles as far as its traversal allows, and holds what it carries:
            // read those clips in the background now, not at their first pose.
            Character.Movement.Locomotion.PrepareClips(BodyModel);
            Character.Movement.Turning.PrepareClips(BodyModel);
            Character.Movement.Jumping.PrepareClips(BodyModel);
            if (Character.Movement.Body.CanCrouch)
            {
                Character.Movement.Sneak.PrepareClips(BodyModel);
            }
            ParkourMotion.PrepareClips(BodyModel, Character.Movement.Body);
            PrepareWeaponClips();
            ListPreparedStep.Clear();
            PlayClip("Idle");
            LadderHips = SeatMotion.Find(BodyModel.Armature.LogicalNodes, "Hips");
            if (LadderHips >= 0)
            {
                if (BodyModel.ActiveAnimationName != null)
                {
                    BodyModel.SetAnimationSeconds(0d);
                }
                System.Numerics.Vector3 Hips = BodyModel.Armature.LogicalNodes[LadderHips].ModelMatrix.Translation;
                StandingLadderHips = new Vector3(Hips.X, Hips.Y, Hips.Z);
            }
            BodySprings = new BodySprings();
            BodySprings.SourcePath = ModelPath;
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

                if (CombatMotionPaused && CombatMotionPlaying)
                {
                    return;
                }

                PlayClipForBodyState(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                double PreviousSeconds = BodyModel.AnimationSeconds;
                BodyModel.Update(gameTime);
                if (LadderDescending && PlayingLadderClip())
                {
                    double Duration = BodyModel.AnimationDuration(BodyModel.ActiveAnimationName);
                    if (Duration > 0d)
                    {
                        double Seconds = (PreviousSeconds - gameTime.ElapsedGameTime.TotalSeconds) % Duration;
                        if (Seconds < 0d)
                        {
                            Seconds += Duration;
                        }
                        BodyModel.SetAnimationSeconds(Seconds);
                    }
                }
                if (CombatMotionPlaying || Downed)
                {
                    return;
                }

                PoseParkourAnimation();
                if (Character.Movement.Parkour != null && Character.Movement.Parkour.IsActive && !Character.Movement.TraversalEquipment.Preparing
                    && Character.Movement.Parkour.Kind == Traversal.LedgeClimb)
                {
                    ParkourLedgeFeet.Apply(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                }
                Character.Movement.Swimming.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.Seating.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                if (Drinking != null && Character.Movement.Seating.Active)
                {
                    Drinking.PoseBody();
                }
                Character.Movement.BedRest.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.Pickup.PoseBody(Character);
                if (Character.Movement.HandingItem)
                {
                    Character.Movement.Handover.PoseBody(Character);
                }
                Character.Movement.Locomotion.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.Sneak.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds), Shift, null);
                Character.Movement.Jumping.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.WallRun.PoseBody(Character);
                Character.Movement.OneHandedMovement.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.TwoHandedMovement.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.ShieldMovement.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.TraversalEquipment.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                FootPlant.Apply(Character, Shift);
                Character.Movement.WallBrace.PoseBody(Character);
                ParkourLedgeFeet.BlendStanding(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                if (DoorMotion != null)
                {
                    DoorMotion.PoseGrip();
                }
                if (BodySprings != null)
                {
                    BodySprings.GatherFurniture(Character);
                    BodySprings.Pose(BodyModel);
                }
                GroundBodyContacts.Update(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
            }

            if (Character.Unit3DModel != null)
            {
                if (BodyModel == null)
                {
                    PlayClipForBodyState(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                }

                Character.Unit3DModel.Update(gameTime);
            }
        }

        bool PlayingLadderClip()
        {
            return Character.Movement.CurrentPose == Pose.Climb && BodyModel != null
                && string.Equals(TraversalController.ClipName(Traversal.Ladder), BodyModel.ActiveAnimationName, StringComparison.OrdinalIgnoreCase);
        }

        internal Vector3 LadderRootOffset()
        {
            if (LadderHips < 0 || !PlayingLadderClip())
            {
                return Vector3.Zero;
            }

            // Physics supplies the climb displacement. Keep the imported hip motion from moving the whole body a second time.
            System.Numerics.Vector3 Hips = BodyModel.Armature.LogicalNodes[LadderHips].ModelMatrix.Translation;
            return StandingLadderHips - new Vector3(Hips.X, Hips.Y, Hips.Z);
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

        internal void PlayCombatMotion(string Clip)
        {
            CombatMotionClip = Clip;
            CombatMotionPaused = false;
            BodyModel.IsLooping = false;
            BodyModel.PlayAnimation(Clip);
        }

        internal void PauseCombatMotion(string Clip, double Seconds)
        {
            if (BodyModel != null && CombatMotionClip == Clip && BodyModel.ActiveAnimationName == Clip)
            {
                CombatMotionPaused = true;
                BodyModel.SetAnimationSeconds(Seconds);
            }
        }

        internal void ResumeCombatMotion(string Clip)
        {
            if (CombatMotionClip == Clip)
            {
                CombatMotionPaused = false;
            }
        }

        internal void EndCombatMotion(string Clip)
        {
            if (CombatMotionClip == Clip)
            {
                CombatMotionClip = null;
                CombatMotionPaused = false;
            }
        }

        public void ReactToCombatHit()
        {
            if (ReactionDelaySeconds > 0f)
            {
                HitSparksPending = true;
            }
            else
            {
                StartHitSparks();
            }

            // A hit that drops the body plays its fall instead of a flinch.
            if (Character.Combat.Incapacitated)
            {
                return;
            }

            string Clip = GetPainFlinchClip();
            if (Clip == null)
            {
                return;
            }

            if (ReactionDelaySeconds > 0f)
            {
                DelayedReactionClip = Clip;
            }
            else
            {
                PlayCombatMotion(Clip);
            }
        }

        // Sparks where the blow lands, at the chest of the body hit.
        private void StartHitSparks()
        {
            if (Character.SharedMapContex == null || Character.SharedMapContex.CurrentMapInfo == null)
            {
                return;
            }

            Vector3 Body = Character.Rendering.GetBodyWorld(ChunkOrigin.Near(Character.SharedMapContex.CurrentMapInfo)).Translation;
            WorldBursts.Add(WorldBursts.StrikeSparks, WorldAnchor.Absolute(Body + new Vector3(0f, 1.1f, 0f)));
        }

        // True while the body still shows a fight's last moments: a swing or a flinch, a reaction that waits for its blow, or the fall of a body that dropped.
        // A clip paused on a contact waits on the fight, not on time, so it does not count.
        internal bool IsShowingCombatMotion()
        {
            if (BodyModel == null)
            {
                return false;
            }

            if (ReactionDelaySeconds > 0f || (CombatMotionPlaying && !CombatMotionPaused))
            {
                return true;
            }

            if (!Character.Combat.Incapacitated)
            {
                return false;
            }

            if (!Downed)
            {
                return true;
            }

            string Collapse = FindClip(BodyModel, "Death Collapse " + GetHandsName());
            return Collapse != null && BodyModel.ActiveAnimationName == Collapse && BodyModel.AnimationSeconds < BodyModel.AnimationDuration(Collapse);
        }

        // The flinch that matches the hands of the held weapon, or the plain flinch when the body has no such variant.
        string GetPainFlinchClip()
        {
            string Clip = null;
            Weapon HeldWeapon = Character.Combat.CurrentWeapon();
            if (HeldWeapon != null && HeldWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                Clip = FindClip(BodyModel, "Pain Flinch Two Handed");
            }
            else if (HeldWeapon != null)
            {
                Clip = FindClip(BodyModel, "Pain Flinch One Handed");
            }

            if (Clip == null)
            {
                Clip = FindClip(BodyModel, "Pain Flinch");
            }

            return Clip;
        }

        // Starts reading, in the background, the clips a fight shows on this body: each weapon's strike, the flinch, the collapse and the downed idle,
        // so none waits for its first pose.
        internal void PrepareCombatClips()
        {
            if (BodyModel == null)
            {
                return;
            }

            BodyModel.PrepareAnimation(GetWeaponStrikeClip(Character.Combat.CurrentWeapon()));
            BodyModel.PrepareAnimation(GetWeaponStrikeClip(Character.Combat.OtherWeapon));
            BodyModel.PrepareAnimation(GetPainFlinchClip());
            BodyModel.PrepareAnimation(FindClip(BodyModel, "Death Collapse " + GetHandsName()));
            BodyModel.PrepareAnimation(FindClip(BodyModel, "Downed Idle"));
        }

        // Starts reading, in the background, the carried weapon's walking and traversal clips, as soon as the body holds it.
        internal void PrepareWeaponClips()
        {
            if (BodyModel == null)
            {
                return;
            }

            Character.Movement.OneHandedMovement.PrepareClips(Character);
            Character.Movement.ShieldMovement.PrepareClips(Character);
            Character.Movement.TwoHandedMovement.PrepareClips(Character);
            Character.Movement.TraversalEquipment.PrepareClips(Character);
        }

        // Holds the body's reaction to the next hit, its flinch or its fall, until the swing reaches it. 0 lets it react at once.
        internal void HoldReactions(float Seconds)
        {
            ReactionDelaySeconds = Seconds;
            DelayedReactionClip = null;
            HitSparksPending = false;
        }

        // Swings a melee weapon or draws a bow and returns the seconds until the blow or the arrow reaches its target. A bow looses an arrow at full draw.
        // A weapon without a clip, such as a crossbow or a sling, or a body without the clip, does not move and returns 0.
        internal float PlayWeaponStrike(Weapon StrikeWeapon, PlayerCharacter Target, bool HitsTarget)
        {
            string Clip = GetWeaponStrikeClip(StrikeWeapon);
            if (Clip == null)
            {
                return 0f;
            }

            PlayCombatMotion(Clip);
            StrikeClipWeapon = StrikeWeapon;
            StrikeClip = Clip;
            if (StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                ListArrowFlight.Add(new ArrowFlight(StrikeWeapon, Target, HitsTarget, Convert.ToSingle(BodyModel.AnimationDuration(Clip)), GetArrowFlightSeconds(Target)));
            }

            return GetWeaponStrikeContactSeconds(StrikeWeapon, Target);
        }

        // Swings or draws at a space with no creature in it, a guessed space. A ranged weapon looses no arrow there.
        internal void PlayWeaponSwingAtSpace(Weapon StrikeWeapon)
        {
            string Clip = GetWeaponStrikeClip(StrikeWeapon);
            if (Clip == null)
            {
                return;
            }

            PlayCombatMotion(Clip);
            StrikeClipWeapon = StrikeWeapon;
            StrikeClip = Clip;
        }

        // The weapons drawn in hand: the one of the strike being played, then the main and other hand's weapons that have a model,
        // one per hand bone, with the shield's hand left to the shield.
        public void CopyShownWeapons(List<Weapon> ListShownWeapon, WeaponVisual Shield)
        {
            ListShownWeapon.Clear();
            if (StrikeClipWeapon != null && CombatMotionPlaying && CombatMotionClip == StrikeClip)
            {
                AddShownWeapon(ListShownWeapon, StrikeClipWeapon, Shield);
            }
            AddShownWeapon(ListShownWeapon, Character.Combat.CurrentWeapon(), Shield);
            AddShownWeapon(ListShownWeapon, Character.Combat.OtherWeapon, Shield);
        }

        static void AddShownWeapon(List<Weapon> ListShownWeapon, Weapon HeldWeapon, WeaponVisual Shield)
        {
            if (HeldWeapon == null || HeldWeapon.Visual == null || string.IsNullOrWhiteSpace(HeldWeapon.Visual.ModelPath) || ListShownWeapon.Contains(HeldWeapon))
            {
                return;
            }
            if (Shield != null && Shield.BoneName == HeldWeapon.Visual.BoneName)
            {
                return;
            }
            foreach (Weapon ShownWeapon in ListShownWeapon)
            {
                if (ShownWeapon.Visual.BoneName == HeldWeapon.Visual.BoneName)
                {
                    return;
                }
            }

            ListShownWeapon.Add(HeldWeapon);
        }

        internal float GetWeaponStrikeContactSeconds(Weapon StrikeWeapon, PlayerCharacter Target)
        {
            // The horizontal swing crosses the target a little before the middle of the clip.
            const float MeleeContactShare = .45f;
            string Clip = GetWeaponStrikeClip(StrikeWeapon);
            if (Clip == null)
            {
                return 0f;
            }

            float ClipSeconds = Convert.ToSingle(BodyModel.AnimationDuration(Clip));
            if (StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                return ClipSeconds + GetArrowFlightSeconds(Target);
            }

            return ClipSeconds * MeleeContactShare;
        }

        // The seconds an arrow loosed now takes to reach the target.
        float GetArrowFlightSeconds(PlayerCharacter Target)
        {
            return CombatFrame.Distance(Character, Target) / ArrowSpeed;
        }

        string GetWeaponStrikeClip(Weapon StrikeWeapon)
        {
            if (StrikeWeapon == null)
            {
                return null;
            }

            if (StrikeWeapon.WeaponType == Weapon.WeaponTypes.Melee)
            {
                return FindClip(BodyModel, "Standing Melee Attack Horizontal");
            }

            // Only bows have a clip. A bestiary strike carries no group, so a ranged one draws a bow too.
            Weapon.WeaponGroups Group = StrikeWeapon.WeaponGroup;
            if (Group == Weapon.WeaponGroups.Crossbow || Group == Weapon.WeaponGroups.Firearm || Group == Weapon.WeaponGroups.Sling || Group == Weapon.WeaponGroups.Dart
                || Group == Weapon.WeaponGroups.Bomb)
            {
                return null;
            }

            return FindClip(BodyModel, "Standing Draw Arrow");
        }

        // One Handed, Two Handed or Unarmed, after the weapon the body holds, to pick the clip variant that matches its hands.
        string GetHandsName()
        {
            Weapon HeldWeapon = Character.Combat.CurrentWeapon();
            if (HeldWeapon == null)
            {
                return "Unarmed";
            }

            if (HeldWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                return "Two Handed";
            }

            return "One Handed";
        }

        internal double BeginRealTimeStrikeAnimation()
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

        internal void EndRealTimeActionAnimation()
        {
            if (BodyModel != null)
            {
                BodyModel.IsLooping = true;
            }
        }

        internal void AdvanceDungeonAnimation(GameTime Time)
        {
            if (BodyModel != null)
            {
                BodyModel.Update(Time);
            }

            if (Character.Unit3DModel != null)
            {
                Character.Unit3DModel.Update(Time);
            }
        }

        internal void BeginParkourAnimation(ParkourMotion Motion)
        {
            ParkourEntryPose = null;
            if (BodyModel != null && (Motion.FenceVault || Motion.WallCatch))
            {
                ParkourEntryPose = new ParkourContactPose(BodyModel.Armature);
            }
        }

        internal void PoseParkourAnimation()
        {
            ParkourMotion Motion = Character.Movement.Parkour;
            if (BodyModel == null || Motion == null || !Motion.IsActive)
            {
                ParkourEntryPose = null;
                return;
            }

            string Name = Motion.AnimationName;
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

            BodyModel.SetAnimationSeconds(BodyModel.AnimationDuration(Clip) * Motion.AnimationProgress);
            Character.Movement.TraversalEquipment.PosePreparationBody(Character);
            if (!Character.Movement.TraversalEquipment.Preparing)
            {
                if (ParkourEntryPose != null && !Character.Movement.TraversalEquipment.Stored)
                {
                    ParkourEntryPose.ApplyEntry(BodyModel.Armature, Motion.AnimationProgress);
                }
                ParkourHandPlant.Apply(Character);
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

        // Shows a one-shot clip until EndGesture, over whatever the body's state would show. Starting the same gesture again restarts it.
        public void BeginGesture(string ClipName)
        {
            GestureClip = ClipName;
            GestureStarting = true;
        }

        public void EndGesture(string ClipName)
        {
            if (GestureClip == ClipName)
            {
                GestureClip = null;
            }
        }

        void AdvanceArrowFlights(float Seconds)
        {
            for (int A = ListArrowFlight.Count - 1; A >= 0; A--)
            {
                ListArrowFlight[A].Advance(Seconds);
                if (ListArrowFlight[A].HasEnded())
                {
                    ListArrowFlight.RemoveAt(A);
                }
            }
        }

        // The one place that picks the body clip each pose. Steps, controllers and input only change the character's state: its pose, seat,
        // bed, gesture, the clip its current step holds, and the ground its feet actually cross. Fight and dungeon strikes and parkour
        // play their own timed clips, so it leaves the body to them while they run.
        public void PlayClipForBodyState(float Seconds)
        {
            MeasureGroundSpeed(Seconds);
            PrepareStepClips();
            AdvanceArrowFlights(Seconds);
            if (ReactionDelaySeconds > 0f)
            {
                ReactionDelaySeconds -= Seconds;
                if (ReactionDelaySeconds <= 0f && HitSparksPending)
                {
                    HitSparksPending = false;
                    StartHitSparks();
                }

                if (ReactionDelaySeconds <= 0f && DelayedReactionClip != null)
                {
                    PlayCombatMotion(DelayedReactionClip);
                    DelayedReactionClip = null;
                }
            }

            if (CombatMotionPlaying || Character.RealTimeAction.StrikeAnimationPlaying)
            {
                return;
            }

            if (Character.Combat.Incapacitated && ReactionDelaySeconds <= 0f)
            {
                PlayDowned();
                return;
            }

            Downed = false;

            if (Character.Movement.Parkour != null && Character.Movement.Parkour.IsActive)
            {
                return;
            }

            if (GestureClip != null)
            {
                PlayGesture();
                return;
            }

            string HeldClip = GetHeldClip();
            if (HeldClip != null)
            {
                PlayLoopingClip(HeldClip);
                return;
            }

            // Otherwise a jump or a fall keeps the clip it left the ground with; the jump layers pose the body in the air.
            if (Character.Movement.CurrentPose == Pose.MidAir || LandingClipPlaying())
            {
                return;
            }

            PlayLoopingClip(GetStateClip());
        }

        // Reads, in the background, the clips of each step newly added to the character's plan, so a step finds them ready when it plays them.
        void PrepareStepClips()
        {
            AIObjective TopObjective = Character.Orders.TopObjective();
            if (BodyModel == null || TopObjective == null)
            {
                return;
            }

            foreach (AutomatedAction PlannedStep in TopObjective.ListRemainingStep)
            {
                if (ListPreparedStep.Contains(PlannedStep))
                {
                    continue;
                }

                if (PlannedStep.PoseNeeded == Pose.Sit || PlannedStep.PoseLeft == Pose.Sit)
                {
                    Character.Movement.Seating.PrepareClips(BodyModel);
                }

                PlannedStep.PrepareClips();
            }

            ListPreparedStep.Clear();
            ListPreparedStep.AddRange(TopObjective.ListRemainingStep);
        }

        void MeasureGroundSpeed(float Seconds)
        {
            MapInfo Chunk = null;
            if (Character.SharedMapContex != null)
            {
                Chunk = Character.SharedMapContex.CurrentMapInfo;
            }

            Vector3 Feet = Character.Position;
            if (Seconds > 0f && HasMeasuredFeet && Chunk == MeasuredChunk)
            {
                float Speed = new Vector2(Feet.X - MeasuredFeet.X, Feet.Y - MeasuredFeet.Y).Length() / Seconds;
                // A teleport is not a stride.
                if (Speed > Character.Movement.BaseMoveSpeed * 8f)
                {
                    Speed = 0f;
                }

                GroundSpeed = Speed;
            }

            MeasuredFeet = Feet;
            MeasuredChunk = Chunk;
            HasMeasuredFeet = true;
            // Starting needs a clear stride and stopping a near halt, so a body easing to a stop does not flicker between walk and idle.
            if (GroundSpeed > .5f)
            {
                MovingOnGround = true;
            }
            else if (GroundSpeed < .25f)
            {
                MovingOnGround = false;
            }
        }

        // The body collapses once when it drops, then lies in the downed idle until it stands again.
        void PlayDowned()
        {
            if (BodyModel == null)
            {
                Downed = true;
                return;
            }

            string Collapse = FindClip(BodyModel, "Death Collapse " + GetHandsName());
            if (!Downed)
            {
                Downed = true;
                if (Collapse != null)
                {
                    BodyModel.IsLooping = false;
                    BodyModel.PlayAnimation(Collapse);
                    return;
                }
            }

            if (Collapse != null && BodyModel.ActiveAnimationName == Collapse && BodyModel.AnimationSeconds < BodyModel.AnimationDuration(Collapse))
            {
                return;
            }

            string DownedIdle = FindClip(BodyModel, "Downed Idle");
            if (DownedIdle != null && BodyModel.ActiveAnimationName != DownedIdle)
            {
                BodyModel.IsLooping = true;
                BodyModel.PlayAnimation(DownedIdle);
            }
        }

        void PlayGesture()
        {
            if (BodyModel == null)
            {
                return;
            }

            string Clip = FindClip(BodyModel, GestureClip);
            if (Clip == null)
            {
                return;
            }

            BodyModel.IsLooping = false;
            if (BodyModel.ActiveAnimationName != Clip)
            {
                BodyModel.PlayAnimation(Clip);
            }
            else if (GestureStarting)
            {
                BodyModel.SetAnimationSeconds(0d);
            }

            GestureStarting = false;
        }

        // The clip the character's current step holds the body in, such as a ladder climb or sleeping, or null.
        string GetHeldClip()
        {
            AIObjective TopObjective = Character.Orders.TopObjective();
            if (TopObjective == null || TopObjective.ListRemainingStep.Count == 0)
            {
                return null;
            }

            return TopObjective.ListRemainingStep[0].HeldClip();
        }

        string GetStateClip()
        {
            CharacterMovement Movement = Character.Movement;
            // The seat motion poses every bone from its own sitting clip while it runs; the clip under it only shows once it lets go.
            if (Movement.Seating.Active && Movement.Seating.Transition)
            {
                return "Idle";
            }

            if (Movement.Seating.Active || Movement.CurrentPose == Pose.Sit || (Movement.OnBike && !Movement.DungeonPose))
            {
                return "Sitting Idle";
            }

            if (Movement.BedRest.Active || Movement.Pickup.Active || Movement.HandingItem || !MovingOnGround)
            {
                return "Idle";
            }

            float Strength = GroundSpeed / MathF.Max(1f, Movement.BaseMoveSpeed * Movement.GroundMovementMultiplier);
            if (BodyModel == null)
            {
                if (Strength > 1.2f)
                {
                    return "Running";
                }

                return "Walking";
            }

            if (Strength > 2f)
            {
                return "Locomotion Sprint";
            }

            if (Strength > 1.2f)
            {
                return "Locomotion Run";
            }

            return "Locomotion Walk";
        }

        void PlayLoopingClip(string ClipName)
        {
            PlayClip(ClipName);
            if (BodyModel != null)
            {
                BodyModel.IsLooping = true;
            }
        }

        // In the game only PlayClipForBodyState, loading and the melee fallback call it; everything else sets state. Tests pose a clip with it.
        internal void PlayClip(string ClipName)
        {
            if (CombatMotionPlaying || Character.RealTimeAction.StrikeAnimationPlaying)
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
