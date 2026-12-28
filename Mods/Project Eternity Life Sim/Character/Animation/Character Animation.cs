using System.Collections.Generic;
using ProjectEternity.Core;
using System.Text;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Scene;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using static ProjectEternity.Core.Characters.Character;
using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Graphics.Importing;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{

    public sealed class CharacterAnimation
    {
        // A motion eases into the next one that fast, and a body that was already on the ground settles more slowly.
        private const float TransitionSeconds = .2f;
        // How long a body that moves on still shows the recoil from a blow.
        private const double ShownRecoilSeconds = .35d;
        private const float GroundTransitionSeconds = .55f;
        private const float ReleaseTransitionSeconds = .4f;
        private const float CrouchTransitionSeconds = .25f;
        private const string CatchClipName = "Catch One Handed";
        private const string CombatIdleClipName = "Combat Idle";
        private const float CreatureStartingSpeed = 10f;
        private const float CreatureClipDelaySeconds = .1f;
        private const string WhirlClipName = "Sling Shot";
        // How close to its back a foe is caught from behind: 50 degrees on each side.
        private const float BehindCosine = .64f;
        private const string ShieldBlockClipPrefix = "Shield Block ";
        // Each ends with the hands of the body.
        private static readonly List<string> ListTurnClipName = new List<string>
            { "Turn Over ", "Crawl ", "Turn Back ", "Cover High Enter ", "Cover Low Enter ", "Lunge ", "Ambush ", "Caught From Behind " };

        private readonly PlayerCharacter Character;
        private string CombatMotionClip;
        // The clip of the last recoil from a blow: a flinch, a stagger or a blow taken on the shield.
        private string RecoilClip;
        // When the playing combat motion gives the body back, which is before the end of a clip with a long recovery.
        private double CombatMotionEndSeconds;
        // The pose the body left when its motion last changed in a fight or a scene ended, eased into the new one. Null when there is none to ease.
        private MotionTransition CombatTransition;
        private bool WasCrouching;
        // The side the body faced when it was last posed, in radians around the vertical.
        private float PosedYaw;
        // The weapon whose strike clip plays, shown in hand until the clip ends, such as a bow drawn for a shot.
        private Weapon StrikeClipWeapon;
        private string StrikeClip;
        private bool CombatMotionPaused;
        // Where the combat clip stands while an action fight times it (ActionFighter), in seconds. Negative when it plays on its own.
        private double ActionClipSeconds = -1d;
        internal SwingBuiltDoorAction DoorMotion;
        internal bool DoorMotionPlaying => DoorMotion != null;
        private ParkourContactPose ParkourEntryPose;
        // A one-shot clip a step shows until it ends it, such as a refusal or a door being opened.
        private string GestureClip;
        private bool GestureStarting;
        // The blow that reaches the body next comes from a foe that holds it from behind.
        private bool IsCaughtFromBehind;
        // A hit's reaction waits for the swing that struck it to reach the body, then the flinch plays or the body falls.
        private float ReactionDelaySeconds;
        private string DelayedReactionClip;
        // How high the sparks of a hit are above the ground.
        private const float SparksMeters = 1.1f;
        // A landed hit whose sparks wait for the swing to reach the body, as its reaction does.
        private bool HitSparksPending;
        public readonly CharacterProjectiles Projectiles;
        public readonly CharacterSpellEffects SpellEffects;
        private readonly CharacterLastingEffects LastingEffects;
        public readonly HangingWeaponMotion HangingWeapon;
        public readonly BowDrawMotion BowDraw;
        public readonly SecondWeaponMotion SecondWeapon;
        private readonly ActionGuardPose GuardPose;
        private readonly ActionFootwork Footwork;
        // Set while the body lies downed: the collapse, then the downed idle, pose every bone, so the walking layers leave it alone.
        internal bool Downed;
        public readonly ProneMotion ProneBody;
        public readonly GrappleHoldMotion GrappleHold;
        public readonly LeapMotion Leap;
        public readonly CrawlMotion Crawl;
        public readonly SlideMotion Slide;
        public readonly RollMotion Roll;
        public readonly BellyRollMotion BellyRoll;
        public readonly CoverMotion Cover;
        public readonly WallHoldMotion WallHold;
        public readonly ClimbMotion Climb;
        public readonly BeamMotion Beam;
        public readonly FlyingPoseMotion FlyingPose;
        public readonly ConditionIdleMotion ConditionIdle;
        // The way a push still has to move the drawn body, null when it stands at its place.
        private ForcedSlide PushedSlide;
        // How fast the feet actually crossed the ground, measured between two poses, so the pace clip follows what the body did
        // whether physics, a path or the player moved it.
        private Vector3 MeasuredFeet;
        private MapInfo MeasuredChunk;
        private bool HasMeasuredFeet;
        public float GroundSpeed;
        private float PreviousSpeed;
        private bool MovingOnGround;
        private readonly CreatureBalance Balance;
        // The clip its state asks for since a moment, while it still plays another. Null when they are the same.
        private string NextCreatureClip;
        private float NextCreatureClipSeconds;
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
        // The face of the worn body; null when its model has no shapes for one.
        private CharacterFace Face;
        public float BodyScale = 1f;
        // The other bodies of an army that moves as one. Null for anybody else.
        public BodyTroop Troop;
        internal DrinkAleAction Drinking;

        internal bool CombatMotionPlaying => BodyModel != null && CombatMotionClip != null && BodyModel.ActiveAnimationName == CombatMotionClip
            && BodyModel.AnimationSeconds < CombatMotionEndSeconds;
        // The combat clip still poses the body for the frame that goes past the end of the motion.
        public bool CombatClipOwnsPose
        {
            get
            {
                return BodyModel != null && CombatMotionClip != null && BodyModel.ActiveAnimationName == CombatMotionClip;
            }
        }

        // A fight holds the whole body: a combat clip, the downed or the prone body on the ground, a grapple or a condition. The walking layers leave it alone.
        public bool FightOwnsPose
        {
            get
            {
                bool IsOnGround = Downed || ProneBody.OwnsPose() || Crawl.OwnsPose();
                return CombatClipOwnsPose || IsOnGround || GrappleHold.OwnsPose() || ConditionIdle.OwnsPose() || Cover.OwnsPose() || WallHold.OwnsPose() || Climb.OwnsPose()
                    || Beam.OwnsPose();
            }
        }

        internal CharacterAnimation(PlayerCharacter Character)
        {
            this.Character = Character;
            ProneBody = new ProneMotion(Character);
            GrappleHold = new GrappleHoldMotion(Character);
            Leap = new LeapMotion(Character);
            Crawl = new CrawlMotion(Character);
            Slide = new SlideMotion(Character);
            Roll = new RollMotion(Character);
            BellyRoll = new BellyRollMotion(Character);
            Cover = new CoverMotion(Character);
            WallHold = new WallHoldMotion(Character);
            Climb = new ClimbMotion(Character);
            Beam = new BeamMotion(Character);
            Balance = new CreatureBalance();
            FlyingPose = new FlyingPoseMotion(Character);
            ConditionIdle = new ConditionIdleMotion(Character);
            Projectiles = new CharacterProjectiles(Character);
            SpellEffects = new CharacterSpellEffects(Character);
            LastingEffects = new CharacterLastingEffects(Character);
            HangingWeapon = new HangingWeaponMotion(Character, false);
            BowDraw = new BowDrawMotion(Character);
            SecondWeapon = new SecondWeaponMotion(Character);
            GuardPose = new ActionGuardPose(Character);
            Footwork = new ActionFootwork(Character);
            ListPreparedStep = new List<AutomatedAction>();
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
                BodyScale = GetSizeHeight(GetDrawnSize()) / UnskinnedHeight;
            }
            else
            {
                // The roster importer exports a standard standing body at 35.42 model units tall.
                const float RosterReferenceHeight = 35.42f;
                if (!HasHumanSkeleton() || Character.Combat.IsIncarnate)
                {
                    // The body of a creature is exported as a Medium one of its shape, long or tall, and serves creatures of every size. A being is as big as its size
                    // says, even in the shape of a person.
                    BodyScale = GetSizeHeight(GetDrawnSize()) / RosterReferenceHeight;
                    return;
                }

                BodyScale = PhysicsManager.CharacterLength / RosterReferenceHeight;
                // It is drawn at the height of its own size, and grows from there with the spells that make it bigger.
                CharacterAncestry.CharacterSizes OwnSize = Character.CreatureSize.GetOwnSize();
                BodyScale *= GetSizeHeight(Character.ActiveSpells.GetGrownSize(OwnSize)) / GetSizeHeight(OwnSize);
            }
        }

        // The size its body is drawn at: its own, or that of one of the bodies of an army.
        private CharacterAncestry.CharacterSizes GetDrawnSize()
        {
            if (Troop != null)
            {
                return Troop.MemberSize;
            }

            return Character.CreatureSize.GetSize();
        }

        // False for the body of a creature of another shape. It has no feet to plant and no hands to pose or to fill, so it only plays its clips.
        public bool HasHumanSkeleton()
        {
            return LadderHips >= 0;
        }

        // The body the character wears takes its new size. One still being read takes it once the character wears it.
        public void RefreshBodySize()
        {
            if (BodyModel != null)
            {
                ScaleBody();
            }
        }

        // How tall the character stands, as it is drawn: a person is as tall as anybody whatever its size, and grows with the spells that make it bigger. A creature, and a
        // battle form, are as tall as their size.
        public float GetStandingHeight()
        {
            if (Character.BattleForm.HasSize() || BodyModel == null || !HasHumanSkeleton() || Character.Combat.IsIncarnate)
            {
                return GetSizeHeight(Character.CreatureSize.GetSize());
            }

            CharacterAncestry.CharacterSizes OwnSize = Character.CreatureSize.GetOwnSize();
            return PhysicsManager.CharacterLength * GetSizeHeight(Character.ActiveSpells.GetGrownSize(OwnSize)) / GetSizeHeight(OwnSize);
        }

        // The standing height of a creature of this size in world units: a Medium creature is as tall as the physics body,
        // Small and Tiny ones about half and a third of that, and Large, Huge and Gargantuan ones grow with the side of their space, 10, 15 and 20 feet against 5.
        public static float GetSizeHeight(CharacterAncestry.CharacterSizes Size)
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
            CombatTransition = null;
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
            Face = null;
            NamedMorphMesh FaceMesh = CharacterFace.GetFaceMesh(BodyModel);
            if (FaceMesh != null)
            {
                Face = new CharacterFace(BodyModel, FaceMesh);
            }
        }

        public void PoseBody(GameTime gameTime)
        {
            if (gameTime == null || Character.SceneHold != null)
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

                if (CombatMotionClip != null && !CombatMotionPlaying)
                {
                    EndCombatMotion(CombatMotionClip);
                }

                Roll.EndOnFeet();
                Cover.CutClip();
                EaseCrouch();
                PlayClipForBodyState(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                PosedYaw = ThirdPersonRig.YawOf(Character.RotationMatrix);
                double PreviousSeconds = BodyModel.AnimationSeconds;
                if (ActionClipSeconds >= 0d && CombatMotionPlaying)
                {
                    BodyModel.SetAnimationSeconds(Math.Min(ActionClipSeconds, CombatMotionEndSeconds));
                }
                else
                {
                    BodyModel.Update(gameTime);
                }
                if (!HasHumanSkeleton())
                {
                    float StepSpeed = Math.Max(GroundSpeed / BodyScale, Balance.GetSteppingSpeed());
                    CreatureSteps.FollowGround(BodyModel, PreviousSeconds, gameTime.ElapsedGameTime.TotalSeconds, StepSpeed);
                    Footfalls.FollowClip(Character, PreviousSeconds);
                    Leap.PoseClip();
                    EaseCombatTransition(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    if (!Character.Combat.Incapacitated && !ProneBody.IsOnGround())
                    {
                        Balance.PoseBody(BodyModel.Armature);
                    }

                    return;
                }

                Leap.PoseClip();
                Slide.PoseClip(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Roll.PoseClip(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                BellyRoll.PoseClip(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Crawl.PoseClip(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Cover.PoseClip(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Climb.PoseClip();
                Beam.PoseClip();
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
                if (FightOwnsPose)
                {
                    Character.Movement.ShieldMovement.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    SecondWeapon.PoseBody(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    GrappleHold.PoseGrip(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    GuardPose.FollowBlow();
                    EaseCombatTransition(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    Climb.PoseLimbs(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    PoseFootwork(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    PoseSprings();
                    PoseFace(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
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
                if (!FlyingPose.OwnsPose())
                {
                    Character.Movement.Jumping.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                }
                Character.Movement.WallRun.PoseBody(Character);
                Character.Movement.OneHandedMovement.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.TwoHandedMovement.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Character.Movement.ShieldMovement.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                SecondWeapon.PoseBody(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                GuardPose.PoseBody(BodyModel, GetHandsName(), Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Footwork.LeaveGround();
                Character.Movement.TraversalEquipment.PoseBody(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                FootPlant.Apply(Character, Shift);
                Character.Movement.WallBrace.PoseBody(Character);
                ParkourLedgeFeet.BlendStanding(Character, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                EaseCombatTransition(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                if (DoorMotion != null)
                {
                    DoorMotion.PoseGrip();
                }
                PoseSprings();
                PoseFace(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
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

        // The hair and the clothes follow the pose the body just took.
        private void PoseSprings()
        {
            if (BodySprings != null)
            {
                BodySprings.GatherFurniture(Character);
                BodySprings.Pose(BodyModel);
            }
        }

        // The eyes and the mouth move over the pose the body just took: the eyes of someone asleep or knocked out stay closed.
        public void PoseFace(float Seconds)
        {
            if (Face == null)
            {
                return;
            }

            BedMotion BedRest = Character.Movement.BedRest;
            bool Asleep = BedRest.Active && !BedRest.Waking && BedRest.Progress >= 1f;
            bool EyesClosed = Asleep || Character.Combat.Incapacitated;
            if (Character.SceneHold != null)
            {
                Face.PoseScene(Character.SceneHold.Face, Character.SceneHold.SceneWorld, EyesClosed);
            }
            else
            {
                Face.PoseLife(Seconds, Character.Speech, EyesClosed);
            }
        }

        // The body leaves the pose it shows, and the side it faces in it, for another motion.
        public void StartCombatTransition()
        {
            float Seconds = TransitionSeconds;
            if (Downed)
            {
                Seconds = GroundTransitionSeconds;
            }

            StartCombatTransition(Seconds);
        }

        // Into the clip. A downed body takes its time, whatever it does next.
        private void StartCombatTransition(string Clip)
        {
            float Seconds = MotionEase.GetSeconds(Clip);
            if (Downed)
            {
                Seconds = GroundTransitionSeconds;
            }

            StartCombatTransition(Seconds);
        }

        public void StartCombatTransition(float Seconds)
        {
            Balance.StandStraight(BodyModel.Armature);
            CombatTransition = new MotionTransition(BodyModel.Armature, PosedYaw - ThirdPersonRig.YawOf(Character.RotationMatrix), Seconds);
        }

        // The character goes on from the pose a scene left it in.
        internal void EndScenePose()
        {
            PosedYaw = ThirdPersonRig.YawOf(Character.RotationMatrix);
            StartCombatTransition();
        }

        // The legs of a crouched body move on their own (SneakMotion): the step they were in goes on into the one that follows, down and up.
        private void EaseCrouch()
        {
            bool IsCrouching = Character.Movement.Sneak.Active || SneakMotion.IsCrouched(Character);
            if (IsCrouching != WasCrouching && !FightOwnsPose && HasHumanSkeleton())
            {
                StartCombatTransition(CrouchTransitionSeconds);
            }

            WasCrouching = IsCrouching;
        }

        private void EaseCombatTransition(float Seconds)
        {
            if (CombatTransition == null)
            {
                return;
            }

            // The body keeps the pose it leaves until the clip it goes to has been read.
            if (!BodyModel.HasReadAnimation(BodyModel.ActiveAnimationName))
            {
                Seconds = 0f;
            }

            CombatTransition.PoseBody(Seconds);
            if (CombatTransition.IsOver())
            {
                CombatTransition = null;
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
            PlayCombatMotion(Clip, BodyModel.AnimationDuration(Clip));
        }

        // EndSeconds: when the body goes back to what it was doing, in seconds of the clip. The clip can be shorter on some bodies, as on those of the creatures: it ends the motion.
        private void PlayCombatMotion(string Clip, double EndSeconds)
        {
            StartCombatTransition(Clip);
            CombatMotionClip = Clip;
            CombatMotionEndSeconds = Math.Min(EndSeconds, BodyModel.AnimationDuration(Clip));
            CombatMotionPaused = false;
            ActionClipSeconds = -1d;
            SecondWeapon.EndMotion();
            BodyModel.IsLooping = false;
            BodyModel.PlayAnimation(Clip);
        }

        // Holds the body in a looping clip of a fight, as the guard of a prone body.
        public void HoldFightClip(string Clip)
        {
            if (BodyModel.ActiveAnimationName != Clip)
            {
                StartCombatTransition(Clip);
                BodyModel.PlayAnimation(Clip);
            }

            BodyModel.IsLooping = true;
        }

        public bool IsPlayingCombatClip(string Clip)
        {
            return CombatMotionPlaying && CombatMotionClip == Clip;
        }

        internal void PauseCombatMotion(string Clip, double Seconds)
        {
            if (BodyModel != null && CombatMotionClip == Clip && BodyModel.ActiveAnimationName == Clip)
            {
                CombatMotionPaused = true;
                BodyModel.SetAnimationSeconds(Seconds);
            }
        }

        // An attack of an action fight, posed by SetActionClipSeconds until LetActionClipPlay. A body without the clip makes the usual one of the weapon.
        public void PlayActionAttack(Weapon AttackWeapon, string ClipName)
        {
            string Clip = FindClip(BodyModel, ClipName);
            if (Clip == null)
            {
                Clip = GetWeaponStrikeClip(AttackWeapon, null);
            }

            if (Clip == null)
            {
                return;
            }

            PlayCombatMotion(Clip);
            StrikeClipWeapon = AttackWeapon;
            StrikeClip = Clip;
            SecondWeapon.BeginMotion(AttackWeapon);
        }

        // The blow of an action fight carries the body forward: its feet stay on the ground.
        private void PoseFootwork(float Seconds)
        {
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (Encounter == null || !Encounter.RealTime || !CombatClipOwnsPose || CombatMotionClip != StrikeClip)
            {
                Footwork.LeaveGround();
                return;
            }

            Footwork.PoseLegs(BodyModel.Armature, Seconds);
        }

        // A motion of an action fight that keeps the weapon as it is held, as a dodge. False for a body without the clip.
        public bool PlayActionMotion(string ClipName)
        {
            string Clip = FindClip(BodyModel, ClipName);
            if (Clip == null)
            {
                return false;
            }

            PlayCombatMotion(Clip);
            return true;
        }

        public void SetActionClipSeconds(double Seconds)
        {
            ActionClipSeconds = Seconds;
        }

        public void LetActionClipPlay()
        {
            ActionClipSeconds = -1d;
        }

        // The body goes back to its legs, before the end of the clip it was playing. The recoil from a blow shows for a moment first.
        public void EndActionMotion()
        {
            if (CombatMotionClip == null || (CombatMotionClip == RecoilClip && BodyModel.AnimationSeconds < ShownRecoilSeconds))
            {
                return;
            }

            EndCombatMotion(CombatMotionClip);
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
                if (BodyModel != null && BodyModel.ActiveAnimationName == Clip)
                {
                    StartCombatTransition();
                }

                CombatMotionClip = null;
                CombatMotionPaused = false;
            }
        }

        // EaseSeconds: how long the body takes to get from its pose to what it does next.
        public void EndCombatMotion(string Clip, float EaseSeconds)
        {
            if (IsPlayingCombatClip(Clip))
            {
                EndCombatMotion(Clip);
                CombatTransition.SetDuration(EaseSeconds);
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

            Flinch();
        }

        // True while the body makes a motion of its own in a fight, as a swing, rather than recoiling from a blow.
        public bool IsMakingCombatMotion()
        {
            return CombatMotionPlaying && CombatMotionClip != RecoilClip;
        }

        private bool IsInRealTimeFight()
        {
            return Character.Combat.CombatEncounter != null && Character.Combat.CombatEncounter.RealTime;
        }

        // In real time the blows of several creatures cross: one that lands doesn't stop the motion the body it hits is making.
        private bool KeepsOwnMotion()
        {
            return IsInRealTimeFight() && IsMakingCombatMotion();
        }

        private void PlayRecoil(string Clip)
        {
            RecoilClip = Clip;
            PlayCombatMotion(Clip);
        }

        // The body recoils from damage, as that of a spell, or from what takes it by surprise.
        public void Flinch()
        {
            if (KeepsOwnMotion())
            {
                return;
            }

            // A hit that drops the body plays its fall instead of a flinch, and one a shield blocks already shook the body.
            if (Character.Combat.Incapacitated || (CombatMotionPlaying && CombatMotionClip.StartsWith(ShieldBlockClipPrefix, StringComparison.Ordinal)))
            {
                return;
            }

            string Clip = GetPainFlinchClip();
            IsCaughtFromBehind = false;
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
                PlayRecoil(Clip);
            }
        }

        // A blow shakes the whole of a body without a human skeleton, whatever it is doing. The flinches show it on the others.
        public void TakeBlow(float PushYaw, float Strength)
        {
            Balance.TakeBlow(PushYaw, ThirdPersonRig.YawOf(Character.RotationMatrix), Strength);
        }

        // The body is thrown off its balance and steps back. One on the ground is only shaken.
        public void Stagger()
        {
            if (Character.Combat.Incapacitated || KeepsOwnMotion())
            {
                return;
            }

            string Clip = FindClip(BodyModel, "Heavy Stagger " + GetHandsName());
            if (Clip == null || ProneBody.IsOnGround() || Character.Combat.Prone)
            {
                Flinch();
                return;
            }

            PlayRecoil(Clip);
        }

        // The shield takes a blow: the body braces and gives way behind it.
        public void BlockWithShield()
        {
            string Clip = FindClip(BodyModel, ShieldBlockClipPrefix + GetHandsName());
            if (Clip == null || Character.Combat.Incapacitated || ProneBody.IsOnGround() || KeepsOwnMotion())
            {
                return;
            }

            PlayRecoil(Clip);
        }

        // The body stops a blow with its shield, or else with what it holds. Sparks fly where they meet when the blow is turned aside.
        public void MeetBlow(bool IsTurnedAside)
        {
            BlowEffects.ShowGuard(Character, IsTurnedAside);
            if (Character.Combat.HasShield)
            {
                BlockWithShield();
            }
            else if (!Character.Combat.Incapacitated)
            {
                string Clip = FindClip(BodyModel, "Parry " + GetHandsName());
                if (Clip != null)
                {
                    PlayRecoil(Clip);
                }
            }

            if (IsTurnedAside)
            {
                StartHitSparks();
            }
        }

        // The body was moved by force from the place given, in the world, and staggers from there to where it stands now.
        public void SlideFrom(Vector3 PreviousPlace)
        {
            if (BodyModel == null)
            {
                return;
            }

            PushedSlide = new ForcedSlide(PreviousPlace - GetWorldPlace());
            if (JumpMotion.UsesGroundBody(Character) && Character.Movement.CurrentPose != Pose.MidAir)
            {
                Stagger();
            }
        }

        // Where the creature stands in the world, without what its drawing adds.
        public Vector3 GetWorldPlace()
        {
            return ChunkOrigin.ModelWorld(Character.Position, ChunkOrigin.Near(CombatFrame.FrameOf(Character)));
        }

        // From where the creature stands to where its body is drawn, while a push still moves it or while it leans on the wall that covers it.
        public Vector3 GetSlideOffset()
        {
            if (PushedSlide == null)
            {
                return Cover.GetOffset();
            }

            return PushedSlide.GetOffset() + Cover.GetOffset();
        }

        // Sparks where the blow lands, at the chest of the body hit.
        private void StartHitSparks()
        {
            if (Character.SharedMapContex == null || Character.SharedMapContex.CurrentMapInfo == null)
            {
                return;
            }

            Vector3 Body = Character.Rendering.GetBodyWorld(ChunkOrigin.Near(Character.SharedMapContex.CurrentMapInfo)).Translation;
            WorldBursts.Add(WorldBursts.StrikeSparks, WorldAnchor.Absolute(Body + Vector3.Up * (SparksMeters * PracticeMath.UnitsPerMeter)));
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
            if (ProneBody.IsOnGround())
            {
                return FindClip(BodyModel, "Prone Flinch " + GetHandsName());
            }

            if (IsCaughtFromBehind)
            {
                return FindClip(BodyModel, "Caught From Behind " + GetHandsName());
            }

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

            PrepareStrikeClips(Character.Combat.UnarmedAttack);
            foreach (Weapon HeldWeapon in FightRoll.WeaponsOf(Character))
            {
                PrepareStrikeClips(HeldWeapon);
            }

            BodyModel.PrepareAnimation(GetPainFlinchClip());
            BodyModel.PrepareAnimation(FindClip(BodyModel, "Death Collapse " + GetHandsName()));
            BodyModel.PrepareAnimation(FindClip(BodyModel, "Downed Idle"));
            BodyModel.PrepareAnimation(FindClip(BodyModel, CombatIdleClipName));
            BodyModel.PrepareAnimation(FindClip(BodyModel, "Fall Prone " + GetHandsName()));
            BodyModel.PrepareAnimation(FindClip(BodyModel, "Prone " + GetHandsName()));
            BodyModel.PrepareAnimation(FindClip(BodyModel, "Strike Down " + GetHandsName()));
            BodyModel.PrepareAnimation(FindClip(BodyModel, "Heavy Stagger " + GetHandsName()));
            if (IsInRealTimeFight())
            {
                PrepareActionClips();
            }
            else
            {
                PrepareTurnClips();
            }

            BodyModel.PrepareAnimation(FindClip(BodyModel, "Grabbed " + GetHandsName()));
            Leap.PrepareClips();
            if (Character.Combat.HasShield)
            {
                BodyModel.PrepareAnimation(FindClip(BodyModel, ShieldBlockClipPrefix + GetHandsName()));
            }
            if (Character.Combat.HasAnySpellcastingSource())
            {
                foreach (SpellCastMotion CastMotion in SpellCastMotion.ArrayMotion)
                {
                    BodyModel.PrepareAnimation(FindClip(BodyModel, CastMotion.ClipName));
                }
            }
        }

        // What the body does in a fight with turns only: it crawls, takes cover against a wall, lunges and comes from behind, or is caught that way.
        private void PrepareTurnClips()
        {
            foreach (string ClipName in ListTurnClipName)
            {
                BodyModel.PrepareAnimation(FindClip(BodyModel, ClipName + GetHandsName()));
            }
        }

        // What the body does in an action fight only: the attacks it chains, its dodges, its guard and its parry.
        private void PrepareActionClips()
        {
            foreach (ActionAttack ChainedAttack in ActionMoveset.GetChain(ActionMoveset.GetWeapon(Character), Character.Combat.HasShield))
            {
                BodyModel.PrepareAnimation(FindClip(BodyModel, ChainedAttack.ClipName));
            }

            foreach (string DodgeClipName in ActionDodge.GetClipNames(GetHandsName()))
            {
                BodyModel.PrepareAnimation(FindClip(BodyModel, DodgeClipName));
            }

            BodyModel.PrepareAnimation(FindClip(BodyModel, ActionGuardPose.GuardClipPrefix + GetHandsName()));
            BodyModel.PrepareAnimation(FindClip(BodyModel, ActionGuardPose.RaisedFistsClipPrefix + GetHandsName()));
            BodyModel.PrepareAnimation(FindClip(BodyModel, "Parry " + GetHandsName()));
        }

        private void PrepareStrikeClips(Weapon StrikeWeapon)
        {
            BodyModel.PrepareAnimation(GetWeaponStrikeClip(StrikeWeapon, null));
            if (StrikeWeapon != null && StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                BodyModel.PrepareAnimation(RangedStrikeMotion.GetMotion(StrikeWeapon).ReloadClipName);
            }
        }

        // Starts reading, in the background, the carried weapon's walking and traversal clips, as soon as the body holds it, and the roar of a rage, which can come as a fight
        // starts.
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
            if (Character.Combat.HasClassActions)
            {
                BodyModel.PrepareAnimation(FindClip(BodyModel, SpellCastMotion.GetBattleCry(GetHandsName()).ClipName));
            }
        }

        // Holds the body's reaction to the next hit, its flinch or its fall, until the swing reaches it. 0 lets it react at once.
        internal void HoldReactions(float Seconds)
        {
            ReactionDelaySeconds = Seconds;
            DelayedReactionClip = null;
            HitSparksPending = false;
        }

        // Makes the motion of a spell and returns the seconds until the spell leaves the hands. A body without the clip does not move and returns 0.
        public float PlaySpellCast(SpellCastMotion Motion)
        {
            if (ProneBody.IsOnGround())
            {
                Motion = SpellCastMotion.GetProneMotion(GetHandsName());
            }

            string Clip = FindClip(BodyModel, Motion.ClipName);
            if (Clip == null)
            {
                return 0f;
            }

            PlayCombatMotion(Clip, Motion.EndSeconds);
            return Motion.ReleaseSeconds;
        }

        // Makes the motion of a maneuver and returns the seconds until it reaches its target. A body without the clip does not move and returns 0.
        public float PlayManeuver(ManeuverMotion Motion)
        {
            string HandsName = GetHandsName();
            if (Motion == ManeuverMotion.StandUp)
            {
                if (!ProneBody.Rise(HandsName))
                {
                    return 0f;
                }

                return Motion.GetContactSeconds(HandsName);
            }

            if (ProneBody.IsOnGround())
            {
                MeleeStrikeMotion ProneReach = MeleeStrikeMotion.GetProneReach(HandsName);
                PlayCombatMotion(FindClip(BodyModel, ProneReach.ClipName));
                return ProneReach.ContactSeconds;
            }

            string Clip = FindClip(BodyModel, Motion.GetClipName(HandsName));
            if (Clip == null)
            {
                return 0f;
            }

            PlayCombatMotion(Clip);
            return Motion.GetContactSeconds(HandsName);
        }

        // The hand took hold of its target: the maneuver ends there, and the hold goes on.
        public void KeepManeuverGrip(ManeuverMotion Motion)
        {
            if (Motion.GripSeconds > 0f && CombatMotionPlaying && CombatMotionClip == Motion.GetClipName(GetHandsName()))
            {
                CombatMotionEndSeconds = Motion.GripSeconds;
            }
        }

        // The hand lets go: the body steps back as at the end of the maneuver that took hold. False when it walks away instead.
        private bool ReleaseGrip()
        {
            string Clip = FindClip(BodyModel, ManeuverMotion.Grapple.GetClipName(GetHandsName()));
            if (Clip == null || Character.Movement.Locomotion.Speed > 0f)
            {
                return false;
            }

            PlayCombatMotion(Clip);
            BodyModel.SetAnimationSeconds(ManeuverMotion.Grapple.GripSeconds);
            return true;
        }

        // The maneuver stops on its target while its user chooses what it does there. ResumeManeuver lets it go on.
        public void HoldManeuver()
        {
            if (CombatMotionPlaying)
            {
                CombatMotionPaused = true;
            }
        }

        public void ResumeManeuver()
        {
            CombatMotionPaused = false;
        }

        // Swings a melee weapon, shoots or throws, and returns the seconds until the blow or what flies from it reaches the target. A body without the clip does not move
        // and returns 0.
        internal float PlayWeaponStrike(Weapon StrikeWeapon, PlayerCharacter Target, bool HitsTarget)
        {
            float ContactSeconds = GetWeaponStrikeContactSeconds(StrikeWeapon, Target);
            if (!PlayStrikeClip(StrikeWeapon, Target))
            {
                return 0f;
            }

            if (StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                RangedStrikeMotion Motion = RangedStrikeMotion.GetMotion(StrikeWeapon);
                StrikeProjectile Projectile = Motion.GetProjectile(StrikeWeapon);
                if (Projectile != null)
                {
                    Projectiles.Launch(StrikeWeapon, Projectile, Target, HitsTarget, GetReleaseSeconds(Motion));
                }
            }
            else if (Target != null)
            {
                Target.Animation.IsCaughtFromBehind = HitsTarget && GetMeleeMotion(StrikeWeapon, Target).CatchesFromBehind();
            }

            return ContactSeconds;
        }

        // Swings or shoots at a space with no creature in it, a guessed space. A shot sends nothing there; what is thrown flies there with ThrowWeaponAtPoint.
        internal void PlayWeaponSwingAtSpace(Weapon StrikeWeapon)
        {
            PlayStrikeClip(StrikeWeapon, null);
        }

        // Target: the creature struck, null when there is none in the space struck. False for a body without the clip.
        private bool PlayStrikeClip(Weapon StrikeWeapon, PlayerCharacter Target)
        {
            string Clip = GetWeaponStrikeClip(StrikeWeapon, Target);
            if (Clip == null)
            {
                return false;
            }

            if (StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                RangedStrikeMotion Motion = RangedStrikeMotion.GetMotion(StrikeWeapon);
                PlayRangedClip(Motion, Clip);
                BlowEffects.ShowSwing(Character, StrikeWeapon, GetReleaseSeconds(Motion));
                Projectiles.Fire(StrikeWeapon, GetReleaseSeconds(Motion));
            }
            else
            {
                PlayMeleeClip(GetMeleeMotion(StrikeWeapon, Target), Clip);
                BlowEffects.ShowSwing(Character, StrikeWeapon, GetWeaponStrikeContactSeconds(StrikeWeapon, Target));
            }

            StrikeClipWeapon = StrikeWeapon;
            StrikeClip = Clip;
            SecondWeapon.BeginMotion(StrikeWeapon);
            return true;
        }

        private void PlayMeleeClip(MeleeStrikeMotion Motion, string Clip)
        {
            PlayCombatMotion(Clip);
            if (Motion.StartSeconds > 0f)
            {
                Leap.BringDownWeapon();
                BodyModel.SetAnimationSeconds(Motion.StartSeconds);
            }
        }

        private void PlayRangedClip(RangedStrikeMotion Motion, string Clip)
        {
            if (ProneBody.IsOnGround())
            {
                PlayCombatMotion(Clip);
                return;
            }

            PlayCombatMotion(Clip, Motion.EndSeconds);
        }

        // Throws a weapon that comes back later, or sends it on from where its last Strike left it, and returns the seconds until it reaches the target.
        // Distance: from where the weapon is to the target. A body without a model does not throw and returns 0.
        public float ThrowReturningWeapon(Weapon ThrownWeapon, PlayerCharacter Target, float Distance, bool HitsTarget)
        {
            if (BodyModel == null)
            {
                return 0f;
            }

            return Projectiles.LaunchReturningWeapon(ThrownWeapon, Target, Distance, HitsTarget, PlayThrowClip(ThrownWeapon));
        }

        // Throws a weapon at a point with no creature on it, in absolute space, and returns the seconds until it gets there. A body without a model does not throw and returns 0.
        public float ThrowWeaponAtPoint(Weapon ThrownWeapon, Vector3 AbsolutePoint, float Distance)
        {
            if (BodyModel == null)
            {
                return 0f;
            }

            return Projectiles.LaunchWeaponAtPoint(ThrownWeapon, AbsolutePoint, Distance, PlayThrowClip(ThrownWeapon));
        }

        // The seconds until the hand lets the weapon go: 0 for one that is already out of the hand, and for a body without the clip.
        private float PlayThrowClip(Weapon ThrownWeapon)
        {
            BodyModel.PrepareAnimation(CatchClipName);
            if (Projectiles.IsAtTarget(ThrownWeapon))
            {
                return 0f;
            }

            RangedStrikeMotion Motion = RangedStrikeMotion.GetThrow(ThrownWeapon);
            string Clip = GetRangedClip(Motion);
            if (Clip == null)
            {
                return 0f;
            }

            PlayRangedClip(Motion, Clip);
            StrikeClipWeapon = ThrownWeapon;
            StrikeClip = Clip;
            SecondWeapon.BeginMotion(ThrownWeapon);
            return GetReleaseSeconds(Motion);
        }

        // The hand reaches out for a thrown weapon that comes back. A body that is busy catches it as it is.
        public void CatchWeapon(Weapon CaughtWeapon)
        {
            string Clip = FindClip(BodyModel, CatchClipName);
            if (Clip == null || CombatMotionPlaying || MovingOnGround || LiesOnGround() || Character.Combat.Incapacitated || !JumpMotion.UsesGroundBody(Character))
            {
                return;
            }

            PlayCombatMotion(Clip);
            SecondWeapon.UpdateWeapon();
            SecondWeapon.BeginMotion(CaughtWeapon);
        }

        // Loads a crossbow, a gun or a sling again.
        public void PlayReload(Weapon ReloadedWeapon)
        {
            string ClipName = RangedStrikeMotion.GetMotion(ReloadedWeapon).ReloadClipName;
            if (ClipName.Length == 0)
            {
                return;
            }

            if (ProneBody.IsOnGround())
            {
                ClipName = RangedStrikeMotion.GetMotion(ReloadedWeapon).ProneReloadClipName;
            }

            string Clip = FindClip(BodyModel, ClipName);
            if (Clip != null)
            {
                PlayCombatMotion(Clip);
                SecondWeapon.BeginMotion(ReloadedWeapon);
            }
        }

        // The weapons drawn in hand: the one of the strike being played, then the main and other hand's weapons that have a model,
        // one per hand bone, with the shield's hand left to the shield. A bow is alone, as the other hand draws its string. A weapon thrown is drawn where it flies.
        // The body of a creature is modeled with the weapon it has.
        public void CopyShownWeapons(List<Weapon> ListShownWeapon, WeaponVisual Shield)
        {
            ListShownWeapon.Clear();
            if (!HasHumanSkeleton())
            {
                return;
            }

            if (StrikeClipWeapon != null && IsPlayingCombatClip(StrikeClip))
            {
                AddShownWeapon(ListShownWeapon, StrikeClipWeapon, Shield);
            }
            AddShownWeapon(ListShownWeapon, Character.Combat.CurrentWeapon(), Shield);
            AddShownWeapon(ListShownWeapon, Character.Combat.OtherWeapon, Shield);
        }

        // The look of a shown weapon in the hand that holds it.
        public WeaponVisual GetHeldVisual(Weapon ShownWeapon)
        {
            if (SecondWeapon.IsHolding(ShownWeapon))
            {
                return SecondWeapon.GetVisual();
            }

            return ShownWeapon.GetShownVisual();
        }

        // What makes a weapon swing under the hand that holds it.
        public HangingWeaponMotion GetHangingWeapon(Weapon ShownWeapon)
        {
            if (SecondWeapon.IsHolding(ShownWeapon))
            {
                return SecondWeapon.HangingWeapon;
            }

            return HangingWeapon;
        }

        // Where a shown weapon is drawn: in the hand or on the back, and a sling or a bola where it hangs from the hand.
        public Matrix GetWeaponWorld(Weapon ShownWeapon)
        {
            Matrix Held = Character.Movement.TraversalEquipment.AttachmentWorld(Character, GetHeldVisual(ShownWeapon), Character.WorldMatrix);
            if (Character.Movement.TraversalEquipment.Phase != TraversalEquipmentPhases.Idle || !RangedStrikeMotion.IsHanging(ShownWeapon))
            {
                return Held;
            }

            return GetHangingWeapon(ShownWeapon).GetAttachment(GetHeldVisual(ShownWeapon), Held);
        }

        // The seconds in the clip that whirls a sling with that hand, 0 when the body does something else.
        public float GetWhirlSeconds(bool WithLeftHand)
        {
            if (!IsPlayingCombatClip(WhirlClipName) || SecondWeapon.PosesMirroredClip() != WithLeftHand)
            {
                return 0f;
            }

            return Convert.ToSingle(BodyModel.AnimationSeconds);
        }

        // True while the clip of a Strike with this weapon plays.
        public bool IsStrikingWith(Weapon StrikeWeapon)
        {
            return StrikeClipWeapon == StrikeWeapon && IsPlayingCombatClip(StrikeClip);
        }

        public bool HasBone(string BoneName)
        {
            foreach (NodeInstance ActiveNode in BodyModel.Armature.LogicalNodes)
            {
                if (ActiveNode.Name == BoneName || (ActiveNode.Name != null && ActiveNode.Name.EndsWith(":" + BoneName, StringComparison.Ordinal)))
                {
                    return true;
                }
            }

            return false;
        }

        // Where a bone of the body was last drawn, in the render frame of the body. A body without the bone has its chest there.
        public Vector3 GetBonePosition(string BoneName)
        {
            return GetBonePosition(BoneName, Character.WorldMatrix);
        }

        // Where a bone of the body is now in absolute space, even while nothing draws it.
        public Vector3 GetAbsoluteBonePosition(string BoneName)
        {
            return WorldAnchor.Absolute(GetBonePosition(BoneName, GetCurrentBodyWorld()));
        }

        // Where its feet are now, in absolute space.
        public Vector3 GetAbsoluteFeet()
        {
            return WorldAnchor.Absolute(GetCurrentBodyWorld().Translation);
        }

        private Matrix GetCurrentBodyWorld()
        {
            return Character.Rendering.GetBodyWorld(ChunkOrigin.Near(Character.SharedMapContex.CurrentMapInfo));
        }

        private Vector3 GetBonePosition(string BoneName, Matrix BodyWorld)
        {
            if (BodyModel != null)
            {
                foreach (NodeInstance ActiveNode in BodyModel.Armature.LogicalNodes)
                {
                    if (ActiveNode.Name == BoneName || (ActiveNode.Name != null && ActiveNode.Name.EndsWith(":" + BoneName, StringComparison.Ordinal)))
                    {
                        System.Numerics.Vector3 BonePosition = ActiveNode.ModelMatrix.Translation;
                        return Vector3.Transform(new Vector3(BonePosition.X, BonePosition.Y, BonePosition.Z), BodyWorld);
                    }
                }
            }

            return BodyWorld.Translation + Vector3.Up * (SpeechBubbles.HeadClearance * .7f);
        }

        private void AddShownWeapon(List<Weapon> ListShownWeapon, Weapon HeldWeapon, WeaponVisual Shield)
        {
            if (HeldWeapon == null || HeldWeapon.GetShownVisual() == null || ListShownWeapon.Contains(HeldWeapon))
            {
                return;
            }
            if (Projectiles.IsAway(HeldWeapon))
            {
                return;
            }
            if (Shield != null && Shield.BoneName == GetHeldVisual(HeldWeapon).BoneName)
            {
                return;
            }
            foreach (Weapon ShownWeapon in ListShownWeapon)
            {
                if (GetHeldVisual(ShownWeapon).BoneName == GetHeldVisual(HeldWeapon).BoneName || RangedStrikeMotion.IsBow(ShownWeapon) || RangedStrikeMotion.IsBow(HeldWeapon))
                {
                    return;
                }
            }

            ListShownWeapon.Add(HeldWeapon);
        }

        internal float GetWeaponStrikeContactSeconds(Weapon StrikeWeapon, PlayerCharacter Target)
        {
            string Clip = GetWeaponStrikeClip(StrikeWeapon, Target);
            if (Clip == null)
            {
                return 0f;
            }

            if (StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                RangedStrikeMotion Motion = RangedStrikeMotion.GetMotion(StrikeWeapon);
                StrikeProjectile Projectile = Motion.GetProjectile(StrikeWeapon);
                if (Projectile == null)
                {
                    return GetReleaseSeconds(Motion);
                }

                return GetReleaseSeconds(Motion) + Projectile.GetFlightSeconds(CombatFrame.Distance(Character, Target));
            }

            return GetMeleeMotion(StrikeWeapon, Target).ContactSeconds;
        }

        // When the shot or the thrown weapon leaves the hand, standing or on the ground.
        private float GetReleaseSeconds(RangedStrikeMotion Motion)
        {
            if (ProneBody.IsOnGround())
            {
                return Motion.ProneReleaseSeconds;
            }

            return Motion.ReleaseSeconds;
        }

        private string GetRangedClip(RangedStrikeMotion Motion)
        {
            if (ProneBody.IsOnGround())
            {
                return FindClip(BodyModel, Motion.ProneClipName);
            }

            return FindClip(BodyModel, Motion.ClipName);
        }

        // Target: the creature struck, null when there is none in the space struck.
        private MeleeStrikeMotion GetMeleeMotion(Weapon StrikeWeapon, PlayerCharacter Target)
        {
            if (ProneBody.IsOnGround())
            {
                return MeleeStrikeMotion.GetProneMotion(StrikeWeapon);
            }

            if (Leap.IsLeaping() && Leap.RaisesWeapon)
            {
                return MeleeStrikeMotion.GetRaisedMotion(StrikeWeapon);
            }

            if (Leap.IsLeaping())
            {
                return MeleeStrikeMotion.GetLeapingMotion(StrikeWeapon);
            }

            if (Target != null && Target.Animation.LiesOnGround())
            {
                return MeleeStrikeMotion.GetDownwardMotion(StrikeWeapon);
            }

            if (Target != null && HasHumanSkeleton() && Character.Combat.CombatEncounter != null && !IsInRealTimeFight())
            {
                if (IsPastArm(StrikeWeapon, Target))
                {
                    return MeleeStrikeMotion.GetLungingMotion(StrikeWeapon);
                }

                if (CatchesUnaware(Target))
                {
                    return MeleeStrikeMotion.GetAmbushMotion(StrikeWeapon);
                }
            }

            return MeleeStrikeMotion.GetMotion(StrikeWeapon);
        }

        // The foe is farther than the length of the weapon reaches: something else, as a feat, lets the attacker Strike it from here.
        private bool IsPastArm(Weapon StrikeWeapon, PlayerCharacter Target)
        {
            float WeaponFeet = Math.Max(5f, StrikeWeapon.FarRange / PracticeMath.FeetToMeters);
            return CombatFrame.Distance(Character, Target) > OverworldEncounter.GetReachUnits(Character, Target, WeaponFeet);
        }

        // The foe stands right there, looks away and doesn't know the attacker is behind it. Its body is about as tall, for the arm to go around its neck.
        private bool CatchesUnaware(PlayerCharacter Target)
        {
            if (!Target.Animation.HasHumanSkeleton() || Target.CreatureSize.GetSize() != Character.CreatureSize.GetSize()
                || CombatFrame.Distance(Character, Target) > OverworldEncounter.GetReachUnits(Character, Target, 5f))
            {
                return false;
            }

            Vector3 Way = CombatFrame.PositionSeenBy(Character, Target) - Character.Position;
            float WayYaw = MathF.Atan2(Way.X, Way.Y);
            if (MathF.Cos(ThirdPersonRig.YawOf(Target.RotationMatrix) - WayYaw) < BehindCosine)
            {
                return false;
            }

            return EncounterAwareness.GetDetectionState(Character.Combat.CombatEncounter.Fight, Target, Character) != EncounterAwareness.DetectionStates.Observed;
        }

        // True for a body knocked prone or fallen in combat.
        public bool LiesOnGround()
        {
            return Downed || ProneBody.IsOnGround();
        }

        string GetWeaponStrikeClip(Weapon StrikeWeapon, PlayerCharacter Target)
        {
            if (StrikeWeapon == null)
            {
                return null;
            }

            if (StrikeWeapon.WeaponType == Weapon.WeaponTypes.Melee)
            {
                return FindClip(BodyModel, GetMeleeMotion(StrikeWeapon, Target).ClipName);
            }

            return GetRangedClip(RangedStrikeMotion.GetMotion(StrikeWeapon));
        }

        // One Handed, Two Handed or Unarmed, after the weapon the body holds, to pick the clip variant that matches its hands.
        // Claws, a fist, the attacks of another form and a launcher worn on the body leave the hands free.
        public string GetHandsName()
        {
            Weapon HeldWeapon = Character.Combat.CurrentWeapon();
            if (!Character.Combat.IsHoldingWeapon(HeldWeapon) || (HeldWeapon.GetShownVisual() != null && HeldWeapon.GetShownVisual().IsWorn()))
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
                // Stowing the weapon already led the body into the climb.
                bool HasStowedWeapon = Character.Movement.TraversalEquipment.Stored && !Character.Movement.TraversalEquipment.IsWorn;
                if (ParkourEntryPose != null && !HasStowedWeapon)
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

        // The one place that picks the body clip each pose. Steps, controllers and input only change the character's state: its pose, seat,
        // bed, gesture, the clip its current step holds, and the ground its feet actually cross. Fight and dungeon strikes and parkour
        // play their own timed clips, so it leaves the body to them while they run.
        public void PlayClipForBodyState(float Seconds)
        {
            MeasureGroundSpeed(Seconds);
            PrepareStepClips();
            Projectiles.Advance(Seconds);
            SpellEffects.Advance(Seconds);
            LastingEffects.Advance(Seconds);
            HangingWeapon.Advance(Seconds);
            BowDraw.Advance(Seconds);
            SecondWeapon.HangingWeapon.Advance(Seconds);
            AdvancePushedSlide(Seconds);
            Cover.Advance(Seconds);
            if (BodyModel != null)
            {
                Slide.PlayClip(GetHandsName());
            }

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
                    if (!KeepsOwnMotion())
                    {
                        PlayRecoil(DelayedReactionClip);
                    }

                    DelayedReactionClip = null;
                }
            }

            // A body that loses its feet falls at once, even in the middle of a swing.
            if (PlayProneClip())
            {
                return;
            }

            // In real time, a body struck down drops at once too: its own blow is lost.
            bool IsStruckDown = Character.Combat.Incapacitated && ReactionDelaySeconds <= 0f;
            if (IsStruckDown && IsInRealTimeFight())
            {
                PlayDowned();
                return;
            }

            if (CombatMotionPlaying || Character.RealTimeAction.StrikeAnimationPlaying)
            {
                return;
            }

            if (IsStruckDown)
            {
                PlayDowned();
                return;
            }

            Downed = false;

            if (Character.Movement.Parkour != null && Character.Movement.Parkour.IsActive)
            {
                return;
            }

            if (BodyModel != null && (Climb.PlayClip() || Beam.PlayClip(GetHandsName())))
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

            if (BodyModel != null && FlyingPose.PlayClip(MovingOnGround))
            {
                return;
            }

            if (BodyModel != null && WallHold.PlayClip(GetHandsName()))
            {
                return;
            }

            // Otherwise a jump or a fall keeps the clip it left the ground with; the jump layers pose the body in the air.
            if (Character.Movement.CurrentPose == Pose.MidAir || LandingClipPlaying())
            {
                return;
            }

            if (BodyModel != null)
            {
                bool WasHolding = GrappleHold.HoldsTarget();
                bool WasHeld = GrappleHold.OwnsPose();
                if (GrappleHold.PlayClip(GetHandsName()))
                {
                    return;
                }

                if (WasHolding && ReleaseGrip())
                {
                    return;
                }

                if (WasHeld)
                {
                    StartCombatTransition(ReleaseTransitionSeconds);
                }
            }

            if (BodyModel != null && (Crawl.PlayClip(GetHandsName(), MovingOnGround) || Cover.PlayClip(GetHandsName(), MovingOnGround)))
            {
                return;
            }

            string StateClip = GetStateClip();
            if (BodyModel != null && ConditionIdle.PlayClip(GetHandsName(), StateClip == "Idle" && StandsFree()))
            {
                return;
            }

            if (BodyModel != null && !HasHumanSkeleton())
            {
                PlayCreatureClip(StateClip, Seconds);
                return;
            }

            PlayLoopingClip(StateClip);
        }

        // The layers that ease the steps of a human skeleton leave the other bodies alone: their clips ease into each other here. In a fight, one stands ready to strike
        // when it has a clip for it.
        private void PlayCreatureClip(string StateClip, float Seconds)
        {
            string Clip = null;
            if (StateClip == "Idle" && Character.Combat.CombatEncounter != null)
            {
                Clip = FindClip(BodyModel, CombatIdleClipName);
            }

            if (Clip == null)
            {
                Clip = FindClip(BodyModel, StateClip);
            }

            if (Clip == null)
            {
                PlayLoopingClip(StateClip);
                return;
            }

            if (Clip == BodyModel.ActiveAnimationName)
            {
                NextCreatureClip = null;
            }
            else if (IsCreatureLoop(BodyModel.ActiveAnimationName) && !HasWaitedForClip(Clip, Seconds))
            {
                return;
            }

            // A step goes on from the foot the last one was on.
            double StepShare = 0d;
            bool ChangesStep = Clip != BodyModel.ActiveAnimationName && IsCreatureStep(Clip) && IsCreatureStep(BodyModel.ActiveAnimationName);
            if (ChangesStep)
            {
                StepShare = BodyModel.AnimationSeconds / BodyModel.AnimationDuration(BodyModel.ActiveAnimationName);
            }

            HoldFightClip(Clip);
            if (ChangesStep)
            {
                BodyModel.SetAnimationSeconds(StepShare * BodyModel.AnimationDuration(Clip));
            }
        }

        // Its speed can jump for an instant, as when another body pushes it: it only changes its steps for one that lasts.
        private bool HasWaitedForClip(string Clip, float Seconds)
        {
            if (NextCreatureClip != Clip)
            {
                NextCreatureClip = Clip;
                NextCreatureClipSeconds = 0f;
            }

            NextCreatureClipSeconds += Seconds;
            return NextCreatureClipSeconds >= CreatureClipDelaySeconds;
        }

        private static bool IsCreatureStep(string Clip)
        {
            return Clip != null && Clip.StartsWith("Locomotion ", StringComparison.Ordinal);
        }

        private static bool IsCreatureLoop(string Clip)
        {
            return IsCreatureStep(Clip) || Clip == "Idle" || Clip == CombatIdleClipName;
        }

        // True on two feet, without a seat, a bed, a sneak or a landing that poses the body.
        private bool StandsFree()
        {
            return Character.Movement.CurrentPose == Pose.Stand && JumpMotion.UsesGroundBody(Character) && !Character.Movement.Sneak.Active && !Character.Movement.Jumping.Active;
        }

        // True while the body falls, lies prone or stands up again. One that swims, sits or climbs keeps its motion, and a hit it still waits for comes first.
        private bool PlayProneClip()
        {
            if (BodyModel == null || Character.RealTimeAction.StrikeAnimationPlaying)
            {
                return false;
            }

            // A body already on the ground stays there until the hit comes.
            if (ReactionDelaySeconds > 0f)
            {
                return ProneBody.IsOnGround() && ProneBody.PlayClip(GetHandsName(), MovingOnGround);
            }

            if (Character.Combat.Incapacitated || Character.Movement.CurrentPose == Pose.MidAir || !JumpMotion.UsesGroundBody(Character))
            {
                return false;
            }

            // A downed body that comes to rises from where it lies.
            bool PlaysClip = ProneBody.PlayClip(GetHandsName(), MovingOnGround);
            Downed = false;
            return PlaysClip;
        }

        private void AdvancePushedSlide(float Seconds)
        {
            if (PushedSlide == null)
            {
                return;
            }

            PushedSlide.Advance(Seconds);
            if (PushedSlide.IsOver())
            {
                PushedSlide = null;
            }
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

        // GroundSpeed is what two frames in a row have in common.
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

                // Nor is what the body moves by in a single frame, as when it gets on a step.
                GroundSpeed = Math.Min(Speed, PreviousSpeed);
                PreviousSpeed = Speed;
            }

            MeasuredFeet = Feet;
            MeasuredChunk = Chunk;
            HasMeasuredFeet = true;
            float StartingSpeed = .5f;
            if (BodyModel != null && !HasHumanSkeleton())
            {
                // Its lightest steps are quicker than what the others push it aside with.
                StartingSpeed = CreatureStartingSpeed;
                Balance.Advance(ThirdPersonRig.YawOf(Character.RotationMatrix), GroundSpeed / BodyScale, Seconds);
            }

            // Starting needs a clear stride and stopping a near halt, so a body easing to a stop does not flicker between walk and idle.
            if (GroundSpeed > StartingSpeed)
            {
                MovingOnGround = true;
            }
            else if (GroundSpeed < StartingSpeed * .5f)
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
                // A prone body has nowhere to fall from: it only gives way.
                bool Falls = Collapse != null && !ProneBody.IsOnGround();
                if (Falls)
                {
                    BlowEffects.ShowFall(Character);
                    StartCombatTransition();
                    BodyModel.IsLooping = false;
                    BodyModel.PlayAnimation(Collapse);
                }

                Downed = true;
                ProneBody.LieDown();
                if (Falls)
                {
                    return;
                }

                StartCombatTransition();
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

            if (Movement.Seating.Active || Movement.CurrentPose == Pose.Sit || Movement.OnBike)
            {
                return "Sitting Idle";
            }

            if (!MovingOnGround && BodyModel != null && !HasHumanSkeleton() && Balance.IsSteppingAround())
            {
                return "Locomotion Walk";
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
