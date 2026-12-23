using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Hover-ship rules of one vehicule. Tick runs once per frame before the physics step:
    /// it reads the body, casts the ground rays, computes one force per rule in simulation space and pushes them to the body.
    /// </summary>
    public class ShipSimulation
    {
        /// <summary>
        /// Tumble follows a hard impact, EMPed an EMP blast and Stalled an overcharged brake boost; they end when their timer, started below zero, reaches zero.
        /// BoostCharge holds the ship hovering until the race starts. BarrelLeft spins and pushes the ship toward a negative roll, BarrelRight toward a positive one.
        /// </summary>
        public enum ShipSimulationStates { Normal, Tumble, EMPed, BoostCharge, Stalled, BarrelLeft, BarrelRight }

        private const float HalfPi = MathF.PI / 2f;
        /// <summary>
        /// The original's weapon points: two pairs, each point mirrored across the ship.
        /// </summary>
        public const int WeaponPointCount = 4;
        private const float MaximumLinearSpeed = 30000f;
        private const float GroundRayLength = 5000f;
        private const float AirborneAntiGravityScale = 1.5f;
        private const float TurnToRollWeight = 0.6f;
        /// <summary>
        /// Speeds at which the roll, thrust and brake in use follow their inputs: each frame of the original game closes this times the frame's time of the gap.
        /// </summary>
        private const float RollInputSpeed = 20f;
        private const float ThrustInputSpeed = 15f;
        private const float BrakeInputSpeed = 20f;
        /// <summary>
        /// Frames a second of real time taken for the original game, whose input smoothing and projectile shedding step once per frame.
        /// </summary>
        private const float NativeFramesPerSecond = 30f;
        /// <summary>
        /// Seconds a barrel roll lasts after its torque and push are both over.
        /// </summary>
        private const float BarrelRollEndDelay = 0.2f;
        /// <summary>
        /// Forward speed from which the barrel roll push is at full strength. It never goes below the minimum fraction.
        /// </summary>
        private const float BarrelRollFullForceSpeed = 6000f;
        private const float BarrelRollMinimumForceFraction = 0.1f;
        /// <summary>
        /// Share of the air drag and of the steering, pitch and roll torques left during a tumble.
        /// </summary>
        private const float TumbleControlWeight = 0.5f;
        /// <summary>
        /// Air drag multiple while waiting for the start.
        /// </summary>
        private const float BoostChargeAirDragWeight = 2f;
        /// <summary>
        /// Smallest impulse, in simulation units, that counts as touching something. Hovering gives none.
        /// </summary>
        private const float ContactImpulseThreshold = 1000f;
        /// <summary>
        /// Seconds into a barrel roll between which the ship lets go of one attached projectile per frame of the original game.
        /// </summary>
        private const float BarrelRollDetachStartTime = 0.1f;
        private const float BarrelRollDetachEndTime = 0.3f;
        /// <summary>
        /// The magnet stage, which widens the range ships draw projectiles in from, follows the attached magnets up to this count.
        /// </summary>
        private const int MaxMagnetStage = 9;
        /// <summary>
        /// The attached magnets reach their max weight at this count.
        /// </summary>
        private const int FullMagnetWeightCount = 15;
        /// <summary>
        /// Cap of the summed sideways offset of the attached magnets that levers their weight, in simulation units.
        /// </summary>
        private const float MaxMagnetWeightOffset = 250f;
        /// <summary>
        /// The weight's roll torque, times the roll away from level in radians, turns the ship by this share around the world's up.
        /// </summary>
        private const float MagnetWeightYawScale = 0.4f;
        /// <summary>
        /// Roll inertia the attached magnets add per unit of weight and squared simulation unit of sideways offset.
        /// </summary>
        private const float MagnetWeightRollInertiaScale = 0.02f;
        /// <summary>
        /// Share of the hover and of the gravity cancelling each unit of the attached magnets' weight takes away.
        /// </summary>
        private const float MagnetWeightLiftLoss = 0.2f;
        /// <summary>
        /// Timer of the EMPed state an exploding ship stays in, far enough below zero to never end.
        /// </summary>
        private const float DisabledStateTimer = -999999f;
        /// <summary>
        /// Flying through water, the steering, pitch and roll torques are this many times as strong.
        /// </summary>
        private const float FreeFlightUserTorqueWeight = 1.5f;
        /// <summary>
        /// While the hull touches the water, the gravity cancelling is this many times as strong, so the water lifts the ship.
        /// </summary>
        private const float WaterNegativeGravityScale = 1.5f;
        /// <summary>
        /// Each unit of hull mass scale above 1 adds this much to what the thrust is divided by.
        /// </summary>
        public const float HullMassThrustLoss = 0.05f;

        public readonly BodyHandle Body;
        public readonly ShipInput Input;
        public readonly ShipBrakeBoost BrakeBoost;
        public readonly PhysicsConstants Physics;
        public readonly CentripetalConstants Centripetal;
        public readonly AntiGravityConstants AntiGravity;
        public readonly ThrustConstants Thrust;
        public readonly AirDragConstants AirDrag;
        public readonly GroundCompensationTorqueConstants GroundCompensationTorque;
        public readonly HorizontalCompensationTorqueConstants HorizontalCompensationTorque;
        public readonly AngularDampTorqueConstants AngularDampTorque;
        public readonly UserTorqueConstants UserTorque;
        public readonly VerticalVelocityDampConstants VerticalVelocityDamp;
        public readonly UprightForceConstants UprightForce;
        public readonly LateralForceConstants LateralForce;
        public readonly BarrelRollConstants BarrelRoll;
        public readonly BarrelRollForceConstants BarrelRollForce;
        public readonly CrashConstants Crash;
        public readonly CableMountConstants CableMount;
        public readonly AttachedProjectileConstants AttachedProjectile;
        public readonly MagnetLauncherConstants MagnetLauncher;
        public readonly ForceShieldConstants ForceShield;
        public readonly WaterConstants Water;
        public readonly WreckConstants Wreck;
        public readonly EnginePerformance Engine;
        public readonly WingPerformance Wings;
        public readonly HullPerformance Hull;
        public readonly BrakePerformance Brakes;
        /// <summary>
        /// The glow the ship's paint shows, which the ship's weapons and hits set.
        /// </summary>
        public readonly ShipEffectLayer EffectLayer;
        /// <summary>
        /// Body state in simulation space, read at creation and at the start of each Tick.
        /// </summary>
        public readonly ShipPhysicsState PhysicsState;
        /// <summary>
        /// Ground plane and height found by the last ground rays.
        /// </summary>
        public readonly ShipGroundState Ground;
        /// <summary>
        /// Full size of the hull box on the body's world axes: width, height and length, in world units.
        /// </summary>
        public readonly Vector3 WorldHullSize;
        /// <summary>
        /// Center of the hull box in the body's frame, on the world axes, in world units.
        /// </summary>
        public readonly Vector3 WorldHullCenter;
        /// <summary>
        /// Rockets attached to the ship, in the order they hooked it.
        /// </summary>
        public readonly List<Rocket> ListAttachedRocket;
        /// <summary>
        /// Magnets attached to the ship, in the order they hooked it.
        /// </summary>
        public readonly List<Magnet> ListAttachedMagnet;
        public readonly ShipDamage Damage;
        /// <summary>
        /// The values the engine sounds follow, computed each tick.
        /// </summary>
        public readonly ShipSoundLevels SoundLevels;
        public readonly ShipCollisionEffects CollisionEffects;

        /// <summary>
        /// Speed where the thrust equals the forward drag.
        /// </summary>
        public float MaxSpeed;
        /// <summary>
        /// Thrust and drag scales a bot's rubber banding sets. 1 for players.
        /// </summary>
        public float AIThrustMultiplier;
        public float AIDragMultiplier;
        /// <summary>
        /// Thrust and braking force scales from the performance parts, or from a bot's engine and brake power. 1 without upgrades.
        /// </summary>
        public float ThrustUpgradeMultiplier = 1f;
        public float BrakeUpgradeMultiplier = 1f;
        /// <summary>
        /// Scales the wings' maneuverability gives the turning weight, the steering torque and the roll's sideways push,
        /// and their air resistance the forward drag. 1 for bots.
        /// </summary>
        public float TurningWeightUpgradeMultiplier = 1f;
        public float TurningTorqueUpgradeMultiplier = 1f;
        public float LateralForceUpgradeMultiplier = 1f;
        public float ForwardDragUpgradeMultiplier = 1f;
        /// <summary>
        /// Hover scale of the engine, which bots keep too.
        /// </summary>
        public float AntiGravityUpgradeMultiplier = 1f;
        /// <summary>
        /// Damage capacity scales of the hull's strength and mass. 1 for bots.
        /// </summary>
        public float StrengthUpgradeMultiplier = 1f;
        public float MassUpgradeMultiplier = 1f;
        /// <summary>
        /// Turning weight scale a bot's difficulty gives its ship. 1 for players.
        /// </summary>
        public float AITurningMultiplier = 1f;
        public ShipSimulationStates State;
        public float StateTimer;
        /// <summary>
        /// How much faster than the world the ship runs: one over the time dilation its own time lapse sets, 1 otherwise.
        /// Its forces scale with its square and its read velocities shrink by it, so the ship keeps its real-time pace while the world slows down.
        /// </summary>
        public float TimeAdjustment { get; private set; } = 1f;
        /// <summary>
        /// Set when braking at low speed turned into reverse thrust, cleared by forward thrust.
        /// </summary>
        public bool IsReversing;
        /// <summary>
        /// Roll the rules use, which follows the roll input over a few frames.
        /// </summary>
        public float SmoothedRollAmount;
        /// <summary>
        /// Thrust and brake the thrust force uses, which follow their inputs over a few frames like the roll. The brake boost reads the inputs as they are.
        /// </summary>
        public float SmoothedThrustAmount;
        public float SmoothedBrakeAmount;
        /// <summary>
        /// A bot's ship never barrel rolls: its roll input is not watched for taps.
        /// </summary>
        public bool IsBot;
        /// <summary>
        /// Until the race starts, the ship stays in BoostCharge.
        /// </summary>
        public bool HasRaceStarted;
        /// <summary>
        /// While the ship is reset, its forces are not applied.
        /// </summary>
        public bool IsBeingReset;
        /// <summary>
        /// A force shield of the ship's barrier is up, set each update by the race's force shields.
        /// Projectiles and spears do not take hold of the ship, and the blasts and EMPs of other ships pass it by.
        /// </summary>
        public bool HasActiveBarrier;
        /// <summary>
        /// Once the ship explodes, it computes no force of its own and coasts.
        /// </summary>
        public bool IsDisabled;
        /// <summary>
        /// A replay holds the ship on its recorded poses and states: the simulation computes nothing and the damage and effect layer show what the replay sets.
        /// </summary>
        public bool IsReplayed;
        /// <summary>
        /// Seconds since the ship last touched the track or another body, the largest float before its first contact.
        /// </summary>
        public float TimeSinceContact = float.MaxValue;
        /// <summary>
        /// The ship's hull touches a water volume.
        /// </summary>
        public bool IsInWater;
        /// <summary>
        /// Set when the ship enters a water volume and cleared when its hull leaves it: the ship flies through the water instead of hovering.
        /// </summary>
        public bool IsInFreeFlight;
        /// <summary>
        /// Height of the water's surface where the ship last entered it, in simulation units.
        /// </summary>
        public float WaterSurfaceZ;
        /// <summary>
        /// Both far corners of the ship's collision box are inside one water volume, the original's m_bIsAllInWater, set each update by the race's water volumes.
        /// </summary>
        public bool IsAllInWater;
        /// <summary>
        /// Added to the forward drag coefficient by the resistance of attached projectiles.
        /// </summary>
        public float ForwardDragAdjustment = 0f;
        /// <summary>
        /// Roll inertia added to the body's by the attached magnets, as last computed in the normal or barrel roll state.
        /// </summary>
        private float AttachedMagnetRollInertia = 0f;
        /// <summary>
        /// Where the camera that watches the ship is, in simulation units, which the engine sounds' DirectThrust follows.
        /// Only the race's watched ship is given one; the others keep the last they were given.
        /// </summary>
        public Vector3 CameraLocation;
        /// <summary>
        /// How many times a brake boost charge was let go, the engine overheated, the engine started again after a stall and a barrel roll started.
        /// </summary>
        public int BrakeBoostActivationCount = 0;
        public int OverheatCount = 0;
        public int ReignitionCount = 0;
        public int BarrelRollCount = 0;

        /// <summary>
        /// Widens the range ships draw projectiles in from: one step per attached magnet, up to the max stage.
        /// </summary>
        public int MagnetStage
        {
            get
            {
                return Math.Min(ListAttachedMagnet.Count, MaxMagnetStage);
            }
        }

        private readonly ShipWorld World;
        private readonly ShipForces Forces;
        private readonly ShipRollInputHistory RollInputHistory;
        private readonly ShipStutter Stutter;
        private float DeltaTime;
        /// <summary>
        /// Real seconds of the tick, before the world's time dilation.
        /// </summary>
        private float RealDeltaTime;
        /// <summary>
        /// Real seconds of ticks since creation, the clock of the roll input history, as the original's input history reads the world's real time.
        /// </summary>
        private float InputTime;
        /// <summary>
        /// Frames of the original game the barrel roll has spent shedding projectiles and not yet used to let one go.
        /// </summary>
        private float PendingBarrelRollDetachCount;
        /// <summary>
        /// The velocity read on the previous tick.
        /// </summary>
        private Vector3 PreviousLinearVelocity;
        private float PreviousLinearVelocityMagnitude;
        /// <summary>
        /// Body velocity changes a time lapse's ramps leave for the next applied forces, in simulation space.
        /// </summary>
        private Vector3 TimeDilatorLinearVelocityChange;
        private Vector3 TimeDilatorAngularVelocityChange;

        public ShipSimulation(ShipWorld World, RigidPose StartPose, RacingVehicle Vehicle, RacingCraft Craft)
        {
            this.World = World;

            Input = new ShipInput();
            BrakeBoost = new ShipBrakeBoost();
            Physics = Vehicle.Physics;
            Centripetal = Vehicle.Centripetal;
            AntiGravity = Vehicle.AntiGravity;
            Thrust = Vehicle.Thrust;
            AirDrag = Vehicle.AirDrag;
            GroundCompensationTorque = Vehicle.GroundCompensationTorque;
            HorizontalCompensationTorque = Vehicle.HorizontalCompensationTorque;
            AngularDampTorque = Vehicle.AngularDampTorque;
            UserTorque = Vehicle.UserTorque;
            VerticalVelocityDamp = Vehicle.VerticalVelocityDamp;
            UprightForce = Vehicle.UprightForce;
            LateralForce = Vehicle.LateralForce;
            BarrelRoll = Vehicle.BarrelRoll;
            BarrelRollForce = Vehicle.BarrelRollForce;
            Crash = Vehicle.Crash;
            CableMount = Vehicle.CableMount;
            AttachedProjectile = Vehicle.AttachedProjectile;
            MagnetLauncher = Vehicle.MagnetLauncher;
            ForceShield = Vehicle.ForceShield;
            Water = Vehicle.Water;
            Wreck = Vehicle.Wreck;
            Engine = Vehicle.GetEngine(Craft.EngineName);
            Wings = Vehicle.GetWing(Craft.WingName);
            Hull = Vehicle.GetHull(Craft.HullName);
            Brakes = Vehicle.GetBrake(Craft.BrakeName);
            EffectLayer = new ShipEffectLayer(Vehicle.Effects);
            PhysicsState = new ShipPhysicsState();
            Ground = new ShipGroundState();
            Forces = new ShipForces();
            RollInputHistory = new ShipRollInputHistory();
            Stutter = new ShipStutter();
            ListAttachedRocket = new List<Rocket>();
            ListAttachedMagnet = new List<Magnet>();
            Damage = new ShipDamage(Vehicle.Damage, Physics.Mass);
            SoundLevels = new ShipSoundLevels();
            CollisionEffects = new ShipCollisionEffects();

            State = ShipSimulationStates.Normal;
            SetAIMultipliers(1f, 1f);
            ApplyPerformanceParts();
            WorldHullSize = new Vector3(Physics.HullWidth, Physics.HullHeight, Physics.HullLength) / ShipSimulationSpace.UnitsPerWorldUnit;
            WorldHullCenter = ShipSimulationSpace.ToWorldUnits(new Vector3(Physics.HullForwardOffset, 0f, Physics.HullUpOffset));
            Body = World.AddShipBody(StartPose, Physics, WorldHullSize, WorldHullCenter);
            ReadPhysicsState();
        }

        /// <summary>
        /// DeltaTime is the world's seconds of the tick, RealDeltaTime the same tick in real seconds, before the world's time dilation.
        /// </summary>
        public void Tick(float DeltaTime, float RealDeltaTime)
        {
            this.DeltaTime = DeltaTime;
            this.RealDeltaTime = RealDeltaTime;

            if (IsReplayed)
            {
                ReadPhysicsState();
                return;
            }

            Damage.Update(DeltaTime);
            if (Damage.IsExploding() && !IsDisabled)
            {
                Disable();
            }

            if (IsDisabled)
            {
                ReadPhysicsState();
                return;
            }

            SmoothedRollAmount = GetInterpolatedValue(SmoothedRollAmount, Math.Clamp(Input.RollAmount, -1f, 1f), RollInputSpeed);
            SmoothedThrustAmount = GetInterpolatedValue(SmoothedThrustAmount, Math.Clamp(Input.ThrustAmount, -1f, 1f), ThrustInputSpeed);
            SmoothedBrakeAmount = GetInterpolatedValue(SmoothedBrakeAmount, Math.Clamp(Input.BrakeAmount, -1f, 1f), BrakeInputSpeed);
            PreviousLinearVelocity = PhysicsState.LinearVelocity;
            PreviousLinearVelocityMagnitude = PhysicsState.LinearVelocityMagnitude;
            ReadPhysicsState();
            CastGroundRays();
            UpdateBrakeBoost();
            InputTime += RealDeltaTime;
            if (!IsBot)
            {
                UpdateRollInputHistory();
            }

            Forces.Clear();

            if (IsInFreeFlight)
            {
                ComputeFreeFlightModeForces();
            }
            else
            {
                ComputeNormalModeForces();
            }

            UpdateSoundLevels();
            if (!IsBeingReset)
            {
                ApplyForces();
            }

            StateTimer += DeltaTime * TimeAdjustment;
            TimeSinceContact += DeltaTime;
        }

        private void ComputeNormalModeForces()
        {
            switch (State)
            {
                case ShipSimulationStates.Normal:
                    ComputeNormalStateForces();
                    break;

                case ShipSimulationStates.Tumble:
                    UpdateTumbleState();
                    break;

                case ShipSimulationStates.BoostCharge:
                    ComputeBoostChargeStateForces();
                    break;

                case ShipSimulationStates.EMPed:
                case ShipSimulationStates.Stalled:
                    UpdateStalledState();
                    break;

                case ShipSimulationStates.BarrelLeft:
                    UpdateBarrelRollState(-1f);
                    break;

                case ShipSimulationStates.BarrelRight:
                    UpdateBarrelRollState(1f);
                    break;
            }
        }

        /// <summary>
        /// Flying through water, the normal and barrel roll states fly freely, so a barrel roll waits for the ship to leave the water to end.
        /// Tumbling, stalled and EMPed ships act as out of the water, and the ship does nothing while waiting for the start.
        /// </summary>
        private void ComputeFreeFlightModeForces()
        {
            switch (State)
            {
                case ShipSimulationStates.Normal:
                case ShipSimulationStates.BarrelLeft:
                case ShipSimulationStates.BarrelRight:
                    ComputeFreeFlightForces();
                    break;

                case ShipSimulationStates.Tumble:
                    UpdateTumbleState();
                    break;

                case ShipSimulationStates.EMPed:
                case ShipSimulationStates.Stalled:
                    UpdateStalledState();
                    break;
            }
        }

        /// <summary>
        /// Flying freely, the ship has no hover, ground leveling, upright push nor sideways push, and its attached projectiles neither push nor weigh on it.
        /// Gravity is cancelled, the thrust stays level and does not weaken as the ship tilts, roll and pitch are damped at any tilt,
        /// and steering, pitch and roll are half again as strong. A stutter cuts the gravity cancelling and the thrust together.
        /// While the hull touches the water, the water also turns the ship's up toward the world's up, cancels gravity half again
        /// and takes off the ship the attached magnets below its surface.
        /// </summary>
        private void ComputeFreeFlightForces()
        {
            Stutter.Update(DeltaTime);
            ComputeCentripetal();
            ComputeNegativeGravity();
            ComputeThrust();
            Forces.NegativeGravityForce *= Stutter.Multiplier;
            Forces.ThrustForce *= Stutter.Multiplier;
            ComputeAirDrag();
            ComputeAngularDampTorque();
            ComputeUserTorque();
            Forces.UserPitchTorque *= FreeFlightUserTorqueWeight;
            Forces.UserRollTorque *= FreeFlightUserTorqueWeight;
            Forces.UserTurnTorque *= FreeFlightUserTorqueWeight;
            ComputeVerticalVelocityDamp();

            if (IsInWater)
            {
                DetachSubmergedMagnets();
                Forces.HorizontalOrientationTorque += new Vector3(PhysicsState.LocalZ.Y, -PhysicsState.LocalZ.X, 0f) * Water.UprightTorque;
                Forces.NegativeGravityForce *= WaterNegativeGravityScale;
            }
        }

        /// <summary>
        /// The water takes off the ship each attached magnet below its surface, which flies again owned by the ship.
        /// </summary>
        private void DetachSubmergedMagnets()
        {
            for (int M = ListAttachedMagnet.Count - 1; M >= 0; --M)
            {
                Magnet AttachedMagnet = ListAttachedMagnet[M];
                if (ShipSimulationSpace.ToSimulationUnits(AttachedMagnet.Position).Z < WaterSurfaceZ)
                {
                    AttachedMagnet.Detach();
                }
            }
        }

        /// <summary>
        /// The ship starts flying through the water, whose surface is at the given height in simulation units.
        /// </summary>
        public void EnterWater(float SurfaceZ)
        {
            IsInFreeFlight = true;
            WaterSurfaceZ = SurfaceZ;
        }

        /// <summary>
        /// The hull no longer touches the water, and the ship hovers again.
        /// </summary>
        public void LeaveWater()
        {
            IsInWater = false;
            IsInFreeFlight = false;
        }

        /// <summary>
        /// While the body's center is in a water volume, the water lifts the body by its buoyancy against gravity and takes the volume's damping share of its velocity each second,
        /// together capped by the volume's max damping force, given in world units like the body's own forces. It acts on any body that is not kinematic, even a disabled ship's.
        /// </summary>
        public void ApplyWaterForce(WaterVolume Volume, float DeltaTime)
        {
            if (IsKinematic())
            {
                return;
            }

            BodyReference ShipBody = World.GetBody(Body);
            Vector3 Velocity = ShipSimulationSpace.ToSimulationUnits(ShipBody.Velocity.Linear);
            Vector3 Buoyancy = new Vector3(0f, 0f, -ShipWorld.GravityZ * Water.Buoyancy);
            Vector3 WaterForce = (Buoyancy - Velocity * MathF.Max(Volume.RigidBodyDamping, 0f)) * Physics.Mass;
            float MaxWaterForce = Volume.MaxDampingForce * ShipSimulationSpace.UnitsPerWorldUnit;
            float WaterForceMagnitude = WaterForce.Length();
            if (WaterForceMagnitude > MaxWaterForce)
            {
                WaterForce *= MaxWaterForce / WaterForceMagnitude;
            }

            ShipBody.ApplyLinearImpulse(ShipSimulationSpace.ToWorldUnits(WaterForce) * DeltaTime);
            ShipBody.Awake = true;
        }

        /// <summary>
        /// A stutter cuts the hover and the thrust together.
        /// </summary>
        private void ComputeNormalStateForces()
        {
            Stutter.Update(DeltaTime);
            ComputeCentripetal();
            ComputeNegativeGravity();
            ComputeAntiGravity();
            ComputeThrust();
            Forces.NegativeGravityForce *= Stutter.Multiplier;
            Forces.AntiGravityForce *= Stutter.Multiplier;
            Forces.ThrustForce *= Stutter.Multiplier;
            ComputeAirDrag();
            ComputeGroundCompensationTorque();
            ComputeHorizontalOrientationTorque();
            ComputeAngularDampTorque();
            ComputeUserTorque();
            ComputeVerticalVelocityDamp();
            ComputeUprightForce();
            ComputeLateralForce();
            ComputeAttachedRocketForces();
            ComputeAttachedMagnetWeight(1f);
            ShakeOffAttachedProjectiles();
        }

        /// <summary>
        /// A tumbling ship has no hover nor thrust and falls under gravity. Half the air drag and half its steering, pitch and roll remain.
        /// </summary>
        private void UpdateTumbleState()
        {
            ComputeAirDrag();
            ComputeUserTorque();
            Forces.AirDragForce *= TumbleControlWeight;
            Forces.UserPitchTorque *= TumbleControlWeight;
            Forces.UserRollTorque *= TumbleControlWeight;
            Forces.UserTurnTorque *= TumbleControlWeight;

            EndCrashWhenTimerElapsed();
        }

        /// <summary>
        /// Before the start, the ship only hovers in place: no thrust, steering nor leveling, twice the air drag, and the hover pushes straight up.
        /// </summary>
        private void ComputeBoostChargeStateForces()
        {
            ComputeNegativeGravity();
            ComputeAntiGravity();
            ComputeGroundCompensationTorque();
            ComputeAngularDampTorque();
            ComputeAirDrag();
            Forces.AirDragForce *= BoostChargeAirDragWeight;
            Forces.NegativeGravityForce = new Vector3(0f, 0f, Forces.NegativeGravityForce.Z);
            Forces.AntiGravityForce = new Vector3(0f, 0f, Forces.AntiGravityForce.Z);
        }

        /// <summary>
        /// A stalled or EMPed ship has no force of its own and falls under gravity.
        /// </summary>
        private void UpdateStalledState()
        {
            EndCrashWhenTimerElapsed();
        }

        /// <summary>
        /// A tumble, an EMP or a stall ends when its timer, started below zero, comes back to zero, and the stutter starts.
        /// </summary>
        private void EndCrashWhenTimerElapsed()
        {
            if (StateTimer > 0f)
            {
                Stutter.Start(Crash.StutterTime);
                ChangeState(ShipSimulationStates.Normal, 0f);
            }
        }

        /// <summary>
        /// An impact harder than the threshold tumbles the ship, longer for harder impacts. A new impact restarts the tumble, even a shorter one.
        /// A disabled ship does not tumble. Every impact may also damage the ship.
        /// Any impulse above the contact threshold is a contact. The impulse is in simulation units.
        /// </summary>
        public void OnImpact(float Impulse)
        {
            if (Impulse > ContactImpulseThreshold)
            {
                TimeSinceContact = 0f;
            }

            if (!IsDisabled && Impulse > Crash.TumbleForceThreshold * TimeAdjustment)
            {
                ChangeState(ShipSimulationStates.Tumble, -(Crash.MinCrashTime / Crash.TumbleForceThreshold) * Impulse);
            }

            Damage.AddImpactDamage(Impulse);
        }

        /// <summary>
        /// An exploding ship stops computing its forces and stays EMPed for good, so it can neither fire nor be reset.
        /// </summary>
        private void Disable()
        {
            IsDisabled = true;
            Stutter.Stop();
            State = ShipSimulationStates.EMPed;
            StateTimer = DisabledStateTimer;
        }

        /// <summary>
        /// An EMP shuts the ship down for the disable time, capped by the max crash time like a tumble. It interrupts a tumble,
        /// but a ship already shut down by an EMP keeps its timer. Every EMP shows the EMPed glow again.
        /// </summary>
        public void ApplyEMP(float DisableTime)
        {
            EffectLayer.Show(ShipEffectLayer.Layers.EMPed, 0f);
            if (State == ShipSimulationStates.EMPed)
            {
                return;
            }

            ChangeState(ShipSimulationStates.EMPed, -DisableTime);
        }

        /// <summary>
        /// Sets the time dilation of the ship's own time lapse. While the dilation ramps, the body's velocity also scales by the change of the time adjustment
        /// so the ship does not slow down with the world. Setting the held dilation and the return to 1 skip that change, as in the original.
        /// The changes wait for the next applied forces, so during a reset they add up and are all applied once the reset ends, as in the original.
        /// </summary>
        public void SetTimeDilation(float LocalTimeDilation, bool ScalesBodyVelocity)
        {
            float NewTimeAdjustment = 1f / LocalTimeDilation;
            float AdjustmentRatio = NewTimeAdjustment / TimeAdjustment;
            TimeAdjustment = NewTimeAdjustment;
            if (!ScalesBodyVelocity)
            {
                return;
            }

            BodyVelocity Velocity = World.GetBody(Body).Velocity;
            TimeDilatorLinearVelocityChange += ShipSimulationSpace.ToSimulationUnits(Velocity.Linear) * (AdjustmentRatio - 1f);
            TimeDilatorAngularVelocityChange += ShipSimulationSpace.ToSimulationAxes(Velocity.Angular) * (AdjustmentRatio - 1f);
        }

        /// <summary>
        /// A reset ends with no stutter, no brake boost and the normal state.
        /// </summary>
        public void ResetStateToNormal()
        {
            Stutter.Stop();
            BrakeBoost.Clear();
            ChangeState(ShipSimulationStates.Normal, 0f);
        }

        /// <summary>
        /// The body's current pose, in world units.
        /// </summary>
        public RigidPose GetBodyPose()
        {
            return World.GetBody(Body).Pose;
        }

        /// <summary>
        /// The place, in world units, of a point given in simulation units from the hull's center along the ship's forward, side and up axes,
        /// at the body's current pose.
        /// </summary>
        public Vector3 GetWorldHullPoint(Vector3 HullOffset)
        {
            RigidPose BodyPose = GetBodyPose();
            Vector3 BodyOffset = new Vector3(Physics.HullForwardOffset, 0f, Physics.HullUpOffset) + HullOffset;

            return BodyPose.Position + Vector3.Transform(ShipSimulationSpace.ToWorldUnits(BodyOffset), BodyPose.Orientation);
        }

        /// <summary>
        /// A tumbling, EMPed or stalled ship cannot fire nor charge its brake boost.
        /// </summary>
        public bool IsTumbling()
        {
            return State == ShipSimulationStates.Tumble || State == ShipSimulationStates.EMPed || State == ShipSimulationStates.Stalled;
        }

        /// <summary>
        /// Two quick taps of the roll input to the same side start a barrel roll. The input is only watched in the normal state.
        /// </summary>
        private void UpdateRollInputHistory()
        {
            if (State != ShipSimulationStates.Normal)
            {
                return;
            }

            ShipSimulationStates TriggeredState = RollInputHistory.GetTriggeredState(Math.Clamp(Input.RollAmount, -1f, 1f), InputTime, BarrelRoll.TriggerTime);
            if (TriggeredState != ShipSimulationStates.Normal)
            {
                ChangeState(TriggeredState, 0f);
            }
        }

        /// <summary>
        /// During a barrel roll, only the hover, the air drag, the roll's own push and spin and the hooked rockets act: no thrust, steering, damping nor leveling.
        /// The attached magnets' weight does not act, and they add no roll inertia.
        /// The roll shakes off one hooked projectile per frame of the original game between its detach start and end times.
        /// Side is 1 toward a positive roll and -1 toward a negative one.
        /// </summary>
        private void UpdateBarrelRollState(float Side)
        {
            ComputeNegativeGravity();
            ComputeAntiGravity();
            ComputeBarrelRollForce(Side);
            ComputeBarrelRollTorque(Side);
            ComputeAirDrag();
            ComputeAttachedRocketForces();
            ComputeAttachedMagnetWeight(0f);
            if (StateTimer > BarrelRollDetachStartTime && StateTimer < BarrelRollDetachEndTime)
            {
                PendingBarrelRollDetachCount += NativeFramesPerSecond * RealDeltaTime;
                while (PendingBarrelRollDetachCount >= 1f)
                {
                    DetachOneProjectile();
                    PendingBarrelRollDetachCount -= 1f;
                }
            }

            if (StateTimer > MathF.Max(BarrelRoll.Duration, BarrelRollForce.Duration) + BarrelRollEndDelay)
            {
                ChangeState(ShipSimulationStates.Normal, 0f);
            }
        }

        /// <summary>
        /// Pushes the ship toward the roll's side on the horizontal plane, flipped when it is upside down, for the push's duration.
        /// The push weakens below BarrelRollFullForceSpeed forward and as the velocity turns away from the nose.
        /// </summary>
        private void ComputeBarrelRollForce(float Side)
        {
            Vector3 Push = Vector3.Zero;
            if (StateTimer < BarrelRollForce.Duration)
            {
                float UpsideSign = 1f;
                if (PhysicsState.LocalZ.Z <= 0f)
                {
                    UpsideSign = -1f;
                }

                Vector3 Right = PhysicsState.LocalHorizontalY;
                Push = new Vector3(Right.X, Right.Y, 0f) * (Side * UpsideSign * BarrelRollForce.Force);
            }

            float ForwardSpeed = MathF.Abs(Vector3.Dot(PhysicsState.LocalX, PhysicsState.LinearVelocity));
            float SpeedFactor = Math.Clamp(ForwardSpeed / BarrelRollFullForceSpeed, BarrelRollMinimumForceFraction, 1f);
            float AlignmentFactor = MathF.Abs(Vector3.Dot(PhysicsState.LocalHorizontalX, PhysicsState.LinearVelocityDirection));
            Forces.BarrelRollForce = Push * (SpeedFactor * AlignmentFactor);
        }

        /// <summary>
        /// Spins the ship around its horizontal nose with the vehicle's rolling torque times the barrel roll weight, for the spin's duration.
        /// </summary>
        private void ComputeBarrelRollTorque(float Side)
        {
            float Weight = 0f;
            if (StateTimer < BarrelRoll.Duration)
            {
                Weight = BarrelRoll.Weight;
            }

            Forces.BarrelRollTorque = -PhysicsState.LocalHorizontalX * (UserTorque.RollingTorque * Weight * Side);
        }

        /// <summary>
        /// Leaving the normal state stops the stutter. A tumble or a stall lasts at most MaxCrashTime.
        /// </summary>
        private void ChangeState(ShipSimulationStates NewState, float NewStateTimer)
        {
            if (State == ShipSimulationStates.Normal)
            {
                Stutter.Stop();
            }

            if (State == ShipSimulationStates.Stalled)
            {
                ++ReignitionCount;
            }

            if (NewState == ShipSimulationStates.BarrelLeft || NewState == ShipSimulationStates.BarrelRight)
            {
                ++BarrelRollCount;
                PendingBarrelRollDetachCount = 0f;
            }

            State = NewState;
            StateTimer = NewStateTimer;
            if (IsTumbling())
            {
                StateTimer = Math.Clamp(NewStateTimer, -Crash.MaxCrashTime, 0f);
            }
        }

        private void ReadPhysicsState()
        {
            BodyReference ShipBody = World.GetBody(Body);
            RigidPose Pose = ShipBody.Pose;
            BodyVelocity Velocity = ShipBody.Velocity;

            PhysicsState.Position = ShipSimulationSpace.ToSimulationUnits(Pose.Position);
            PhysicsState.LocalX = GetLocalAxis(Vector3.UnitX, Pose.Orientation);
            PhysicsState.LocalY = GetLocalAxis(Vector3.UnitY, Pose.Orientation);
            PhysicsState.LocalZ = GetLocalAxis(Vector3.UnitZ, Pose.Orientation);
            PhysicsState.LocalHorizontalX = GetSafeNormal(new Vector3(PhysicsState.LocalX.X, PhysicsState.LocalX.Y, 0f));
            PhysicsState.LocalHorizontalY = GetSafeNormal(new Vector3(PhysicsState.LocalY.X, PhysicsState.LocalY.Y, 0f));
            PhysicsState.LocalAngleUp = new Vector3(GetAngleFromUp(PhysicsState.LocalX), GetAngleFromUp(PhysicsState.LocalY), GetAngleFromUp(PhysicsState.LocalZ));

            Vector3 LinearVelocity = ShipSimulationSpace.ToSimulationUnits(Velocity.Linear) / TimeAdjustment;
            float LinearVelocityMagnitude = LinearVelocity.Length();
            if (LinearVelocityMagnitude > MaximumLinearSpeed)
            {
                LinearVelocity *= MaximumLinearSpeed / LinearVelocityMagnitude;
                LinearVelocityMagnitude = MaximumLinearSpeed;
            }

            PhysicsState.LinearVelocity = LinearVelocity;
            PhysicsState.LinearVelocityMagnitude = LinearVelocityMagnitude;
            PhysicsState.LinearVelocityDirection = GetSafeNormal(LinearVelocity);
            PhysicsState.LinearVelocityHorizontalDirection = GetSafeNormal(new Vector3(LinearVelocity.X, LinearVelocity.Y, 0f));
            PhysicsState.AngularVelocity = ShipSimulationSpace.ToSimulationAxes(Velocity.Angular) / TimeAdjustment;
        }

        /// <summary>
        /// One ray ahead, angled forward, and one at each rear corner, angled backward and outward. As in the original, the left ray starts 20 lower along the ship's up.
        /// The ground plane goes through the three hits. An upside-down ship casts no ray and keeps its last height, without a ground plane, as in the original.
        /// Three hits on one line or a plane standing straight up give no height, so they give no ground plane either.
        /// </summary>
        private void CastGroundRays()
        {
            if (PhysicsState.LocalZ.Z < 0f)
            {
                Ground.IsPlaneValid = false;
                Ground.FrontHitMaterial = null;
                return;
            }

            Vector3 Position = PhysicsState.Position;
            Vector3 LocalX = PhysicsState.LocalX;
            Vector3 LocalY = PhysicsState.LocalY;
            Vector3 LocalZ = PhysicsState.LocalZ;

            Vector3 FrontOrigin = Position + LocalX * 70f;
            Vector3 FrontDirection = GetSafeNormal(LocalX * 0.5f - LocalZ * 0.5f - Vector3.UnitZ);
            Vector3 RightOrigin = Position - LocalX * 30f + LocalY * 70f;
            Vector3 RightDirection = GetSafeNormal(-LocalX * 0.5f + LocalY * 0.5f - LocalZ * 0.5f - Vector3.UnitZ);
            Vector3 LeftOrigin = Position - LocalX * 30f - LocalY * 70f - LocalZ * 20f;
            Vector3 LeftDirection = GetSafeNormal(-LocalX * 0.5f - LocalY * 0.5f - LocalZ * 0.5f - Vector3.UnitZ);

            Vector3 FrontHitPosition;
            Vector3 RightHitPosition;
            Vector3 LeftHitPosition;
            SceneryPhysicalMaterial FrontHitMaterial;
            bool HasFrontHit = CastGroundRay(FrontOrigin, FrontDirection, out FrontHitPosition, out FrontHitMaterial);
            bool HasRightHit = CastGroundRay(RightOrigin, RightDirection, out RightHitPosition);
            bool HasLeftHit = CastGroundRay(LeftOrigin, LeftDirection, out LeftHitPosition);

            Vector3 PlaneNormal = Vector3.Zero;
            if (HasFrontHit && HasRightHit && HasLeftHit)
            {
                PlaneNormal = GetSafeNormal(Vector3.Cross(RightHitPosition - FrontHitPosition, LeftHitPosition - FrontHitPosition));
            }

            if (PlaneNormal.Z != 0f)
            {
                Ground.PlaneNormal = PlaneNormal;
                Ground.PlaneDistance = Vector3.Dot(FrontHitPosition, PlaneNormal);
                Ground.IsPlaneValid = true;
                Ground.Height = Position.Z - (Ground.PlaneDistance - PlaneNormal.X * Position.X - PlaneNormal.Y * Position.Y) / PlaneNormal.Z;
                Ground.FrontHitPosition = FrontHitPosition;
                Ground.FrontHitMaterial = FrontHitMaterial;
            }
            else
            {
                Ground.IsPlaneValid = false;
                Ground.Height = 0f;
                Ground.FrontHitMaterial = null;
            }
        }

        private bool CastGroundRay(Vector3 Origin, Vector3 Direction, out Vector3 HitPosition)
        {
            SceneryPhysicalMaterial HitMaterial;
            return CastGroundRay(Origin, Direction, out HitPosition, out HitMaterial);
        }

        private bool CastGroundRay(Vector3 Origin, Vector3 Direction, out Vector3 HitPosition, out SceneryPhysicalMaterial HitMaterial)
        {
            Vector3 WorldOrigin = ShipSimulationSpace.ToWorldUnits(Origin);
            Vector3 WorldDirection = ShipSimulationSpace.ToWorldAxes(Direction);
            Vector3 WorldHitPosition;
            bool HasHit = World.CastGroundRay(WorldOrigin, WorldDirection, GroundRayLength / ShipSimulationSpace.UnitsPerWorldUnit, out WorldHitPosition, out HitMaterial);
            HitPosition = ShipSimulationSpace.ToSimulationUnits(WorldHitPosition);

            return HasHit;
        }

        /// <summary>
        /// Thrust and brake held together charge the boost, thrust alone spends it. Charging past the maximum time stalls the engine.
        /// Before the race starts, the ship is held in BoostCharge, where a released charge is lost; the charge held at the start is kept.
        /// </summary>
        private void UpdateBrakeBoost()
        {
            if (!HasRaceStarted)
            {
                if (!IsTumbling())
                {
                    ChangeState(ShipSimulationStates.BoostCharge, 0f);
                }
            }
            else if (State == ShipSimulationStates.BoostCharge)
            {
                ChangeState(ShipSimulationStates.Normal, 0f);
            }

            if (IsTumbling())
            {
                BrakeBoost.Clear();
                return;
            }

            if (Input.ThrustAmount > 0f && Input.BrakeAmount > 0f)
            {
                BrakeBoost.IsCharging = true;
                BrakeBoost.IsDischarging = false;
                BrakeBoost.BrakeBoostTime += Thrust.BrakeBoostTimeMultiplier * DeltaTime;
                BrakeBoost.ClearBoostingTime();
            }
            else if (Input.ThrustAmount > 0f && BrakeBoost.BrakeBoostTime > 0f && State != ShipSimulationStates.BoostCharge)
            {
                if (BrakeBoost.IsCharging)
                {
                    ++BrakeBoostActivationCount;
                }

                BrakeBoost.IsCharging = false;
                BrakeBoost.IsDischarging = true;
                BrakeBoost.BrakeBoostTime -= DeltaTime;
                if (BrakeBoost.BrakeBoostTime < 0f)
                {
                    BrakeBoost.BrakeBoostTime = 0f;
                }

                BrakeBoost.BoostingTime += DeltaTime;
                BrakeBoost.DetachTime += DeltaTime;
            }
            else
            {
                BrakeBoost.Clear();
            }

            if (BrakeBoost.BrakeBoostTime > Thrust.BrakeBoostMaxTime)
            {
                BrakeBoost.Clear();
                ChangeState(ShipSimulationStates.Stalled, -Crash.StallTime);
                ++OverheatCount;
            }
        }

        /// <summary>
        /// The original's UpdateSound, at the end of the tick's forces. Hover eases from 1 at the ground down to 0.2 at HeightDeviationC2,
        /// then to 0.001 at three times that height.
        /// </summary>
        private void UpdateSoundLevels()
        {
            bool IsHovering = State != ShipSimulationStates.Tumble && State != ShipSimulationStates.EMPed && State != ShipSimulationStates.Stalled;
            if (Ground.IsPlaneValid && IsHovering)
            {
                float Height = Ground.Height;
                float C2 = AntiGravity.HeightDeviationC2;
                if (Height < C2)
                {
                    SoundLevels.Hover = Math.Clamp(1f - 0.8f * Height / C2, 0f, 1f);
                }
                else if (Height < 3f * C2)
                {
                    SoundLevels.Hover = Math.Clamp(0.2f - 0.199f * (Height - C2) / (2f * C2), 0f, 1f);
                }
                else
                {
                    SoundLevels.Hover = 0.001f;
                }
            }
            else
            {
                SoundLevels.Hover = 1f;
            }

            Vector3 TailToCamera = GetSafeNormal(CameraLocation - PhysicsState.Position);
            float TailCosine = Math.Clamp(Vector3.Dot(TailToCamera, -PhysicsState.LocalX), -1f, 1f);
            SoundLevels.DirectThrust = MathF.Acos(TailCosine) / MathF.PI;

            if (BrakeBoost.BrakeBoostTime > 0f)
            {
                SoundLevels.Thrust = 0f;
                SoundLevels.BrakeBoost = Math.Clamp(BrakeBoost.BrakeBoostTime / Thrust.BrakeBoostMaxTime, 0f, 1f);
            }
            else
            {
                float FullThrust = Thrust.ThrustForce * ThrustUpgradeMultiplier * Thrust.MaxBoostFactor * Thrust.MaxBoostFactor;
                SoundLevels.Thrust = Math.Clamp(Forces.ThrustForce.Length() / FullThrust, 0f, 1f);
                SoundLevels.BrakeBoost = 0f;
            }

            SoundLevels.Speed = Math.Clamp(PhysicsState.LinearVelocityMagnitude / (2f * MaxSpeed), 0f, 1f);
            SoundLevels.Strafe = SmoothedRollAmount * Math.Clamp(PhysicsState.LinearVelocityMagnitude / MaxSpeed, -1f, 1f);
        }

        /// <summary>
        /// Turns the horizontal velocity toward the nose, and rolls the ship by the sideways part of that change.
        /// </summary>
        private void ComputeCentripetal()
        {
            Vector3 HorizontalForward = GetSafeNormal(PhysicsState.LocalHorizontalX);
            Vector3 VelocityDirection = PhysicsState.LinearVelocityHorizontalDirection;
            float Sine = VelocityDirection.Y * HorizontalForward.X - VelocityDirection.X * HorizontalForward.Y;
            float Cosine = Vector3.Dot(VelocityDirection, HorizontalForward);
            if (Cosine < 0f)
            {
                Cosine = -Cosine;
                Sine = -Sine;
            }

            float TurnWeight = Centripetal.TurningWeight * AITurningMultiplier * TurningWeightUpgradeMultiplier;
            float TurnSine = Math.Clamp(TurnWeight * TimeAdjustment * DeltaTime * Cosine * Sine, -1f, 1f);
            float TurnCosine = MathF.Sqrt(1f - TurnSine * TurnSine);
            Vector3 Velocity = PhysicsState.LinearVelocity;
            float TurnedVelocityX = Velocity.X * TurnCosine + Velocity.Y * TurnSine;
            float TurnedVelocityY = Velocity.Y * TurnCosine - Velocity.X * TurnSine;
            Forces.CentripetalVelocityChange = new Vector3(TurnedVelocityX - Velocity.X, TurnedVelocityY - Velocity.Y, 0f);

            float RollWeight = Centripetal.CentripetalRollWeight;
            if (Ground.IsPlaneValid)
            {
                RollWeight *= Math.Clamp(1f - 2f * GetAngleFromUp(Ground.PlaneNormal), 0f, 1f);
            }
            else
            {
                RollWeight *= 0.5f;
            }

            float SidewaysVelocityChange = Vector3.Dot(Forces.CentripetalVelocityChange, PhysicsState.LocalY);
            Forces.CentripetalRollTorque = PhysicsState.LocalX * (SidewaysVelocityChange * RollWeight / (TimeAdjustment * DeltaTime) * UserTorque.RollingTorque);
        }

        /// <summary>
        /// Cancels gravity, along the ground normal while hovering upright. The world's gravity keeps its dilated pace on a time-adjusted ship,
        /// so the force is divided by the square of the time adjustment that the applied forces are multiplied by.
        /// </summary>
        private void ComputeNegativeGravity()
        {
            if (IsHoveringUpright())
            {
                Forces.NegativeGravityForce = Ground.PlaneNormal * (-ShipWorld.GravityZ * Physics.Mass);
            }
            else
            {
                Forces.NegativeGravityForce = new Vector3(0f, 0f, -ShipWorld.GravityZ * Physics.Mass);
            }

            Forces.NegativeGravityForce /= TimeAdjustment * TimeAdjustment;
        }

        /// <summary>
        /// Holds the hover height along the ground normal. In the air it pulls down with one and a half gravity.
        /// Like the negative gravity, it is divided by the square of the time adjustment.
        /// </summary>
        private void ComputeAntiGravity()
        {
            if (IsHoveringUpright())
            {
                float CorrectedHeight = Ground.Height - AntiGravity.MaxHeightCorrection * GetRollHeightCorrectionFactor();
                float HoverStrength = GetAntiGravityHeightFactor(CorrectedHeight) * GetAntiGravityAngleFactor();
                Forces.AntiGravityForce = Ground.PlaneNormal * (-ShipWorld.GravityZ * HoverStrength * Physics.Mass);
            }
            else
            {
                Forces.AntiGravityForce = new Vector3(0f, 0f, AirborneAntiGravityScale * ShipWorld.GravityZ * Physics.Mass);
            }

            Forces.AntiGravityForce /= TimeAdjustment * TimeAdjustment;
        }

        private bool IsHoveringUpright()
        {
            return Ground.IsPlaneValid && Ground.PlaneNormal.Z > 0f && PhysicsState.LocalZ.Z > 0f;
        }

        /// <summary>
        /// Gravities pushed by the hover at this height. Strong push near the ground, 0 at HeightDeviationC1, then a pull down.
        /// The engine's hover scale scales the push at the ground, and the curve up to HeightDeviationC3 with it.
        /// </summary>
        private float GetAntiGravityHeightFactor(float Height)
        {
            float C1 = AntiGravity.HeightDeviationC1;
            float C2 = AntiGravity.HeightDeviationC2;
            float C3 = AntiGravity.HeightDeviationC3;
            float C4 = AntiGravity.HeightDeviationC4;
            float C5 = AntiGravity.HeightDeviationC5 * AntiGravityUpgradeMultiplier;
            float C6 = AntiGravity.HeightDeviationC6;
            float C7 = AntiGravity.HeightDeviationC7;

            if (Height <= 0f)
            {
                return C5;
            }

            if (Height < C3)
            {
                float SquareWeight = (C1 * C4 + C5) / (C3 * C3);
                return SquareWeight * Height * Height + (C4 - 2f * C3 * SquareWeight) * Height + C5;
            }

            if (Height < (C4 * C1 + C6) / C4)
            {
                return (Height - C1) * C4;
            }

            if (Height < C2)
            {
                return C6;
            }

            if (Height < (C7 * C2 - 1.5f - C6) / C7)
            {
                return (Height - C2) * C7 + C6;
            }

            return -1.5f;
        }

        /// <summary>
        /// Full hover on gentle slopes, weaker past HeightDeviationAngleC1, none on a ceiling.
        /// </summary>
        private float GetAntiGravityAngleFactor()
        {
            float GroundAngle = GetAngleFromUp(Ground.PlaneNormal);
            if (GroundAngle > HalfPi)
            {
                return 0f;
            }

            if (GroundAngle > AntiGravity.HeightDeviationAngleC1)
            {
                return 1f - 0.8f * (GroundAngle - AntiGravity.HeightDeviationAngleC1) / (HalfPi - AntiGravity.HeightDeviationAngleC1);
            }

            return 1f;
        }

        /// <summary>
        /// Share of MaxHeightCorrection taken off the measured height while the ship rolls against the ground at speed:
        /// the hover pushes as if the ground were closer, so the ship rides higher.
        /// </summary>
        private float GetRollHeightCorrectionFactor()
        {
            float SpeedFactor = Math.Clamp(PhysicsState.LinearVelocityMagnitude / 3000f, 0f, 1f);
            float RollAngle = MathF.Abs(GetAngleBetween(Ground.PlaneNormal, PhysicsState.LocalY) - HalfPi);
            if (RollAngle > 0f && RollAngle < HalfPi)
            {
                return RollAngle * SpeedFactor * (2f / MathF.PI);
            }

            return 0f;
        }

        /// <summary>
        /// Forward thrust, braking against the velocity, or reverse once slow, from the smoothed thrust and brake.
        /// Charging the brake boost brakes, and reverses once slow, like the brake alone; the first frame of a reverse still has the low speed boost, as in the original.
        /// </summary>
        private void ComputeThrust()
        {
            if (Ground.Height > Thrust.MaxThrustHeight)
            {
                return;
            }

            float AttitudeFactor = 1f;
            if (!IsInFreeFlight)
            {
                float PitchDeviation = MathF.Abs(PhysicsState.LocalAngleUp.X - HalfPi) / Thrust.MaxPitch;
                float RollDeviation = MathF.Abs(PhysicsState.LocalAngleUp.Y - HalfPi) / Thrust.MaxRoll;
                AttitudeFactor = Math.Clamp(10f * (1f - MathF.Max(PitchDeviation, RollDeviation)), 0f, 1f) * 0.8f + 0.2f;
            }

            float BoostFactor = GetBoostFactor();
            float ThrustMultiplier = AttitudeFactor * BoostFactor * BoostFactor;

            if (BrakeBoost.IsDischarging)
            {
                ThrustMultiplier *= GetBrakeBoostMultiplier();
            }

            float ThrustDirection = 1f;
            if (!BrakeBoost.IsCharging && (SmoothedBrakeAmount <= 0f || SmoothedThrustAmount > 0f))
            {
                IsReversing = false;
                ThrustMultiplier *= Math.Clamp(SmoothedThrustAmount - SmoothedBrakeAmount, 0f, 1f);
            }
            else if (!IsReversing && PhysicsState.LinearVelocityMagnitude >= 0.05f * MaxSpeed)
            {
                Forces.ThrustForce -= PhysicsState.LinearVelocityDirection * (Thrust.BrakingForce * BrakeUpgradeMultiplier * SmoothedBrakeAmount);
                ThrustDirection = 0f;
            }
            else
            {
                IsReversing = true;
                ThrustMultiplier *= SmoothedBrakeAmount;
                ThrustDirection = -0.9f;
            }

            Forces.ThrustForce += PhysicsState.LocalX * (ThrustDirection * Thrust.ThrustForce * ThrustUpgradeMultiplier * AIThrustMultiplier * ThrustMultiplier);

            if (Ground.IsPlaneValid && !IsInFreeFlight)
            {
                bool IsThrustingIntoSlope = Ground.PlaneNormal.X * Forces.ThrustForce.X + Ground.PlaneNormal.Y * Forces.ThrustForce.Y < 0f;
                if (GetAngleFromUp(Ground.PlaneNormal) > Thrust.MaxHillAngle && IsThrustingIntoSlope)
                {
                    Forces.ThrustForce = Vector3.Zero;
                }
            }
            else
            {
                Forces.ThrustForce.Z = 0f;
            }
        }

        /// <summary>
        /// Extra thrust at low forward speed, MaxBoostFactor at rest down to 1 at BoostVelocityThreshold of the top speed.
        /// </summary>
        private float GetBoostFactor()
        {
            float ForwardSpeed = MathF.Max(Vector3.Dot(PhysicsState.LinearVelocity, PhysicsState.LocalX), 0f);
            float BoostSpeed = Thrust.BoostVelocityThreshold * MaxSpeed;
            if (ForwardSpeed < BoostSpeed && !IsReversing)
            {
                return Thrust.MaxBoostFactor + (1f - Thrust.MaxBoostFactor) * ForwardSpeed / BoostSpeed;
            }

            return 1f;
        }

        /// <summary>
        /// Thrust multiplier while a brake boost is spent. An engine upgrade raises the thrust force but keeps only its square root during the boost.
        /// </summary>
        public float GetBrakeBoostMultiplier()
        {
            return Thrust.BrakeBoostMultiplier / MathF.Sqrt(ThrustUpgradeMultiplier) * BrakeUpgradeMultiplier;
        }

        /// <summary>
        /// Scales the thrust and the drag, and moves the top speed with them.
        /// </summary>
        public void SetAIMultipliers(float NewAIThrustMultiplier, float NewAIDragMultiplier)
        {
            AIThrustMultiplier = NewAIThrustMultiplier;
            AIDragMultiplier = NewAIDragMultiplier;
            UpdateMaxSpeed();
        }

        /// <summary>
        /// Scales the simulation by the vehicle's performance parts, as the original applies a vehicle profile.
        /// The wings set the thrust from their thrust scale, the turning weight, steering torque and roll push from their maneuverability,
        /// and the forward drag from their air resistance. The engine adds its thrust multiplier on top and sets the hover.
        /// The hull sets the damage scales and divides the thrust by its mass. The brakes set the braking force. The top speed follows.
        /// </summary>
        public void ApplyPerformanceParts()
        {
            ThrustUpgradeMultiplier = 1f + (Wings.ThrustScale - 1f) * Thrust.ThrustUpgradeModifier;
            TurningWeightUpgradeMultiplier = Wings.ManeuverabilityScale;
            TurningTorqueUpgradeMultiplier = Wings.ManeuverabilityScale;
            LateralForceUpgradeMultiplier = Wings.ManeuverabilityScale;
            ForwardDragUpgradeMultiplier = Wings.AirResistanceScale;

            ThrustUpgradeMultiplier *= 1f + (Engine.ThrustMultiplier - 1f) * Thrust.ThrustUpgradeModifier;
            AntiGravityUpgradeMultiplier = Engine.AntiGravityMultiplier;

            StrengthUpgradeMultiplier = Hull.Strength;
            MassUpgradeMultiplier = Hull.MassScale;
            ThrustUpgradeMultiplier /= 1f + (Hull.MassScale - 1f) * HullMassThrustLoss;
            Damage.SetHullScales(StrengthUpgradeMultiplier, MassUpgradeMultiplier);

            BrakeUpgradeMultiplier = 1f + (Brakes.BrakeScale - 1f) * Thrust.BrakeUpgradeModifier;
            UpdateMaxSpeed();
        }

        /// <summary>
        /// A bot's ship keeps only its engine's hover. Its other upgrades go back to 1 until its difficulty sets the engine and brake power.
        /// </summary>
        public void ApplyBotPerformanceParts()
        {
            ThrustUpgradeMultiplier = 1f;
            BrakeUpgradeMultiplier = 1f;
            TurningWeightUpgradeMultiplier = 1f;
            TurningTorqueUpgradeMultiplier = 1f;
            LateralForceUpgradeMultiplier = 1f;
            ForwardDragUpgradeMultiplier = 1f;
            AntiGravityUpgradeMultiplier = Engine.AntiGravityMultiplier;
            StrengthUpgradeMultiplier = 1f;
            MassUpgradeMultiplier = 1f;
            Damage.SetHullScales(StrengthUpgradeMultiplier, MassUpgradeMultiplier);
            UpdateMaxSpeed();
        }

        /// <summary>
        /// Above 1, raises the thrust force by ThrustUpgradeModifier per unit of power, and the top speed with it.
        /// </summary>
        public void SetEnginePower(float EnginePower)
        {
            ThrustUpgradeMultiplier = 1f + (EnginePower - 1f) * Thrust.ThrustUpgradeModifier;
            UpdateMaxSpeed();
        }

        /// <summary>
        /// Above 1, raises the braking force by BrakeUpgradeModifier per unit of power.
        /// </summary>
        public void SetBrakePower(float BrakePower)
        {
            BrakeUpgradeMultiplier = 1f + (BrakePower - 1f) * Thrust.BrakeUpgradeModifier;
        }

        private void UpdateMaxSpeed()
        {
            MaxSpeed = MathF.Sqrt(2f * AIThrustMultiplier * ThrustUpgradeMultiplier * Thrust.ThrustForce / (GetForwardDragCoefficient() * AIDragMultiplier));
        }

        /// <summary>
        /// The vehicle's forward drag coefficient with the resistance of the attached projectiles, scaled by the wings' air resistance.
        /// </summary>
        public float GetForwardDragCoefficient()
        {
            return (AirDrag.ForwardDragCoefficient + ForwardDragAdjustment) * ForwardDragUpgradeMultiplier;
        }

        /// <summary>
        /// Quadratic drag on each local axis. Under a fifth of the top speed, a braking force slows the ship to a stop.
        /// </summary>
        private void ComputeAirDrag()
        {
            float SpeedRatio = PhysicsState.LinearVelocityMagnitude / MaxSpeed;
            if (SpeedRatio > 0.2f)
            {
                Vector3 Velocity = PhysicsState.LinearVelocity;
                float ForwardSpeed = Vector3.Dot(PhysicsState.LocalX, Velocity);
                float RightSpeed = Vector3.Dot(PhysicsState.LocalY, Velocity);
                float UpSpeed = Vector3.Dot(PhysicsState.LocalZ, Velocity);
                float ForwardDrag = 0.5f * GetForwardDragCoefficient() * AIDragMultiplier * ForwardSpeed * MathF.Abs(ForwardSpeed);
                float RightDrag = 0.5f * AirDrag.RightDragCoefficient * AIDragMultiplier * RightSpeed * MathF.Abs(RightSpeed);
                float UpDrag = 0.5f * AirDrag.UpDragCoefficient * AIDragMultiplier * UpSpeed * MathF.Abs(UpSpeed);
                Forces.AirDragForce -= PhysicsState.LocalX * ForwardDrag + PhysicsState.LocalY * RightDrag + PhysicsState.LocalZ * UpDrag;
            }
            else
            {
                Forces.AirDragForce -= PhysicsState.LinearVelocityDirection * (Thrust.BrakingForce * BrakeUpgradeMultiplier * SpeedRatio);
            }
        }

        /// <summary>
        /// Rolls and pitches the ship toward the ground plane, weaker with height.
        /// </summary>
        private void ComputeGroundCompensationTorque()
        {
            if (!Ground.IsPlaneValid)
            {
                return;
            }

            float RollHeightFactor = GetCompensationHeightFactor(GroundCompensationTorque.RollCompensationHeightC1, GroundCompensationTorque.RollCompensationHeightC2, GroundCompensationTorque.RollCompensationHeightC3);
            float RollError = (GetAngleBetween(Ground.PlaneNormal, PhysicsState.LocalY) - HalfPi) * (2f / MathF.PI);
            Forces.RollGroundCompensationTorque = PhysicsState.LocalX * (RollError * RollHeightFactor * GroundCompensationTorque.RollGroundOrientationCompensationTorque);

            float PitchHeightFactor = GetCompensationHeightFactor(GroundCompensationTorque.PitchCompensationHeightC1, GroundCompensationTorque.PitchCompensationHeightC2, GroundCompensationTorque.PitchCompensationHeightC3);
            float PitchError = (GetAngleBetween(Ground.PlaneNormal, PhysicsState.LocalX) - HalfPi) * (2f / MathF.PI);
            Forces.PitchGroundCompensationTorque = -PhysicsState.LocalY * (PitchError * PitchHeightFactor * GroundCompensationTorque.PitchGroundOrientationCompensationTorque);
        }

        /// <summary>
        /// 1 up to C1, 0 past C2, and between them a curve that starts with slope C3.
        /// </summary>
        private float GetCompensationHeightFactor(float C1, float C2, float C3)
        {
            float Height = Ground.Height;
            if (Height <= 0f)
            {
                return 0f;
            }

            if (Height <= C1)
            {
                return 1f;
            }

            if (Height > C2)
            {
                return 0f;
            }

            float SquareWeight = (C3 * (C1 - C2) - 1f) / ((C1 - C2) * (C1 - C2));
            float LinearWeight = C3 - 2f * SquareWeight * C1;
            float ConstantWeight = -(LinearWeight * C2 + SquareWeight * C2 * C2);

            return (SquareWeight * Height + LinearWeight) * Height + ConstantWeight;
        }

        /// <summary>
        /// Turns the ship's up toward the world's up while it is in the air or high above the ground.
        /// </summary>
        private void ComputeHorizontalOrientationTorque()
        {
            if (Ground.IsPlaneValid && Ground.Height <= HorizontalCompensationTorque.OrientationCompensationHeight)
            {
                return;
            }

            Vector3 LocalZ = PhysicsState.LocalZ;
            float TorqueStrength = (UserTorque.PitchingTorque + UserTorque.RollingTorque) * HorizontalCompensationTorque.OrientationCompensationWeight;
            Forces.HorizontalOrientationTorque = new Vector3(LocalZ.Y, -LocalZ.X, 0f) * TorqueStrength;
        }

        /// <summary>
        /// Slows roll and pitch while upright or flying freely, and yaw always.
        /// </summary>
        private void ComputeAngularDampTorque()
        {
            Vector3 AngularVelocity = PhysicsState.AngularVelocity;
            Vector3 YawDampTorque = new Vector3(0f, 0f, -AngularVelocity.Z * AngularDampTorque.AngularVelocityYawDampFactor);
            if (PhysicsState.LocalZ.Z > 0f || IsInFreeFlight)
            {
                Vector3 HorizontalForward = PhysicsState.LocalHorizontalX;
                Vector3 HorizontalRight = PhysicsState.LocalHorizontalY;
                Vector3 RollDampTorque = HorizontalForward * (-Vector3.Dot(AngularVelocity, HorizontalForward) * AngularDampTorque.AngularVelocityRollDampFactor);
                Vector3 PitchDampTorque = HorizontalRight * (-Vector3.Dot(AngularVelocity, HorizontalRight) * AngularDampTorque.AngularVelocityPitchDampFactor);
                Forces.AngularDampTorque = RollDampTorque + PitchDampTorque + YawDampTorque;
            }
            else
            {
                Forces.AngularDampTorque = YawDampTorque;
            }
        }

        /// <summary>
        /// The pitch input pitches the ship around its right axis. Steering yaws around the world's up, weaker at speed.
        /// Steering and the roll input roll the ship up to MaxRollAngle.
        /// </summary>
        private void ComputeUserTorque()
        {
            Forces.UserPitchTorque = PhysicsState.LocalY * (UserTorque.PitchingTorque * Input.PitchAmount);

            float RollAmount = GetRollAmount();
            float RollAngle = PhysicsState.LocalAngleUp.Y - HalfPi;
            if (RollAngle * RollAmount > 0f)
            {
                RollAmount *= Math.Clamp(1f - MathF.Abs(RollAngle) / UserTorque.MaxRollAngle, 0.1f, 1f);
            }

            Forces.UserRollTorque = -PhysicsState.LocalX * (UserTorque.RollingTorque * RollAmount * GetUserRollAngleGain());

            float SpeedFactor = Math.Clamp(1f - PhysicsState.LinearVelocityMagnitude / MaxSpeed, 0f, 1f);
            float TurnGain = (1f - UserTorque.TurningSpeedFraction) + UserTorque.TurningSpeedFraction * SpeedFactor;
            Forces.UserTurnTorque = new Vector3(0f, 0f, Input.TurnAmount * TurnGain * UserTorque.TurningTorque * TurningTorqueUpgradeMultiplier);
        }

        /// <summary>
        /// Part of the steering plus the roll input, at most full roll.
        /// </summary>
        private float GetRollAmount()
        {
            return Math.Clamp(Input.TurnAmount * TurnToRollWeight + SmoothedRollAmount, -1f, 1f);
        }

        /// <summary>
        /// Rolling torque grows with the roll angle, up to UserRollAngleC1 times when on the side.
        /// </summary>
        private float GetUserRollAngleGain()
        {
            float RollAngle = MathF.Abs(PhysicsState.LocalAngleUp.Y - HalfPi);
            if (RollAngle >= HalfPi)
            {
                return UserTorque.UserRollAngleC1;
            }

            return 1f + (UserTorque.UserRollAngleC1 - 1f) * RollAngle * (2f / MathF.PI);
        }

        /// <summary>
        /// Damps the velocity across the hover plane near the ground, and the climb above it.
        /// </summary>
        private void ComputeVerticalVelocityDamp()
        {
            float HeightAlongNormal = 0f;
            if (Ground.IsPlaneValid && Ground.PlaneNormal.Z != 0f && PhysicsState.LocalZ.Z > 0f)
            {
                HeightAlongNormal = Ground.Height / Ground.PlaneNormal.Z;
            }

            float VerticalSpeed = PhysicsState.LinearVelocity.Z;
            float MaxDamp = VerticalVelocityDamp.MaxVerticalVelocityDamp;
            float Damp = (GetHoverVelocityDamp() * PhysicsState.LocalZ.Z + VerticalVelocityDamp.VerticalVelocityDampC4 * VerticalSpeed) * MaxDamp;
            if (HeightAlongNormal > 300f && VerticalSpeed > 0f)
            {
                Damp += VerticalVelocityDamp.VerticalVelocityDampC5 * MaxDamp * VerticalSpeed;
            }

            Forces.VerticalVelocityDampForce = new Vector3(0f, 0f, Physics.Mass * Damp);
        }

        /// <summary>
        /// Damp of the velocity along the hover plane's normal, full up to C2 and gone at C3.
        /// </summary>
        private float GetHoverVelocityDamp()
        {
            float C1 = VerticalVelocityDamp.VerticalVelocityDampC1;
            float C2 = VerticalVelocityDamp.VerticalVelocityDampC2;
            float C3 = VerticalVelocityDamp.VerticalVelocityDampC3;
            Vector3 HoverNormal = Vector3.Cross(PhysicsState.LocalX, PhysicsState.LocalHorizontalY);
            float HoverNormalSpeed = Vector3.Dot(HoverNormal, PhysicsState.LinearVelocity);
            float FullDamp = MathF.Max(PhysicsState.LinearVelocityMagnitude * C1 / 1600f, 10f * C1) + C1;
            float Height = Ground.Height;

            if (Height <= 0f)
            {
                return 0f;
            }

            if (Height < C2)
            {
                return FullDamp * HoverNormalSpeed;
            }

            if (Height < C3)
            {
                return (FullDamp - (Height - C2) * FullDamp / (C3 - C2)) * HoverNormalSpeed;
            }

            return 0f;
        }

        /// <summary>
        /// Steering or rolling while upside down pushes the ship up.
        /// </summary>
        private void ComputeUprightForce()
        {
            if (PhysicsState.LocalZ.Z < 0f)
            {
                float SteeringAmount = MathF.Abs(GetRollAmount());
                Forces.UprightForce = new Vector3(0f, 0f, SteeringAmount * UprightForce.UprightForce * -PhysicsState.LocalZ.Z);
            }
        }

        /// <summary>
        /// The roll input pushes the velocity toward the ship's horizontal right, more at speed. The push never makes the ship faster.
        /// </summary>
        private void ComputeLateralForce()
        {
            Vector3 Velocity = PhysicsState.LinearVelocity;
            float Speed = PhysicsState.LinearVelocityMagnitude;
            float SpeedFraction = Math.Clamp(Speed / MaxSpeed, -1f, 1f);
            float Push = TimeAdjustment * DeltaTime * SmoothedRollAmount * SpeedFraction * LateralForce.LateralForce * LateralForceUpgradeMultiplier;
            Vector3 PushedVelocity = Velocity + PhysicsState.LocalHorizontalY * Push;

            if (PushedVelocity.Length() > Speed)
            {
                PushedVelocity = GetSafeNormal(PushedVelocity) * Speed;
            }

            Forces.CentripetalVelocityChange += PushedVelocity - Velocity;
        }

        /// <summary>
        /// Each attached rocket pushes the ship along its own direction by its thrust: along the ship's horizontal nose and side by their multipliers,
        /// and along the world's up by the up multiplier when the rocket points up, the down multiplier otherwise.
        /// It turns the ship by the lever from the ship's center to the rocket, scaled on each of the ship's axes.
        /// The original game measures the lever in its physics units and scales the torque back by the same 50, so simulation units are kept here.
        /// </summary>
        private void ComputeAttachedRocketForces()
        {
            foreach (Rocket AttachedRocket in ListAttachedRocket)
            {
                float ThrustAmount = AttachedRocket.ThrustAmount;
                Vector3 RocketDirection = ShipSimulationSpace.ToSimulationAxes(AttachedRocket.Direction);
                Vector3 Lever = ShipSimulationSpace.ToSimulationUnits(AttachedRocket.Position) - PhysicsState.Position;
                Vector3 LeverTorque = Vector3.Cross(Lever, RocketDirection * AttachedProjectile.RocketTorqueMultiplier);
                float RollTorque = Vector3.Dot(LeverTorque, PhysicsState.LocalX) * AttachedProjectile.RollTorqueScale;
                float PitchTorque = Vector3.Dot(LeverTorque, PhysicsState.LocalY) * AttachedProjectile.PitchTorqueScale;
                float YawTorque = Vector3.Dot(LeverTorque, PhysicsState.LocalZ) * AttachedProjectile.YawTorqueScale;
                Vector3 ScaledTorque = PhysicsState.LocalX * RollTorque + PhysicsState.LocalY * PitchTorque + PhysicsState.LocalZ * YawTorque;
                Forces.ProjectilesTorque += ScaledTorque * (ThrustAmount * AttachedProjectile.ProjectileWeightMultiplier);

                float UpMultiplier = AttachedProjectile.RocketDownMultiplier;
                if (RocketDirection.Z >= 0f)
                {
                    UpMultiplier = AttachedProjectile.RocketUpMultiplier;
                }

                float ForwardPush = Vector3.Dot(RocketDirection, PhysicsState.LocalHorizontalX) * AttachedProjectile.RocketForwardMultiplier;
                float SidePush = Vector3.Dot(RocketDirection, PhysicsState.LocalHorizontalY) * AttachedProjectile.RocketSideMultiplier;
                Vector3 Push = PhysicsState.LocalHorizontalX * ForwardPush + PhysicsState.LocalHorizontalY * SidePush + Vector3.UnitZ * (RocketDirection.Z * UpMultiplier);
                Forces.ProjectilesForce += Push * (ThrustAmount * AttachedProjectile.RocketPull);
            }
        }

        /// <summary>
        /// While the brake boost is spent and the ship still moves the way it did on the previous tick, the boost shakes off attached projectiles.
        /// A bot loses one per detach rate share of a second spent boosting. A player loses one per frame of the original game while the forward acceleration
        /// passes the threshold, and one more per detach step above it.
        /// </summary>
        private void ShakeOffAttachedProjectiles()
        {
            if (BrakeBoost.BoostingTime <= 0f || DeltaTime <= 0f || Vector3.Dot(PreviousLinearVelocity, PhysicsState.LinearVelocity) <= 0f)
            {
                return;
            }

            if (IsBot)
            {
                float DetachInterval = 1f / AttachedProjectile.AIDetachRate;
                while (BrakeBoost.DetachTime * AttachedProjectile.AIDetachRate > 1f)
                {
                    DetachOneProjectile();
                    BrakeBoost.DetachTime -= DetachInterval;
                }

                return;
            }

            float ForwardAcceleration = (PhysicsState.LinearVelocityMagnitude - PreviousLinearVelocityMagnitude) / DeltaTime;
            while (ForwardAcceleration > AttachedProjectile.DetachAccelerationThreshold)
            {
                BrakeBoost.PendingDetachCount += NativeFramesPerSecond * RealDeltaTime;
                ForwardAcceleration -= AttachedProjectile.DetachAccelerationStep;
            }

            while (BrakeBoost.PendingDetachCount >= 1f)
            {
                DetachOneProjectile();
                BrakeBoost.PendingDetachCount -= 1f;
            }
        }

        /// <summary>
        /// A ship behind an active barrier, rolling a barrel, charging its brake boost or kinematic takes no projectile, and magnets do not pull it.
        /// </summary>
        public bool CanAttachProjectile()
        {
            return !HasActiveBarrier && State != ShipSimulationStates.BarrelLeft && State != ShipSimulationStates.BarrelRight && !BrakeBoost.IsCharging && !IsKinematic();
        }

        /// <summary>
        /// The body is kinematic from a reset's teleport until the reset ends. The original game leaves kinematic ships out of the weapons' reach.
        /// </summary>
        public bool IsKinematic()
        {
            return World.GetBody(Body).Kinematic;
        }

        /// <summary>
        /// The original's four weapon points, on the ship's own axes in simulation units: the first pair, then the second, each point followed by its mirror.
        /// </summary>
        public List<Vector3> GetListLocalWeaponPoint()
        {
            List<Vector3> ListLocalWeaponPoint = new List<Vector3>();
            ListLocalWeaponPoint.Add(new Vector3(Physics.FirstWeaponPointForward, Physics.FirstWeaponPointSide, Physics.FirstWeaponPointUp));
            ListLocalWeaponPoint.Add(new Vector3(Physics.FirstWeaponPointForward, -Physics.FirstWeaponPointSide, Physics.FirstWeaponPointUp));
            ListLocalWeaponPoint.Add(new Vector3(Physics.SecondWeaponPointForward, Physics.SecondWeaponPointSide, Physics.SecondWeaponPointUp));
            ListLocalWeaponPoint.Add(new Vector3(Physics.SecondWeaponPointForward, -Physics.SecondWeaponPointSide, Physics.SecondWeaponPointUp));

            return ListLocalWeaponPoint;
        }

        /// <summary>
        /// Where a blast pushes the ship: the body's center, or the weapon point closest to the blast center, on the ship's own axes in simulation units.
        /// </summary>
        public Vector3 GetLocalPushPoint(Vector3 BlastCenter)
        {
            Vector3 ClosestPushPoint = Vector3.Zero;
            float ClosestDistanceSquared = Vector3.DistanceSquared(PhysicsState.Position, BlastCenter);
            foreach (Vector3 LocalWeaponPoint in GetListLocalWeaponPoint())
            {
                float DistanceSquared = Vector3.DistanceSquared(PhysicsState.Position + GetTurnedOffset(LocalWeaponPoint), BlastCenter);
                if (DistanceSquared < ClosestDistanceSquared)
                {
                    ClosestDistanceSquared = DistanceSquared;
                    ClosestPushPoint = LocalWeaponPoint;
                }
            }

            return ClosestPushPoint;
        }

        /// <summary>
        /// A point on the ship's own axes turned with the ship, as an offset from its center in simulation units.
        /// </summary>
        public Vector3 GetTurnedOffset(Vector3 LocalPoint)
        {
            return PhysicsState.LocalX * LocalPoint.X + PhysicsState.LocalY * LocalPoint.Y + PhysicsState.LocalZ * LocalPoint.Z;
        }

        /// <summary>
        /// The rocket's resistance adds to the forward drag, which lowers the top speed.
        /// </summary>
        public void AttachRocket(Rocket AttachedRocket, float AttachResistance)
        {
            ListAttachedRocket.Add(AttachedRocket);
            ForwardDragAdjustment += AttachResistance;
            UpdateMaxSpeed();
        }

        public void RemoveAttachedRocket(Rocket DetachedRocket, float AttachResistance)
        {
            ListAttachedRocket.Remove(DetachedRocket);
            ForwardDragAdjustment -= AttachResistance;
            UpdateMaxSpeed();
        }

        /// <summary>
        /// The magnet's resistance adds to the forward drag, which lowers the top speed, and its count raises the magnet stage.
        /// </summary>
        public void AttachMagnet(Magnet AttachedMagnet, float AttachResistance)
        {
            ListAttachedMagnet.Add(AttachedMagnet);
            ForwardDragAdjustment += AttachResistance;
            UpdateMaxSpeed();
        }

        public void RemoveAttachedMagnet(Magnet DetachedMagnet, float AttachResistance)
        {
            ListAttachedMagnet.Remove(DetachedMagnet);
            ForwardDragAdjustment -= AttachResistance;
            UpdateMaxSpeed();
        }

        /// <summary>
        /// Lets go of the attached magnet farthest from the ship's center, or of the rocket that hooked the ship first when no magnet is attached.
        /// </summary>
        public void DetachOneProjectile()
        {
            Magnet FarthestMagnet = null;
            float FarthestDistanceSquared = 0f;
            foreach (Magnet AttachedMagnet in ListAttachedMagnet)
            {
                float DistanceSquared = Vector3.DistanceSquared(ShipSimulationSpace.ToSimulationUnits(AttachedMagnet.Position), PhysicsState.Position);
                if (DistanceSquared > FarthestDistanceSquared)
                {
                    FarthestMagnet = AttachedMagnet;
                    FarthestDistanceSquared = DistanceSquared;
                }
            }

            if (FarthestMagnet != null)
            {
                FarthestMagnet.Detach();
            }
            else if (ListAttachedRocket.Count > 0)
            {
                ListAttachedRocket[0].Detach();
            }
        }

        public void DetachAllProjectiles()
        {
            while (ListAttachedRocket.Count > 0)
            {
                ListAttachedRocket[0].Detach();
            }

            while (ListAttachedMagnet.Count > 0)
            {
                ListAttachedMagnet[0].Detach();
            }
        }

        /// <summary>
        /// Attached magnets weigh the ship down, and the weight scale sets how much of it acts.
        /// Their summed offsets along the ship's right axis, capped, lever their weight into a roll torque, full at heights from 400 to 800 above the track
        /// and fading out below 100 and above 1000, with a turn around the world's up that grows with the roll away from level. The torque acts only above a ground plane.
        /// Their squared offsets add to the roll inertia, fully from 400 above the track and fading out down to 200.
        /// While the hover and the gravity cancelling push up, each unit of weight takes a share of them away.
        /// </summary>
        private void ComputeAttachedMagnetWeight(float WeightScale)
        {
            float OffsetSum = 0f;
            float SquaredOffsetSum = 0f;
            foreach (Magnet AttachedMagnet in ListAttachedMagnet)
            {
                float SideOffset = Vector3.Dot(ShipSimulationSpace.ToSimulationUnits(AttachedMagnet.Position) - PhysicsState.Position, PhysicsState.LocalY);
                OffsetSum += SideOffset;
                SquaredOffsetSum += SideOffset * SideOffset;
            }

            float Weight = GetAttachedMagnetWeight(ListAttachedMagnet.Count);
            Vector3 WeightLever = PhysicsState.LocalY * Math.Clamp(OffsetSum, -MaxMagnetWeightOffset, MaxMagnetWeightOffset);
            Vector3 WeightTorque = Vector3.Cross(WeightLever, new Vector3(0f, 0f, -Weight)) * (GetMagnetWeightTorqueHeightFactor() * AttachedProjectile.MagnetWeightTorque);
            float YawTorque = WeightTorque.Length() * (PhysicsState.LocalAngleUp.Y - HalfPi) * MagnetWeightYawScale;
            if (Ground.IsPlaneValid)
            {
                Forces.ProjectilesTorque += (WeightTorque + Vector3.UnitZ * YawTorque) * WeightScale;
            }

            AttachedMagnetRollInertia = GetMagnetWeightInertiaHeightFactor() * Weight * SquaredOffsetSum * MagnetWeightRollInertiaScale * WeightScale;

            float LiftMultiplier = 1f - Weight * WeightScale * MagnetWeightLiftLoss;
            if (Forces.AntiGravityForce.Z > 0f)
            {
                Forces.AntiGravityForce *= LiftMultiplier;
            }

            if (Forces.NegativeGravityForce.Z > 0f)
            {
                Forces.NegativeGravityForce *= LiftMultiplier;
            }
        }

        /// <summary>
        /// None weighs 0 and one weighs 1. The weight then rises along a parabola that flattens at the full weight count, where it reaches the max magnet weight.
        /// </summary>
        private float GetAttachedMagnetWeight(int MagnetCount)
        {
            if (MagnetCount <= 0)
            {
                return 0f;
            }

            if (MagnetCount >= FullMagnetWeightCount)
            {
                return AttachedProjectile.MaxMagnetWeight;
            }

            float MissingShare = (FullMagnetWeightCount - MagnetCount) / (FullMagnetWeightCount - 1f);

            return 1f + (AttachedProjectile.MaxMagnetWeight - 1f) * (1f - MissingShare * MissingShare);
        }

        private float GetMagnetWeightTorqueHeightFactor()
        {
            if (Ground.Height < 100f || Ground.Height >= 1000f)
            {
                return 0f;
            }

            if (Ground.Height < 400f)
            {
                return (Ground.Height - 100f) / 300f;
            }

            if (Ground.Height < 800f)
            {
                return 1f;
            }

            return 1f - (Ground.Height - 800f) / 200f;
        }

        private float GetMagnetWeightInertiaHeightFactor()
        {
            if (Ground.Height < 200f)
            {
                return 0f;
            }

            if (Ground.Height < 400f)
            {
                return (Ground.Height - 200f) / 200f;
            }

            return 1f;
        }

        /// <summary>
        /// Forces and torques act over the frame, on a body whose roll inertia includes the attached magnets'. The centripetal turn changes the velocity directly.
        /// A time-adjusted ship's forces scale with the square of its time adjustment, and its velocity changes and top spin with the adjustment.
        /// The velocity changes a time lapse's ramps left are added once.
        /// </summary>
        private void ApplyForces()
        {
            float SquaredTimeAdjustment = TimeAdjustment * TimeAdjustment;
            BodyReference ShipBody = World.GetBody(Body);
            ShipBody.LocalInertia.InverseInertiaTensor.ZZ = 1f / (Physics.RollInertia + AttachedMagnetRollInertia);
            ShipBody.ApplyLinearImpulse(ShipSimulationSpace.ToWorldUnits(Forces.GetForceSum()) * (SquaredTimeAdjustment * DeltaTime));
            ShipBody.ApplyAngularImpulse(ShipSimulationSpace.ToWorldAxes(Forces.GetTorqueSum()) * (SquaredTimeAdjustment * DeltaTime));

            BodyVelocity Velocity = ShipBody.Velocity;
            Velocity.Linear += ShipSimulationSpace.ToWorldUnits(Forces.CentripetalVelocityChange * TimeAdjustment + TimeDilatorLinearVelocityChange);
            Velocity.Angular += ShipSimulationSpace.ToWorldAxes(TimeDilatorAngularVelocityChange);
            TimeDilatorLinearVelocityChange = Vector3.Zero;
            TimeDilatorAngularVelocityChange = Vector3.Zero;

            float MaxAngularVelocity = GetMaxAngularVelocity() * TimeAdjustment;
            float AngularSpeed = Velocity.Angular.Length();
            if (AngularSpeed > MaxAngularVelocity)
            {
                Velocity.Angular *= MaxAngularVelocity / AngularSpeed;
            }

            ShipBody.Velocity = Velocity;
            ShipBody.Awake = true;
        }

        /// <summary>
        /// A barrel roll lets the ship spin faster.
        /// </summary>
        private float GetMaxAngularVelocity()
        {
            if (State == ShipSimulationStates.BarrelLeft || State == ShipSimulationStates.BarrelRight)
            {
                return Physics.MaxAngularVelocity * BarrelRoll.AngularVelocityMultiplier;
            }

            return Physics.MaxAngularVelocity;
        }

        private static Vector3 GetLocalAxis(Vector3 SimulationAxis, Quaternion Orientation)
        {
            Vector3 WorldAxis = Vector3.Transform(ShipSimulationSpace.ToWorldAxes(SimulationAxis), Orientation);

            return ShipSimulationSpace.ToSimulationAxes(WorldAxis);
        }

        /// <summary>
        /// The original's FInterpTo, which each frame moves the value toward the target by Speed times the frame's world time of the gap, snapping once close.
        /// The tick runs the frames of the original game its real time holds, each with its share of the tick's world time, so the value follows at the same pace at any frame rate.
        /// </summary>
        private float GetInterpolatedValue(float Value, float Target, float Speed)
        {
            float Gap = Target - Value;
            if (DeltaTime == 0f || Gap == 0f)
            {
                return Value;
            }

            if (Gap * Gap < 1e-4f)
            {
                return Target;
            }

            float FrameCount = NativeFramesPerSecond * RealDeltaTime;
            float FrameShare = Math.Clamp(Speed * DeltaTime / FrameCount, 0f, 1f);

            return Value + (1f - MathF.Pow(1f - FrameShare, FrameCount)) * Gap;
        }

        public static Vector3 GetSafeNormal(Vector3 Value)
        {
            float SquareLength = Value.LengthSquared();
            if (SquareLength < 1e-8f)
            {
                return Vector3.Zero;
            }

            return Value / MathF.Sqrt(SquareLength);
        }

        private static float GetAngleFromUp(Vector3 Direction)
        {
            return MathF.Acos(Math.Clamp(Direction.Z, -1f, 1f));
        }

        private static float GetAngleBetween(Vector3 First, Vector3 Second)
        {
            return MathF.Acos(Math.Clamp(Vector3.Dot(First, Second), -1f, 1f));
        }
    }
}
