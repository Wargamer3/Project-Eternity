using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Drives one ship along the racing track: finds its segment and moves the destination. On the track, it predicts
    /// one input per frame in turn: the thrust, then the turn, then the roll.
    /// Off the track, or with the destination far to the side, it turns and thrusts toward the destination with one controller each,
    /// and rolls back toward the track edge with a third. It pitches toward a destination above it and down when high above the track or over a jump.
    /// When slow, it may brake boost, which takes over the thrust and brake. Rubber banding sets the speed it aims for while predicting
    /// and scales its thrust and drag. The bot also uses its weapon on the other ships, and a vampire predicts toward its prey instead of along the track,
    /// or stops and turns back when the prey it would chase is behind it. Before the race starts, the bot only charges its brake boost for the start.
    /// A vampire keeps its difficulty's vampire thrust instead of rubber banding and aims for its lap speed or its prey's, a fifth faster.
    /// With too many magnets on its ship, the bot stops predicting, and its magnets wear out faster while no player is close.
    /// A bot that is stuck, off course or makes no progress is reset, which ends its frame; it holds no input until the reset ends,
    /// then finds its segment again if it left it. A bot recovering from a weapon hit only keeps its thrust, even during a reset,
    /// and still notices a reset that starts or ends meanwhile. Contacts clear its turn and thrust controllers.
    /// The ship state is read in simulation space.
    /// </summary>
    public class RacingBot
    {
        public enum InputCycles { Thrust, Turn, Roll }

        private readonly Vehicule Ship;
        private readonly AIShipConstants AIShip;
        private readonly AIConstants AI;
        private readonly BotConstants Bot;
        private readonly BotDifficultyConstants BotDifficulty;
        private readonly Vector3 VehicleBoundingBox;
        private readonly BotPath Path;
        private readonly BotDestination Destination;
        private readonly BotDesiredSpeed DesiredSpeed;
        private readonly FlightController TurnController;
        private readonly FlightController ThrustController;
        private readonly FlightController RollController;
        private readonly BotTurnPrediction TurnPrediction;
        private readonly BotThrustPrediction ThrustPrediction;
        private readonly BotRollPrediction RollPrediction;
        private readonly BotBrakeBoost BrakeBoost;
        private readonly BotRubberBand RubberBand;
        private readonly BotHunter Hunter;
        private readonly BotCombat Combat;
        private readonly BotModeScore ModeScore;
        private readonly RaceStandings Standings;
        private readonly RaceProgress OwnProgress;
        private readonly RaceResets Resets;
        private readonly BotResetCheck ResetCheck;
        private readonly BotWeaponHit WeaponHit;
        private readonly BotPersonality Personality;
        private InputCycles InputCycle;
        private bool IsOnTrack;
        private bool ShouldPredict;
        private float FaceToDesiredAngle;
        private float TargetSpeed;
        private float NewTurn;
        private float NewThrust;
        private float NewBrake;
        private float NewPitch;
        private float NewRoll;
        private float CurrentThrust;
        /// <summary>
        /// Set while the bot pitches down for being high above the track.
        /// </summary>
        private bool IsTooHighToBoost;
        /// <summary>
        /// Cosine between the ground's normal and the nose, 0 without ground. Kept while the bot is high above the track.
        /// </summary>
        private float FacingGroundCosine;
        private bool HasChosenStartingLineBoost;
        /// <summary>
        /// Set while its ship is being reset, whether the bot asked for it or a reset volume did, so that the bot finds its segment again afterwards.
        /// </summary>
        private bool IsWaitingForReset;
        /// <summary>
        /// Set once the bot has slowed down for the end of its race. A bot that takes over a ship that has already finished never does.
        /// </summary>
        private bool HasFinishedRace;
        /// <summary>
        /// Set once the bot has taken its vampire thrust, after its ship became a vampire.
        /// </summary>
        private bool HasBecomeVampire;
        /// <summary>
        /// Seconds since the ship last touched something, as read on the previous frame.
        /// </summary>
        private float LastTimeSinceContact;
        /// <summary>
        /// Set from a contact until the bot has touched nothing for the recovery time.
        /// </summary>
        private bool HadCollision;
        /// <summary>
        /// Set when the turn and thrust controllers must be cleared before their next input.
        /// </summary>
        private bool ShouldResetControllers;
        /// <summary>
        /// With more magnets on its ship than this, the bot no longer predicts its flight.
        /// </summary>
        private readonly int TooManyMagnetsToPredict;

        /// <summary>
        /// AIShip comes with the ship's vehicle, which must be the ship's own: the bot changes its constants. DriverSkill and Combativeness go from 0 to 1,
        /// AimingSkill from 0 to 2.
        /// DesiredRank is the place among the bots the rubber banding steers the bot toward, from 1.
        /// Every bot of a vampire race is a hunter, which hunts once its ship is a vampire.
        /// </summary>
        public RacingBot(Vehicule Ship, RaceStandings Standings, RaceProgress OwnProgress, RaceWeapons Weapons, RaceResets Resets, ShipWorld World, AIShipConstants AIShip,
            float DriverSkill, float AimingSkill, float Combativeness, int DesiredRank, BotDifficultyConstants BotDifficulty, bool IsHunter)
        {
            this.Ship = Ship;
            this.AIShip = AIShip;
            this.Standings = Standings;
            this.OwnProgress = OwnProgress;
            this.Resets = Resets;
            OwnProgress.DesiredRank = DesiredRank;
            OwnProgress.DriverSkill = DriverSkill;

            AI = new AIConstants();
            Bot = new BotConstants();
            this.BotDifficulty = BotDifficulty;
            Personality = new BotPersonality(AI, Bot, BotDifficulty, AimingSkill, Combativeness, IsHunter);
            OwnProgress.Personality = Personality;
            SetUpBotShip(Ship.Simulation);

            PhysicsConstants ShipPhysics = Ship.Simulation.Physics;
            float BoundingBoxWidth = ShipPhysics.CollisionRadius * 2f * AI.VehicleBoundingBoxScale;
            VehicleBoundingBox = new Vector3(BoundingBoxWidth, BoundingBoxWidth, ShipPhysics.CollisionHalfHeight * 2f * AI.VehicleBoundingBoxScale);
            float HalfBoundingBoxWidth = VehicleBoundingBox.X * 0.5f;

            Path = new BotPath(Standings.Track.GetClosestSegment(Ship.Simulation.PhysicsState.Position), BotDifficulty, DriverSkill);
            Destination = new BotDestination(Path, AI, Bot, VehicleBoundingBox);
            DesiredSpeed = new BotDesiredSpeed(Path, AIShip, Bot);
            TurnController = new FlightController(AIShip.TurnP, AIShip.TurnI, AIShip.TurnD, Bot.FlightControllerMemoryLength);
            ThrustController = new FlightController(AIShip.ThrustP, AIShip.ThrustI, AIShip.ThrustD, Bot.FlightControllerMemoryLength);
            RollController = new FlightController(AIShip.RollP, AIShip.RollI, AIShip.RollD, Bot.FlightControllerMemoryLength);

            Hunter = new BotHunter(Ship, OwnProgress, AI, HalfBoundingBoxWidth, Standings.Track.LapDistance);
            ResetCheck = new BotResetCheck(Ship, OwnProgress, Resets, Hunter, Path, AI);
            BotPredictor Predictor = new BotPredictor(Ship.Simulation, Path, AI, VehicleBoundingBox, Hunter, Weapons.WeaponSettings);
            TurnPrediction = new BotTurnPrediction(Predictor, Path, AI);
            ThrustPrediction = new BotThrustPrediction(Predictor, Ship.Simulation, AI, Bot);
            RollPrediction = new BotRollPrediction(Predictor);
            BrakeBoost = new BotBrakeBoost(Ship.Simulation, Path, Predictor, AI, Bot, BotDifficulty, AIShip, Personality, DriverSkill);
            RubberBand = new BotRubberBand(Ship.Simulation, OwnProgress, Standings, DesiredSpeed, AI, BotDifficulty, DesiredRank);
            ModeScore = new BotModeScore(Ship, OwnProgress, Standings, Weapons, Path, Predictor, AI, Bot, BotDifficulty);
            Combat = new BotCombat(Ship, OwnProgress, Standings, Weapons, World, AI, BotDifficulty, Personality, Destination, BrakeBoost, Hunter, ModeScore, HalfBoundingBoxWidth);
            WeaponHit = new BotWeaponHit(AI, BotDifficulty, Standings.RaceMode);
            OwnProgress.WeaponHit = WeaponHit;
            InputCycle = InputCycles.Thrust;
            HasChosenStartingLineBoost = false;
            IsWaitingForReset = false;
            IsTooHighToBoost = false;
            FacingGroundCosine = 0f;
            HasFinishedRace = OwnProgress.IsFinished;
            HasBecomeVampire = false;
            LastTimeSinceContact = Ship.Simulation.TimeSinceContact;
            HadCollision = false;
            ShouldResetControllers = false;
            TooManyMagnetsToPredict = AIShip.TooManyMagnets;
        }

        /// <summary>
        /// The bot levels its ship harder in the air, applies the vehicle's pitch settings for bots,
        /// keeps only the engine's hover of the performance parts, and gives the ship the difficulty's engine, brake, turning and damage settings.
        /// A bot never barrel rolls.
        /// </summary>
        private void SetUpBotShip(ShipSimulation Simulation)
        {
            Simulation.HorizontalCompensationTorque.OrientationCompensationWeight = Bot.OrientationCompensationWeight;
            Simulation.AngularDampTorque.AngularVelocityPitchDampFactor *= AIShip.PitchDampMultiplier;
            Simulation.UserTorque.PitchingTorque *= AIShip.PitchingTorqueMultiplier;
            Simulation.ApplyBotPerformanceParts();
            Simulation.SetEnginePower(BotDifficulty.EnginePower);
            Simulation.SetBrakePower(BotDifficulty.BrakePower);
            Simulation.AITurningMultiplier = GetTurningModifier();
            Simulation.Damage.ForceScaling = GetForceScaling();
            Simulation.IsBot = true;
        }

        private float GetTurningModifier()
        {
            switch (BotDifficulty.Difficulty)
            {
                case BotDifficultyConstants.Difficulties.Beginner:
                    return AIShip.BeginnerTurningModifier;

                case BotDifficultyConstants.Difficulties.Expert:
                    return AIShip.ExpertTurningModifier;

                case BotDifficultyConstants.Difficulties.Master:
                    return AIShip.MasterTurningModifier;

                case BotDifficultyConstants.Difficulties.TopMaster:
                    return AIShip.TopMasterTurningModifier;
            }

            return AIShip.StandardTurningModifier;
        }

        /// <summary>
        /// The ship type's damage scale for the difficulty, lowered in a velocity race, then raised for each place the bot is desired at
        /// behind the bots of normal durability.
        /// </summary>
        private float GetForceScaling()
        {
            float ForceScaling = GetImpactForceDampening();
            if (Standings.RaceMode == RacingMap.RaceModes.Velocity)
            {
                ForceScaling *= BotDifficulty.VelocityModeForceDampening;
            }

            return ForceScaling + MathF.Max(OwnProgress.DesiredRank - AI.NumAIWithNormalDurability, 0) * AI.ImpactForceIncreasePerRank;
        }

        private float GetImpactForceDampening()
        {
            switch (BotDifficulty.Difficulty)
            {
                case BotDifficultyConstants.Difficulties.Beginner:
                    return AIShip.BeginnerImpactForceDampening;

                case BotDifficultyConstants.Difficulties.Expert:
                    return AIShip.ExpertImpactForceDampening;

                case BotDifficultyConstants.Difficulties.Master:
                    return AIShip.MasterImpactForceDampening;

                case BotDifficultyConstants.Difficulties.TopMaster:
                    return AIShip.TopMasterImpactForceDampening;
            }

            return AIShip.StandardImpactForceDampening;
        }

        public void Update(float DeltaTime)
        {
            if (!Standings.Countdown.IsRacing())
            {
                UpdateStartingLine(DeltaTime);
                return;
            }

            OwnProgress.MagnetWearMultiplier = GetMagnetWearMultiplier();
            UpdateCollisionRecovery();
            if (Ship.Simulation.IsBeingReset)
            {
                IsWaitingForReset = true;
            }

            if (WeaponHit.IsRecovering())
            {
                RecoverFromWeaponHit(DeltaTime);
                return;
            }

            if (Ship.Simulation.IsBeingReset)
            {
                HoldStill();
                return;
            }

            if (IsWaitingForReset)
            {
                EndReset();
            }

            if (OwnProgress.IsFinished && !HasFinishedRace)
            {
                FinishRace();
            }

            ShipPhysicsState PhysicsState = Ship.Simulation.PhysicsState;
            Vector3 Location = PhysicsState.Position;
            Vector3 Nose = Location + PhysicsState.LocalX * VehicleBoundingBox.X;

            if (Ship.IsVampire && !HasBecomeVampire)
            {
                BecomeVampire();
            }

            BrakeBoost.UpdateTimers(DeltaTime);
            Path.IsFarBehindPlayers = ModeScore.IsFarBehindPlayers();
            Path.UpdateCurrentSegment(Location, AI.OutOfTrackZThreshold);
            if (OwnProgress.IsLeadingToNextCheckpoint(Path.CurrentSegment))
            {
                OwnProgress.ResetSegment = Path.CurrentSegment;
            }

            if (!OwnProgress.IsFinished && !Ship.IsVampire)
            {
                RubberBand.Update(DeltaTime, Location, PhysicsState.LinearVelocityMagnitude, BrakeBoost.NeedsBoost, Path.IsJumpAhead());
            }

            OwnProgress.DesiredSpeed = RubberBand.DesiredSpeed;
            IsOnTrack = Path.CurrentSegment.IsInside(Location, 0f);
            ShouldPredict = IsOnTrack && Ship.Simulation.MagnetStage <= TooManyMagnetsToPredict;
            Destination.Update(Nose, PhysicsState.LocalY);

            ResetCheck.Update(DeltaTime, Nose, Destination.Location);
            if (ResetCheck.ShouldResetAI())
            {
                Resets.ResetShip(Ship);
                ResetCheck.Restart();
                IsWaitingForReset = true;
                return;
            }

            Vector3 DesiredDirection = Destination.Location - Nose;
            if (Hunter.HasPrey)
            {
                DesiredDirection = Hunter.TargetDestination - Nose;
            }

            FaceToDesiredAngle = GetFaceToDesiredAngle(PhysicsState, DesiredDirection);
            TargetSpeed = RubberBand.DesiredSpeed;
            if (Ship.IsVampire)
            {
                TargetSpeed = GetVampireTargetSpeed();
            }

            if (!ShouldPredict)
            {
                float PathSpeed = DesiredSpeed.GetDesiredSpeed(Location, PhysicsState.LinearVelocity, PhysicsState.LinearVelocityMagnitude, Nose, Destination.Location, IsOnTrack);
                TargetSpeed = PathSpeed * RubberBand.GetRankBasedSpeedModifier();
            }

            ResetControllersAfterCollision();
            UpdateTurn(DeltaTime, PhysicsState, Nose);
            UpdatePitch(PhysicsState, DesiredDirection);
            UpdateRoll(DeltaTime, PhysicsState, Nose);
            NewPitch = Math.Clamp(NewPitch, -1f, 1f);
            UpdateThrust(DeltaTime, PhysicsState, DesiredDirection);
            SmoothThrust(Bot.ThrustSmoother * DeltaTime);
            ConvertNegativeThrustToBrake();

            BrakeBoost.UpdateNeedsBoost(PhysicsState.LinearVelocityMagnitude, RubberBand.SpeedMultiplier, Ship.Simulation.MagnetStage, IsTooHighToBoost);
            ApplyBrakeBoostCommand(BrakeBoost.GetBrakeBoostCommand(DeltaTime, NewTurn, NewRoll));
            ApplyInputs();

            AdvanceInputCycle();
            ModeScore.SetBotState(Nose, NewTurn, NewThrust, NewRoll, IsTooHighToBoost, FacingGroundCosine);
            Combat.Update(DeltaTime);
        }

        /// <summary>
        /// Magnets stuck on the bot's ship wear out faster by the difficulty's multiplier, once more in a knockout race, unless a player is close
        /// (0x82C59778 in default.xex).
        /// </summary>
        private float GetMagnetWearMultiplier()
        {
            if (ModeScore.IsCloseToPlayers())
            {
                return 1f;
            }

            if (Standings.RaceMode == RacingMap.RaceModes.Knockout)
            {
                return BotDifficulty.KillMagnetTimerMultiplier + 1f;
            }

            return BotDifficulty.KillMagnetTimerMultiplier;
        }

        /// <summary>
        /// A vampire takes its difficulty's vampire thrust, which no rubber banding changes afterwards. The race's vampire from the start
        /// also takes less drag and keeps its turning; a converted bot turns as the ship does (FIVampireBot.SetupShipParameters and ChangeToVampire).
        /// </summary>
        private void BecomeVampire()
        {
            if (Ship.IsVampireBot)
            {
                Ship.Simulation.SetAIMultipliers(BotDifficulty.VampireBaseThrust, AI.VampireBotDragMultiplier);
            }
            else
            {
                Ship.Simulation.SetAIMultipliers(BotDifficulty.VampireBaseThrust, Ship.Simulation.AIDragMultiplier);
                Ship.Simulation.AITurningMultiplier = 1f;
            }

            HasBecomeVampire = true;
        }

        /// <summary>
        /// A vampire aims for its standard lap speed, or for the desired speed of the bot it hunts when that is faster, raised by the vampire multiplier
        /// (0x82C77DA8 in default.xex). A player's ship has no desired speed.
        /// </summary>
        private float GetVampireTargetSpeed()
        {
            float VampireSpeed = RubberBand.StandardLapSpeed;
            if (Hunter.HasPrey)
            {
                VampireSpeed = MathF.Max(VampireSpeed, Hunter.PreyProgress.DesiredSpeed);
            }

            return VampireSpeed * AI.VampireSimulationSpeedMultiplier;
        }

        /// <summary>
        /// The bot stops targeting and cruises with less thrust and its usual drag; its rubber banding no longer changes them.
        /// </summary>
        private void FinishRace()
        {
            Combat.DisableTargeting();
            Ship.Simulation.SetAIMultipliers(AI.PostRaceThrustMultiplier, 1f);
            HasFinishedRace = true;
        }

        /// <summary>
        /// After a reset, the bot finds its segment again if it left it and starts its checks over. A reset that could not start ends at once.
        /// </summary>
        private void EndReset()
        {
            Vector3 Location = Ship.Simulation.PhysicsState.Position;
            if (!Path.CurrentSegment.IsInside(Location, 0f))
            {
                Path.Restart(Standings.Track.GetClosestSegment(Location));
            }

            ResetCheck.Restart();
            IsWaitingForReset = false;
        }

        /// <summary>
        /// A contact asks for the turn and thrust controllers to be cleared, and so does the first frame the bot has touched nothing
        /// for the recovery time since a contact. A contact shows as a time since contact that went down or stays at 0
        /// (0x82D1BD98 and 0x82CBB448 in default.xex).
        /// </summary>
        private void UpdateCollisionRecovery()
        {
            float TimeSinceContact = Ship.Simulation.TimeSinceContact;
            if (TimeSinceContact < LastTimeSinceContact || TimeSinceContact == 0f)
            {
                HadCollision = true;
                ShouldResetControllers = true;
            }

            LastTimeSinceContact = TimeSinceContact;
            if (HadCollision && TimeSinceContact >= AI.RecoveryTime)
            {
                HadCollision = false;
                ShouldResetControllers = true;
            }
        }

        /// <summary>
        /// The controllers forget their errors before the bot's next inputs. The roll controller keeps its own (0x82D17AF8 in default.xex).
        /// </summary>
        private void ResetControllersAfterCollision()
        {
            if (!ShouldResetControllers)
            {
                return;
            }

            TurnController.Clear();
            ThrustController.Clear();
            ShouldResetControllers = false;
        }

        /// <summary>
        /// The bot keeps its last thrust, lets go of the other inputs and has its usual drag. Its other timers and its weapon wait.
        /// </summary>
        private void RecoverFromWeaponHit(float DeltaTime)
        {
            WeaponHit.UpdateRecovery(DeltaTime);
            Ship.Simulation.SetAIMultipliers(Ship.Simulation.AIThrustMultiplier, 1f);
            NewTurn = 0f;
            NewPitch = 0f;
            NewRoll = 0f;
            NewBrake = 0f;
            ApplyInputs();
        }

        private void HoldStill()
        {
            NewTurn = 0f;
            NewPitch = 0f;
            NewRoll = 0f;
            NewThrust = 0f;
            NewBrake = 0f;
            ApplyInputs();
        }

        /// <summary>
        /// Before the start, the bot chooses its start charge once, then holds no input but the charge, which it starts during the countdown.
        /// A vampire bot only runs once its hunt starts, so it never charges at the start.
        /// </summary>
        private void UpdateStartingLine(float DeltaTime)
        {
            if (!HasChosenStartingLineBoost)
            {
                BrakeBoost.ChooseStartingLineBoostAI(Path);
                HasChosenStartingLineBoost = true;
            }

            NewTurn = 0f;
            NewPitch = 0f;
            NewRoll = 0f;
            NewThrust = 0f;
            NewBrake = 0f;
            ApplyBrakeBoostCommand(BrakeBoost.GetStartingLineBoostCommand(DeltaTime, OwnProgress.Rank));
            ApplyInputs();
        }

        /// <summary>
        /// Degrees between the nose and the desired direction seen from above the ship, negative when it is on the side opposite LocalY.
        /// </summary>
        private static float GetFaceToDesiredAngle(ShipPhysicsState PhysicsState, Vector3 DesiredDirection)
        {
            Vector3 Up = PhysicsState.LocalZ;
            Vector3 FlatDirection = DesiredDirection - Up * Vector3.Dot(Up, DesiredDirection);
            if (FlatDirection.LengthSquared() < 1e-8f)
            {
                return 0f;
            }

            float Cosine = Math.Clamp(Vector3.Dot(PhysicsState.LocalX, Vector3.Normalize(FlatDirection)), -1f, 1f);
            float Angle = MathF.Acos(Cosine) * 180f / MathF.PI;

            if (Vector3.Dot(PhysicsState.LocalY, DesiredDirection) < 0f)
            {
                return -Angle;
            }

            return Angle;
        }

        /// <summary>
        /// A hunter whose prey is behind turns fully toward the side it is on.
        /// While predicting with the destination ahead, the turn changes only on its cycle.
        /// Otherwise the controller turns toward the destination; small outputs are dropped so the ship holds its line.
        /// </summary>
        private void UpdateTurn(float DeltaTime, ShipPhysicsState PhysicsState, Vector3 Nose)
        {
            if (Hunter.IsPreyBehind)
            {
                NewTurn = -1f;
                if (Vector3.Dot(PhysicsState.LocalY, Hunter.RearPreyLocation - Nose) > 0f)
                {
                    NewTurn = 1f;
                }

                return;
            }

            if (ShouldPredict && MathF.Abs(FaceToDesiredAngle) < 90f)
            {
                if (InputCycle == InputCycles.Turn)
                {
                    NewTurn = Math.Clamp(TurnPrediction.GetPredictedTurn(NewRoll, NewThrust, AI.PredictionLookaheadTime), -1f, 1f);
                }

                return;
            }

            TurnController.Record(FaceToDesiredAngle, DeltaTime);
            NewTurn = TurnController.GetOutput();

            if (MathF.Abs(NewTurn) < 0.1f)
            {
                NewTurn = 0f;
            }

            NewTurn = Math.Clamp(NewTurn, -1f, 1f);
        }

        /// <summary>
        /// A hunter whose prey is not moving away along the desired direction, and that has no aimed shot, pitches toward the prey.
        /// Otherwise the bot pushes its nose down over a jump or when high above the track's center line, which keeps it from boosting,
        /// and pulls it up toward a destination above it while over ground.
        /// </summary>
        private void UpdatePitch(ShipPhysicsState PhysicsState, Vector3 DesiredDirection)
        {
            IsTooHighToBoost = false;
            Vector3 Direction = ShipSimulation.GetSafeNormal(DesiredDirection);
            if (Hunter.HasPrey && !Combat.IsAimed && !Hunter.IsPreyMovingAway(DesiredDirection))
            {
                NewPitch = -2f * Direction.Z;
                return;
            }

            if (Path.CurrentSegment.IsJump)
            {
                IsTooHighToBoost = true;
                NewPitch = Bot.JumpPitch;
                return;
            }

            NewPitch = 0f;
            float HeightAboveTrack = PhysicsState.Position.Z - Path.CurrentSegment.GetHeight(PhysicsState.Position);
            if (HeightAboveTrack > Bot.PitchDownHeightAboveTrack)
            {
                IsTooHighToBoost = true;
                NewPitch = HeightAboveTrack * Bot.PitchPerHeightAboveTrack;
                return;
            }

            FacingGroundCosine = 0f;
            if (Ship.Simulation.Ground.IsPlaneValid)
            {
                FacingGroundCosine = Vector3.Dot(Ship.Simulation.Ground.PlaneNormal, PhysicsState.LocalX);
            }

            if (Ship.Simulation.Ground.IsPlaneValid && Direction.Z > 0f)
            {
                NewPitch = Bot.ClimbPitch;
                if (Vector3.Dot(PhysicsState.LocalZ, Direction) >= Bot.ClimbUpCosineThreshold)
                {
                    NewPitch -= Direction.Z;
                }
            }
        }

        /// <summary>
        /// A stuck bot holds its stuck roll. A hunter whose prey is behind rolls with its turn. While predicting, the roll changes only on its cycle,
        /// and a ship without roll prediction stays level. Off the prediction, a hunter with a prey stays level.
        /// Otherwise, at nearly full turn with thrust or some speed the roll follows the turn,
        /// else the controller rolls toward the track from the edge the nose is beyond, less at speed.
        /// Off the prediction is off the track, where the native game checks nothing more.
        /// </summary>
        private void UpdateRoll(float DeltaTime, ShipPhysicsState PhysicsState, Vector3 Nose)
        {
            if (ResetCheck.IsStuck)
            {
                NewRoll = ResetCheck.StuckRoll;
                return;
            }

            if (Hunter.IsPreyBehind)
            {
                NewRoll = NewTurn;
                return;
            }

            if (ShouldPredict)
            {
                if (InputCycle == InputCycles.Roll)
                {
                    NewRoll = 0f;
                    if (AIShip.HasRollPrediction)
                    {
                        NewRoll = RollPrediction.GetPredictedRoll(NewTurn, NewThrust, AI.PredictionLookaheadTime);
                    }
                }

                return;
            }

            if (Hunter.HasPrey)
            {
                NewRoll = 0f;
                return;
            }

            float Speed = PhysicsState.LinearVelocityMagnitude + 0.0001f;
            float MaxSpeed = Ship.Simulation.MaxSpeed + 0.0001f;
            if ((NewThrust > 0.1f || Speed > AIShip.SpeedDesiredMinimum) && MathF.Abs(NewTurn) > 0.9f)
            {
                NewRoll = NewTurn;
                return;
            }

            float SpeedFactor = (MaxSpeed - MathF.Min(Speed, MaxSpeed)) / MaxSpeed;
            RollController.Record(GetTrackEdgeError(Nose), DeltaTime);
            NewRoll = RollController.GetOutput() * SpeedFactor;
        }

        /// <summary>
        /// Distance from the nose to the line of the current segment's side it is on, positive when the track lies toward LocalY of a ship
        /// facing along the segment. The native sign depends on a reach spec direction that was not verified; this one rolls back toward the track.
        /// </summary>
        private float GetTrackEdgeError(Vector3 Nose)
        {
            TrackSegment CurrentSegment = Path.CurrentSegment;
            Vector3 EdgeStart = CurrentSegment.GetStartRightCorner();
            Vector3 EdgeEnd = CurrentSegment.GetEndRightCorner();
            float Sign = 1f;
            if (CurrentSegment.GetLateralOffset(Nose) > 0f)
            {
                EdgeStart = CurrentSegment.GetStartLeftCorner();
                EdgeEnd = CurrentSegment.GetEndLeftCorner();
                Sign = -1f;
            }

            Vector3 Edge = EdgeEnd - EdgeStart;
            float EdgeProgress = Vector3.Dot(Nose - EdgeStart, Edge) / Edge.LengthSquared();

            return Vector3.Distance(Nose, EdgeStart + Edge * EdgeProgress) * Sign;
        }

        /// <summary>
        /// A hunter whose prey is behind brakes while it still moves forward, then lets go.
        /// A released brake boost keeps full thrust until it is spent. The rubber banding may ask for a full brake.
        /// While predicting, the thrust changes only on its cycle.
        /// Otherwise there is no thrust while the destination is behind, and the controller closes the gap to the desired speed;
        /// a negative output brakes.
        /// </summary>
        private void UpdateThrust(float DeltaTime, ShipPhysicsState PhysicsState, Vector3 DesiredDirection)
        {
            if (Hunter.IsPreyBehind)
            {
                NewThrust = 0f;
                if (Vector3.Dot(PhysicsState.LinearVelocity, PhysicsState.LocalX) > 0f)
                {
                    NewThrust = -1f;
                }

                return;
            }

            if (BrakeBoost.IsBoosting)
            {
                NewThrust = 1f;
                BrakeBoost.UpdateBoosting();
                return;
            }

            if (RubberBand.NeedsToBrake && !OwnProgress.IsFinished)
            {
                NewThrust = -1f;
                return;
            }

            if (ShouldPredict)
            {
                if (InputCycle == InputCycles.Thrust)
                {
                    NewThrust = ThrustPrediction.GetPredictedThrust(NewTurn, NewRoll, AI.PredictionLookaheadTime, PhysicsState.LinearVelocityMagnitude, TargetSpeed);
                }

                return;
            }

            if (Vector3.Dot(PhysicsState.LocalX, DesiredDirection) < 0f || MathF.Abs(FaceToDesiredAngle) > 90f)
            {
                NewThrust = 0f;
                return;
            }

            ThrustController.Record(TargetSpeed - PhysicsState.LinearVelocityMagnitude, DeltaTime);
            NewThrust = MathF.Min(ThrustController.GetOutput(), 1f);
        }

        /// <summary>
        /// The thrust in use moves toward the new thrust by at most MaximumChange.
        /// </summary>
        private void SmoothThrust(float MaximumChange)
        {
            float TargetThrust = Math.Clamp(NewThrust, -1f, 1f);

            CurrentThrust += Math.Clamp(TargetThrust - CurrentThrust, -MaximumChange, MaximumChange);
            NewThrust = CurrentThrust;
        }

        private void AdvanceInputCycle()
        {
            switch (InputCycle)
            {
                case InputCycles.Thrust:
                    InputCycle = InputCycles.Turn;
                    break;

                case InputCycles.Turn:
                    InputCycle = InputCycles.Roll;
                    break;

                case InputCycles.Roll:
                    InputCycle = InputCycles.Thrust;
                    break;
            }
        }

        /// <summary>
        /// A negative thrust brakes. The thrust kept for the next frame is never negative.
        /// </summary>
        private void ConvertNegativeThrustToBrake()
        {
            NewThrust = MathF.Min(NewThrust, Bot.ThrustMax);
            NewBrake = 0f;

            if (NewThrust < 0f)
            {
                NewBrake = -NewThrust;
                NewThrust = 0f;
            }
        }

        /// <summary>
        /// Charging holds full thrust and brake together. Releasing lets go of the brake.
        /// </summary>
        private void ApplyBrakeBoostCommand(BotBrakeBoost.BrakeBoostCommands BrakeBoostCommand)
        {
            switch (BrakeBoostCommand)
            {
                case BotBrakeBoost.BrakeBoostCommands.Charge:
                    NewThrust = 1f;
                    NewBrake = 1f;
                    break;

                case BotBrakeBoost.BrakeBoostCommands.Release:
                    NewThrust = 1f;
                    NewBrake = 0f;
                    break;
            }
        }

        private void ApplyInputs()
        {
            ShipInput Input = Ship.Simulation.Input;

            Input.TurnAmount = NewTurn;
            Input.ThrustAmount = NewThrust;
            Input.BrakeAmount = NewBrake;
            Input.PitchAmount = NewPitch;
            Input.RollAmount = NewRoll;
        }
    }
}
