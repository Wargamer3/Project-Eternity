using System;
using System.Numerics;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A bot's use of its weapon, from the native combat AI. Each update, the bot lets go of fire once its weapon has shot.
    /// A cable bot then handles its cable out: it throws the back spear or plants it, and a vampire fully retracts its cable once it missed
    /// or after its time out. Otherwise the bot keeps a target it still sees in its flight cone, or scores the fire and the alternate fire against every ship
    /// and picks the best above the minimum. A targeted mode shoots once its front aims within the mode's error of the target, scaled by the bot's aim.
    /// A bot in a smoke screen takes no other combat action. A vampire then hunts its prey.
    /// Positions are in simulation units.
    /// </summary>
    public class BotCombat
    {
        public enum FiringSockets { None, Front, Back }

        /// <summary>
        /// Subtracted from the score of a bot target that aims for one of the first places ahead of this bot, so bots spare the leading bots.
        /// </summary>
        private const float LeadingBotTargetPenalty = 5f;
        /// <summary>
        /// A bot target recovering from a weapon hit, or carrying fewer magnets than HitTargetMagnetCount but at least one, is worth this much.
        /// </summary>
        private const float HitTargetScoreMultiplier = 0.5f;
        private const int HitTargetMagnetCount = 3;
        /// <summary>
        /// Weight of the squared distance over the squared range in a close target's score.
        /// </summary>
        private const float TargetDistanceWeight = 0.7f;
        /// <summary>
        /// Score added per rank the target is ahead of this bot.
        /// </summary>
        private const float TargetRankWeight = 0.1f;
        /// <summary>
        /// A target at least this squared distance away is worth a cluster mine.
        /// </summary>
        private const float FarTargetDistanceSquared = 4000000f;
        /// <summary>
        /// The vampire weapons wait this fraction of their retry delay.
        /// </summary>
        private const float VampireRetryDelayMultiplier = 0.01f;
        /// <summary>
        /// The vampire weapons wait this share of the pickup firing delay.
        /// </summary>
        private const float VampirePickupFiringDelayMultiplier = 0.5f;
        /// <summary>
        /// A magnet race doubles the range bots drop mines from.
        /// </summary>
        private const float MagnetRaceMineRangeMultiplier = 2f;
        private const int HighestLeadingBotRank = 3;

        private readonly Vehicule Ship;
        private readonly RaceProgress OwnProgress;
        private readonly RaceStandings Standings;
        private readonly RaceWeapons Weapons;
        private readonly AIConstants AI;
        private readonly BotDifficultyConstants BotDifficulty;
        private readonly BotPersonality Personality;
        private readonly BotDestination Destination;
        private readonly BotBrakeBoost BrakeBoost;
        private readonly BotHunter Hunter;
        private readonly BotModeScore ModeScore;
        private readonly BotLineOfSight LineOfSight;
        private readonly float HalfBoundingBoxWidth;
        private readonly List<BotTargetInfo> ListTargetInfo;
        private readonly List<BotCombatAction> ListAction;
        /// <summary>
        /// The weapon the actions were made for.
        /// </summary>
        private RacingWeapon ActionWeapon = null;
        private BotCombatAction ChosenAction = null;
        private BotTargetInfo AttackTarget = null;
        /// <summary>
        /// The ship the bot last shot at.
        /// </summary>
        private Vehicule LastTargetShip = null;
        private bool IsFiring = false;
        private bool HasTarget = false;
        /// <summary>
        /// Cleared when the bot's ship finishes the race: the bot no longer targets anyone.
        /// </summary>
        private bool IsTargetingEnabled = true;
        /// <summary>
        /// Set when the bot's front shot at its target is aimed this frame.
        /// </summary>
        public bool IsAimed { get; private set; }
        private float VampireCableRetractTimer = 0f;

        public BotCombat(Vehicule Ship, RaceProgress OwnProgress, RaceStandings Standings, RaceWeapons Weapons, ShipWorld World, AIConstants AI,
            BotDifficultyConstants BotDifficulty, BotPersonality Personality, BotDestination Destination, BotBrakeBoost BrakeBoost, BotHunter Hunter, BotModeScore ModeScore, float HalfBoundingBoxWidth)
        {
            this.Ship = Ship;
            this.OwnProgress = OwnProgress;
            this.Standings = Standings;
            this.Weapons = Weapons;
            this.AI = AI;
            this.BotDifficulty = BotDifficulty;
            this.Personality = Personality;
            this.Destination = Destination;
            this.BrakeBoost = BrakeBoost;
            this.Hunter = Hunter;
            this.ModeScore = ModeScore;
            this.HalfBoundingBoxWidth = HalfBoundingBoxWidth;

            ListTargetInfo = new List<BotTargetInfo>();
            ListAction = new List<BotCombatAction>();
            LineOfSight = new BotLineOfSight(Ship, World, AI, HalfBoundingBoxWidth);
        }

        public void Update(float DeltaTime)
        {
            IsAimed = false;
            LineOfSight.Update(DeltaTime);
            VampireCableRetractTimer -= DeltaTime;
            foreach (BotCombatAction ActiveAction in ListAction)
            {
                ActiveAction.RetryTimer -= DeltaTime;
            }

            AddNewTargets();
            UpdateActions();
            ConsiderCombatActions();
            Hunter.Update(ListTargetInfo, LineOfSight);
        }

        /// <summary>
        /// Ships join the standings after the bots are made, such as the player and the vampire.
        /// </summary>
        private void AddNewTargets()
        {
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                if (ShipProgress != OwnProgress && !HasTargetInfo(ShipProgress))
                {
                    ListTargetInfo.Add(new BotTargetInfo(ShipProgress));
                }
            }
        }

        private bool HasTargetInfo(RaceProgress TargetProgress)
        {
            foreach (BotTargetInfo ActiveTargetInfo in ListTargetInfo)
            {
                if (ActiveTargetInfo.TargetProgress == TargetProgress)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A new weapon brings its fire and alternate fire actions, which wait the bot's pickup firing delay times the game's delay multiplier
        /// before their first use, half of it for the vampire modes (0x82D16960 in default.xex).
        /// </summary>
        private void UpdateActions()
        {
            if (Ship.Weapon == ActionWeapon)
            {
                return;
            }

            ActionWeapon = Ship.Weapon;
            ListAction.Clear();
            ChosenAction = null;
            AttackTarget = null;
            HasTarget = false;

            if (ActionWeapon == null)
            {
                return;
            }

            ListAction.Add(new BotCombatAction(false, new BotWeaponModeConstants(BotWeaponModeConstants.GetFireMode(ActionWeapon.WeaponType))));
            ListAction.Add(new BotCombatAction(true, new BotWeaponModeConstants(BotWeaponModeConstants.GetAltFireMode(ActionWeapon.WeaponType))));
            foreach (BotCombatAction NewAction in ListAction)
            {
                NewAction.RetryTimer = GetPickupFiringDelay(NewAction.ModeSettings.FiringMode);
            }
        }

        private float GetPickupFiringDelay(BotWeaponModeConstants.FiringModes FiringMode)
        {
            float PickupFiringDelay = Personality.PickupFiringDelay * AI.GetGameDelayMultiplier(Standings.RaceMode);
            if (FiringMode == BotWeaponModeConstants.FiringModes.Vampire || FiringMode == BotWeaponModeConstants.FiringModes.VampireCable)
            {
                PickupFiringDelay *= VampirePickupFiringDelayMultiplier;
            }

            return PickupFiringDelay;
        }

        public void DisableTargeting()
        {
            StopFiringWeapon();
            IsTargetingEnabled = false;
        }

        /// <summary>
        /// Once its ship has finished, a bot that still targets only handles the cable it has out.
        /// </summary>
        private void ConsiderCombatActions()
        {
            if (!IsTargetingEnabled)
            {
                HasTarget = false;
                return;
            }

            RacingWeapon ShipWeapon = Ship.Weapon;
            if (ShipWeapon == null)
            {
                IsFiring = false;
                HasTarget = false;
                return;
            }

            if (IsFiring && ShipWeapon.IsBusy)
            {
                StopFiringWeapon();
            }

            if (!IsFiring && UpdateCableOut(ShipWeapon))
            {
                return;
            }

            if (OwnProgress.IsFinished)
            {
                return;
            }

            if (Ship.IsInSmoke)
            {
                return;
            }

            if (!ShouldKeepAttackTarget(ShipWeapon))
            {
                StopFiringWeapon();
                ChooseAction();
            }

            if (!HasTarget)
            {
                return;
            }

            BotWeaponModeConstants ModeSettings = ChosenAction.ModeSettings;
            if (ShipWeapon.IsReady && ModeSettings.TargetingType == BotWeaponModeConstants.TargetingTypes.Targeted
                && GetFiringSocket(ModeSettings, AttackTarget.TargetProgress.Ship) == FiringSockets.Front && LineOfSight.IsTargetVisible(AttackTarget)
                && IsInFlightCone(AttackTarget.TargetProgress.Ship.Simulation.PhysicsState.Position))
            {
                IsAimed = IsShotAimed(ModeSettings, AttackTarget.TargetProgress.Ship);
            }

            if ((ModeSettings.TargetingType != BotWeaponModeConstants.TargetingTypes.Targeted || IsAimed) && ShipWeapon.IsReady)
            {
                StartFiringWeapon(true);
            }
        }

        /// <summary>
        /// A cable bot with a cable out throws its back spear at a ship near the one it shot, or plants it in the track when there is none.
        /// A vampire fully retracts its cable once its spear is gone or its time out has passed, and waits while it retracts.
        /// </summary>
        private bool UpdateCableOut(RacingWeapon ShipWeapon)
        {
            if (ShipWeapon.WeaponType == RacingWeapon.WeaponTypes.Cable && ShipWeapon.Ammo > 0)
            {
                if (Weapons.Cables.GetLastCableLaunchedBy(Ship) == null)
                {
                    return false;
                }

                if (LastTargetShip == null || HasShipNearLastTarget())
                {
                    PressAction(ListAction[0]);
                }
                else
                {
                    PressAction(ListAction[1]);
                }

                return true;
            }

            if (ShipWeapon.WeaponType == RacingWeapon.WeaponTypes.CableVampire)
            {
                Cable CurrentCable = Weapons.Cables.GetLastCableLaunchedBy(Ship);
                if (CurrentCable == null)
                {
                    return false;
                }

                if (CurrentCable.IsFullRetracting)
                {
                    return true;
                }

                if (VampireCableRetractTimer < 0f || CurrentCable.FrontSpear.State == CableSpear.SpearStates.Dead)
                {
                    BrakeBoost.DelayBoost(AI.CableDontBoostTime);
                    PressAction(ListAction[0]);
                }

                return true;
            }

            return false;
        }

        private bool HasShipNearLastTarget()
        {
            Vector3 LastTargetPosition = LastTargetShip.Simulation.PhysicsState.Position;
            float CableTargetRangeSquared = AI.CableTargetRange * AI.CableTargetRange;

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule OtherShip = ShipProgress.Ship;
                if (OtherShip != Ship && OtherShip != LastTargetShip
                    && Vector3.DistanceSquared(OtherShip.Simulation.PhysicsState.Position, LastTargetPosition) < CableTargetRangeSquared)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A targeted mode drops a target it no longer sees, that left its flight cone, or that it may no longer shoot.
        /// </summary>
        private bool ShouldKeepAttackTarget(RacingWeapon ShipWeapon)
        {
            if (!HasTarget || AttackTarget == null || ShipWeapon.Ammo <= 0)
            {
                return false;
            }

            BotWeaponModeConstants ModeSettings = ChosenAction.ModeSettings;
            if (ModeSettings.TargetingType != BotWeaponModeConstants.TargetingTypes.Targeted)
            {
                return true;
            }

            return IsValidTarget(ModeSettings, AttackTarget) && LineOfSight.IsTargetVisible(AttackTarget)
                && IsInFlightCone(AttackTarget.TargetProgress.Ship.Simulation.PhysicsState.Position);
        }

        /// <summary>
        /// Whether the target is in the flight cone, seen on the horizontal plane from the nose: within the cone when it is on the same side of the ship
        /// as the destination, within half of it otherwise.
        /// </summary>
        private bool IsInFlightCone(Vector3 TargetLocation)
        {
            ShipPhysicsState PhysicsState = Ship.Simulation.PhysicsState;
            Vector3 Nose = GetNose();
            Vector3 NoseToTarget = TargetLocation - Nose;
            Vector3 TargetDirection = Vector3.Zero;
            if (NoseToTarget.LengthSquared() >= 1e-8f)
            {
                TargetDirection = Vector3.Normalize(NoseToTarget);
            }

            float TargetCosine = Math.Clamp(PhysicsState.LocalX.X * TargetDirection.X + PhysicsState.LocalX.Y * TargetDirection.Y, -1f, 1f);
            bool IsDestinationTowardWing = Vector3.Dot(PhysicsState.LocalY, Destination.Location - Nose) > 0f;
            bool IsTargetTowardWing = Vector3.Dot(PhysicsState.LocalY, NoseToTarget) > 0f;

            if (IsDestinationTowardWing == IsTargetTowardWing)
            {
                return TargetCosine > Personality.FlightConeWidth;
            }

            return TargetCosine > Personality.OutsideFlightConeWidth;
        }

        /// <summary>
        /// The best action above the minimum score becomes the attack, if the bot sees its target.
        /// </summary>
        private void ChooseAction()
        {
            BotCombatAction BestAction = null;
            float BestScore = AI.MinimumTargetingValue;

            foreach (BotCombatAction ActiveAction in ListAction)
            {
                EvaluateAction(ActiveAction);
                if (ActiveAction.Score > BestScore)
                {
                    BestScore = ActiveAction.Score;
                    BestAction = ActiveAction;
                }
            }

            HasTarget = false;
            if (BestAction == null)
            {
                return;
            }

            if (BestAction.ModeSettings.TargetingType == BotWeaponModeConstants.TargetingTypes.Targeted && !LineOfSight.IsTargetVisible(BestAction.Target))
            {
                return;
            }

            ChosenAction = BestAction;
            AttackTarget = BestAction.Target;
            HasTarget = true;
        }

        /// <summary>
        /// A targeted mode keeps its best target's score, a multi targeted one adds the scores of every target.
        /// A mode that finds nothing and must wait before retrying starts its retry timer.
        /// </summary>
        private void EvaluateAction(BotCombatAction ActiveAction)
        {
            BotWeaponModeConstants ModeSettings = ActiveAction.ModeSettings;
            ActiveAction.Score = 0f;
            ActiveAction.Target = null;

            if (ModeSettings.FiringMode == BotWeaponModeConstants.FiringModes.None || ActiveAction.RetryTimer > 0f)
            {
                return;
            }

            float BaseScore = ModeScore.GetBaseScore(ModeSettings);
            if (ModeSettings.TargetingType == BotWeaponModeConstants.TargetingTypes.Untargeted)
            {
                ActiveAction.Score = BaseScore;
            }
            else if (BaseScore >= 0f)
            {
                foreach (BotTargetInfo ActiveTargetInfo in ListTargetInfo)
                {
                    if (!IsValidTarget(ModeSettings, ActiveTargetInfo))
                    {
                        continue;
                    }

                    float TargetScore = GetTargetScore(ModeSettings, ActiveTargetInfo.TargetProgress) + BaseScore;
                    if (ModeSettings.TargetingType == BotWeaponModeConstants.TargetingTypes.MultiTargeted)
                    {
                        ActiveAction.Score += TargetScore;
                    }
                    else if (TargetScore > ActiveAction.Score)
                    {
                        ActiveAction.Score = TargetScore;
                        ActiveAction.Target = ActiveTargetInfo;
                    }
                }
            }

            if (ActiveAction.Score <= 0f && ModeSettings.HasDelayBeforeRetry)
            {
                ActiveAction.RetryTimer = GetRetryDelay(ModeSettings);
            }
        }

        /// <summary>
        /// Below Expert, bots only shoot at the first ships, except with a vampire cable.
        /// The target must be in the mode's range and in the cone of one of its sockets.
        /// </summary>
        private bool IsValidTarget(BotWeaponModeConstants ModeSettings, BotTargetInfo TargetInfo)
        {
            RaceProgress TargetProgress = TargetInfo.TargetProgress;
            if (ModeSettings.FiringMode != BotWeaponModeConstants.FiringModes.VampireCable && BotDifficulty.Difficulty < BotDifficultyConstants.Difficulties.Expert
                && TargetProgress.Rank > AI.LowDifficultyHighestTargetedRank)
            {
                return false;
            }

            if (ModeSettings.TargetingType != BotWeaponModeConstants.TargetingTypes.Targeted
                && ModeSettings.TargetingType != BotWeaponModeConstants.TargetingTypes.MultiTargeted)
            {
                return false;
            }

            float Range = GetRange(ModeSettings.FiringMode);
            float DistanceSquared = Vector3.DistanceSquared(Ship.Simulation.PhysicsState.Position, TargetProgress.Ship.Simulation.PhysicsState.Position);
            if (DistanceSquared >= Range * Range)
            {
                return false;
            }

            return GetFiringSocket(ModeSettings, TargetProgress.Ship) != FiringSockets.None;
        }

        /// <summary>
        /// A projectile mode reaches as far as its projectile flies in the bot's firing solution time limit. The air blast and the EMP reach
        /// their blast's final radius; natively the air blast's is only copied when it fires, but that mode needs no target.
        /// A magnet race doubles the mines' range. Any other mode reaches the contact range (0x82D166E8 in default.xex).
        /// </summary>
        private float GetRange(BotWeaponModeConstants.FiringModes FiringMode)
        {
            switch (FiringMode)
            {
                case BotWeaponModeConstants.FiringModes.CannonBall:
                case BotWeaponModeConstants.FiringModes.ForceShot:
                case BotWeaponModeConstants.FiringModes.Magnet:
                case BotWeaponModeConstants.FiringModes.Cluster:
                case BotWeaponModeConstants.FiringModes.Rocket:
                case BotWeaponModeConstants.FiringModes.Vampire:
                    return Personality.FiringSolutionTimeLimit * GetProjectileSpeed();

                case BotWeaponModeConstants.FiringModes.AirBlast:
                    return Weapons.WeaponSettings.AirBlast.FinalBlastRadius;

                case BotWeaponModeConstants.FiringModes.EMP:
                    return Weapons.WeaponSettings.EMP.FinalBlastRadius;

                case BotWeaponModeConstants.FiringModes.SpearCable:
                case BotWeaponModeConstants.FiringModes.MagnetCable:
                case BotWeaponModeConstants.FiringModes.VampireCable:
                case BotWeaponModeConstants.FiringModes.Barrier:
                    return AI.CableTargetRange;

                case BotWeaponModeConstants.FiringModes.SmokeScreen:
                    return AI.SmokeScreenTargetRange;

                case BotWeaponModeConstants.FiringModes.MagnetMine:
                case BotWeaponModeConstants.FiringModes.ClusterMine:
                    if (Standings.RaceMode == RacingMap.RaceModes.Magnet)
                    {
                        return AI.MineTargetRange * MagnetRaceMineRangeMultiplier;
                    }

                    return AI.MineTargetRange;
            }

            return AI.ContactTargetRange;
        }

        /// <summary>
        /// With no target, the first socket the mode has. With one, the front if the target is within the front cone, else the back if it is within the back cone.
        /// </summary>
        private FiringSockets GetFiringSocket(BotWeaponModeConstants ModeSettings, Vehicule TargetShip)
        {
            if (TargetShip == null)
            {
                if (ModeSettings.IsFrontSocketValid)
                {
                    return FiringSockets.Front;
                }

                if (ModeSettings.IsBackSocketValid)
                {
                    return FiringSockets.Back;
                }

                return FiringSockets.None;
            }

            ShipPhysicsState PhysicsState = Ship.Simulation.PhysicsState;
            Vector3 NoseToTarget = TargetShip.Simulation.PhysicsState.Position - GetNose();
            float Cosine = 1f;
            if (NoseToTarget.LengthSquared() > 1e-8f)
            {
                Cosine = Vector3.Dot(Vector3.Normalize(NoseToTarget), PhysicsState.LocalX);
            }

            if (ModeSettings.IsFrontSocketValid && Cosine >= ModeSettings.FrontConeCosine)
            {
                return FiringSockets.Front;
            }

            if (ModeSettings.IsBackSocketValid && Cosine <= ModeSettings.BackConeCosine)
            {
                return FiringSockets.Back;
            }

            return FiringSockets.None;
        }

        private Vector3 GetNose()
        {
            ShipPhysicsState PhysicsState = Ship.Simulation.PhysicsState;

            return PhysicsState.Position + PhysicsState.LocalX * HalfBoundingBoxWidth;
        }

        /// <summary>
        /// A target the bot leads by too much within the lap counts for nothing; the laps completed are not counted.
        /// A bot target already hit is worth half, and a target in a smoke screen nothing.
        /// A bot target that aims for one of the first places, ahead of this bot's own aim, is spared.
        /// </summary>
        private float GetTargetScore(BotWeaponModeConstants ModeSettings, RaceProgress TargetProgress)
        {
            float DistanceAhead = TargetProgress.LapDistanceLeft - OwnProgress.LapDistanceLeft;
            if (DistanceAhead > BotDifficulty.MaxDistanceAheadForTargeting)
            {
                return 0f;
            }

            float TargetScore = GetModeTargetScore(ModeSettings.FiringMode, TargetProgress) * ModeSettings.UsagePreference;
            if (IsHitBot(TargetProgress))
            {
                TargetScore *= HitTargetScoreMultiplier;
            }

            if (TargetProgress.Ship.IsInSmoke)
            {
                TargetScore = 0f;
            }

            if (IsSparedLeadingBot(ModeSettings.FiringMode, TargetProgress))
            {
                TargetScore -= LeadingBotTargetPenalty;
            }

            return TargetScore;
        }

        private static bool IsHitBot(RaceProgress TargetProgress)
        {
            if (TargetProgress.WeaponHit == null)
            {
                return false;
            }

            int AttachedMagnetCount = TargetProgress.Ship.Simulation.ListAttachedMagnet.Count;

            return TargetProgress.WeaponHit.IsRecovering() || (AttachedMagnetCount > 0 && AttachedMagnetCount < HitTargetMagnetCount);
        }

        private bool IsSparedLeadingBot(BotWeaponModeConstants.FiringModes FiringMode, RaceProgress TargetProgress)
        {
            if (!TargetProgress.IsBot || TargetProgress.DesiredRank >= OwnProgress.DesiredRank || TargetProgress.DesiredRank > HighestLeadingBotRank)
            {
                return false;
            }

            return FiringMode != BotWeaponModeConstants.FiringModes.Barrier && Ship.Weapon.WeaponType != RacingWeapon.WeaponTypes.AirBlast;
        }

        /// <summary>
        /// The shots score close targets and the targets ahead in the ranking. Vampires ignore other vampires,
        /// and the force shot and rockets do not shoot at vampires, nor at any ship in a velocity race.
        /// The mines, the smoke screen, the EMP and the barrier score each target in range alike.
        /// </summary>
        private float GetModeTargetScore(BotWeaponModeConstants.FiringModes FiringMode, RaceProgress TargetProgress)
        {
            float DistanceSquared = Vector3.DistanceSquared(Ship.Simulation.PhysicsState.Position, TargetProgress.Ship.Simulation.PhysicsState.Position);

            switch (FiringMode)
            {
                case BotWeaponModeConstants.FiringModes.CannonBall:
                case BotWeaponModeConstants.FiringModes.MagnetCable:
                case BotWeaponModeConstants.FiringModes.Magnet:
                case BotWeaponModeConstants.FiringModes.Cluster:
                    return GetCloseTargetScore(FiringMode, DistanceSquared, TargetProgress);

                case BotWeaponModeConstants.FiringModes.ForceShot:
                case BotWeaponModeConstants.FiringModes.Rocket:
                    if (Standings.RaceMode == RacingMap.RaceModes.Velocity || TargetProgress.Ship.IsVampire)
                    {
                        return 0f;
                    }

                    return GetCloseTargetScore(FiringMode, DistanceSquared, TargetProgress);

                case BotWeaponModeConstants.FiringModes.VampireCable:
                    if (TargetProgress.Ship.IsVampire)
                    {
                        return 0f;
                    }

                    return GetCloseTargetScore(FiringMode, DistanceSquared, TargetProgress);

                case BotWeaponModeConstants.FiringModes.SpearCable:
                    return -1f;

                case BotWeaponModeConstants.FiringModes.MagnetMine:
                case BotWeaponModeConstants.FiringModes.SmokeScreen:
                case BotWeaponModeConstants.FiringModes.EMP:
                case BotWeaponModeConstants.FiringModes.Barrier:
                    return 1f;

                case BotWeaponModeConstants.FiringModes.ClusterMine:
                    if (DistanceSquared >= FarTargetDistanceSquared)
                    {
                        return 1f;
                    }

                    return 0f;
            }

            return 0f;
        }

        private float GetCloseTargetScore(BotWeaponModeConstants.FiringModes FiringMode, float DistanceSquared, RaceProgress TargetProgress)
        {
            float Range = GetRange(FiringMode);
            if (Range <= 0f)
            {
                return 0f;
            }

            float DistanceScore = 1f - TargetDistanceWeight * DistanceSquared / (Range * Range);
            float RankScore = 1f + TargetRankWeight * (OwnProgress.Rank - TargetProgress.Rank);

            return MathF.Max(0f, DistanceScore * RankScore);
        }

        private bool IsShotAimed(BotWeaponModeConstants ModeSettings, Vehicule TargetShip)
        {
            ShipPhysicsState PhysicsState = Ship.Simulation.PhysicsState;
            ShipPhysicsState TargetPhysicsState = TargetShip.Simulation.PhysicsState;

            return BotFiringSolution.IsShotAimed(GetNose(), PhysicsState.LocalX, PhysicsState.LinearVelocity, TargetPhysicsState.Position, TargetPhysicsState.LinearVelocity,
                GetProjectileSpeed(), ModeSettings.AllowableError * Personality.TargetingErrorModifier);
        }

        /// <summary>
        /// The weapon's muzzle velocity, which the cables take from their spear's velocity. The smoke screen never sets one,
        /// and the vampire weapon has none.
        /// </summary>
        private float GetProjectileSpeed()
        {
            RacingWeaponSettings WeaponSettings = Weapons.WeaponSettings;

            switch (Ship.Weapon.WeaponType)
            {
                case RacingWeapon.WeaponTypes.AirBlast:
                    return WeaponSettings.AirBlast.MuzzleVelocity;

                case RacingWeapon.WeaponTypes.Rockets:
                    return WeaponSettings.Rocket.MuzzleVelocity;

                case RacingWeapon.WeaponTypes.Magnet:
                    return WeaponSettings.Magnet.MuzzleVelocity;

                case RacingWeapon.WeaponTypes.CannonBall:
                    return WeaponSettings.CannonBall.MuzzleVelocity;

                case RacingWeapon.WeaponTypes.Cluster:
                    return WeaponSettings.ClusterBomb.MuzzleVelocity;

                case RacingWeapon.WeaponTypes.Cable:
                case RacingWeapon.WeaponTypes.CableVampire:
                    return WeaponSettings.Cable.SpearVelocity;
            }

            return 0f;
        }

        /// <summary>
        /// Uses the action at once, with its target if it has one.
        /// </summary>
        private void PressAction(BotCombatAction PressedAction)
        {
            ChosenAction = PressedAction;
            AttackTarget = PressedAction.Target;
            StartFiringWeapon(false);
        }

        /// <summary>
        /// A vampire leaves its cable out for its time out from each press. An attack waits the mode's retry delay and remembers its target;
        /// a press waits the firing delay.
        /// </summary>
        private void StartFiringWeapon(bool IsAttack)
        {
            IsFiring = true;
            Ship.StartFire(ChosenAction.IsAltFire);

            if (Ship.Weapon.WeaponType == RacingWeapon.WeaponTypes.CableVampire)
            {
                VampireCableRetractTimer = AI.TimeToLeaveVampireCableOut;
            }

            if (!IsAttack)
            {
                ChosenAction.RetryTimer = Personality.FiringDelay;
                return;
            }

            ChosenAction.RetryTimer = GetRetryDelay(ChosenAction.ModeSettings);
            if (AttackTarget != null)
            {
                LastTargetShip = AttackTarget.TargetProgress.Ship;
            }
        }

        private void StopFiringWeapon()
        {
            if (!IsFiring)
            {
                return;
            }

            IsFiring = false;
            Ship.StopFire();
        }

        /// <summary>
        /// The game's delay multiplier scales the bot's firing delay and the mode's own delay.
        /// </summary>
        private float GetRetryDelay(BotWeaponModeConstants ModeSettings)
        {
            float RetryDelay = (Personality.FiringDelay + ModeSettings.UseDelay) * AI.GetGameDelayMultiplier(Standings.RaceMode);
            if (ModeSettings.FiringMode == BotWeaponModeConstants.FiringModes.Vampire || ModeSettings.FiringMode == BotWeaponModeConstants.FiringModes.VampireCable)
            {
                RetryDelay *= VampireRetryDelayMultiplier;
            }

            return RetryDelay;
        }
    }
}
