using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A rope between two spears, in world units. Firing launches the front spear while the back spear stays in the owner's grip.
    /// The rope pays out one node at a time behind the front spear, up to ten nodes. Each joint between two neighbours pulls them back
    /// like a spring once they are farther apart than the joint's maximum distance. The joints' spring force starts small
    /// and moves toward the cable's spring force goal at its retraction speed. Retracting with both ends fixed raises the goal,
    /// so that the rope yanks what it holds together. A joint pulling on a fixed spear harder than the joint force limit tears the spear off.
    /// A full retract stops the payout, sets a far stronger goal whatever holds the ends, and finishes the cable after its time.
    /// The nodes lose the node damping share of their velocity each second, free spears their material's linear damping.
    /// </summary>
    public class Cable
    {
        public const int MaxNodeCount = 10;
        /// <summary>
        /// A new joint's spring force is the settings' spring force times this scale.
        /// </summary>
        private const float NewJointSpringForceScale = 0.01f;
        /// <summary>
        /// The rope's stiffest springs need short steps to stay stable.
        /// </summary>
        private const float MaxRopeStepTime = 1f / 240f;

        private readonly CableSettings Settings;
        private readonly ShipWorld World;
        private readonly Vector3 Gravity;
        public readonly CableSpear FrontSpear;
        public readonly CableSpear BackSpear;
        public readonly bool IsVampireCable;
        /// <summary>
        /// The nodes from the front spear to the back spear.
        /// </summary>
        public readonly List<CableNode> ListNode;
        /// <summary>
        /// Joint J links point J to point J + 1, where the points are the front spear, the nodes, then the back spear.
        /// </summary>
        private readonly List<float> ListJointSpringForce;
        private readonly List<Vector3> ListPointPosition;
        private readonly List<Vector3> ListPointVelocity;
        private readonly List<Vector3> ListPointForce;
        private readonly List<float> ListPointInverseMass;
        private float SpringForceGoal;
        private float RetractionSpeed;
        private bool IsRetracting = false;
        private float FullRetractElapsedTime = 0f;
        private float FullRetractTime = 0f;
        private float DeadSpearTime = 0f;
        public bool IsFinished { get; private set; }
        public bool IsFullRetracting { get; private set; }
        /// <summary>
        /// How many times the cable started tightening, retracting with both ends fixed, which the race's sounds follow.
        /// </summary>
        public int TightenCount { get; private set; } = 0;

        /// <summary>
        /// Fire launches the front spear forward from the front of the ship, alternate fire backward from its back, both with the ship's orientation.
        /// </summary>
        public Cable(CableSettings Settings, ShipWorld World, Vehicule CableOwner, bool IsAltFire, bool IsVampireCable)
        {
            this.Settings = Settings;
            this.World = World;
            this.IsVampireCable = IsVampireCable;

            Gravity = ShipSimulationSpace.ToWorldUnits(new Vector3(0f, 0f, ShipWorld.GravityZ));
            ListNode = new List<CableNode>();
            ListJointSpringForce = new List<float>();
            ListPointPosition = new List<Vector3>();
            ListPointVelocity = new List<Vector3>();
            ListPointForce = new List<Vector3>();
            ListPointInverseMass = new List<float>();

            BodyReference OwnerBody = World.GetBody(CableOwner.Simulation.Body);
            Quaternion OwnerOrientation = OwnerBody.Pose.Orientation;
            Vector3 OwnerNose = Vector3.Transform(ShipSimulationSpace.ToWorldAxes(Vector3.UnitX), OwnerOrientation);
            float SpearSpeed = Settings.SpearVelocity / ShipSimulationSpace.UnitsPerWorldUnit;

            FrontSpear = new CableSpear(CableOwner, IsVampireCable);
            if (IsAltFire)
            {
                Vector3 LaunchOffset = Vector3.Transform(ShipSimulationSpace.ToWorldUnits(CableOwner.Simulation.CableMount.GetBackOffset()), OwnerOrientation);
                FrontSpear.Launch(OwnerBody.Pose.Position + LaunchOffset, OwnerOrientation, OwnerBody.Velocity.Linear - OwnerNose * SpearSpeed);
            }
            else
            {
                Vector3 LaunchOffset = Vector3.Transform(ShipSimulationSpace.ToWorldUnits(CableOwner.Simulation.CableMount.GetFrontOffset()), OwnerOrientation);
                FrontSpear.Launch(OwnerBody.Pose.Position + LaunchOffset, OwnerOrientation, OwnerBody.Velocity.Linear + OwnerNose * SpearSpeed);
            }

            BackSpear = new CableSpear(CableOwner, IsVampireCable);
            BackSpear.AttachToShip(CableOwner, ShipSimulationSpace.ToWorldUnits(CableOwner.Simulation.CableMount.GetBackOffset()), Quaternion.Identity, CableSpear.SpearStates.OwnerAttached);
            BackSpear.FollowAnchor(World);

            SpringForceGoal = Settings.LaunchSpringForceGoal;
            RetractionSpeed = Settings.LaunchRetractionSpeed;
            ListJointSpringForce.Add(Settings.SpringForce * NewJointSpringForceScale);
        }

        /// <summary>
        /// Lets the back spear go from the owner's grip. The alternate fire plants it in the track, the fire throws it to hook another ship.
        /// </summary>
        public void ReleaseBackSpear(bool IsAltFire)
        {
            if (BackSpear.State != CableSpear.SpearStates.OwnerAttached)
            {
                return;
            }

            BackSpear.ReleaseFromOwner(IsAltFire);
            SpringForceGoal = Settings.LaunchSpringForceGoal;
            RetractionSpeed = Settings.LaunchRetractionSpeed;
        }

        /// <summary>
        /// The rope tightens as soon as both of its ends are fixed.
        /// </summary>
        public void Retract()
        {
            IsRetracting = true;
        }

        public void StartFullRetract(VampireCableSettings VampireSettings)
        {
            IsFullRetracting = true;
            SpringForceGoal = VampireSettings.FullRetractForceGoal;
            RetractionSpeed = VampireSettings.FullRetractSpeed;
            FullRetractTime = VampireSettings.FullRetractTime;
        }

        /// <summary>
        /// The spears hook ships through the spears of all the cables, this one's included.
        /// </summary>
        public void Update(float DeltaTime, RaceStandings Standings, List<Cable> ListCable)
        {
            FrontSpear.UpdateState(DeltaTime, Settings);
            BackSpear.UpdateState(DeltaTime, Settings);
            UpdateRetraction();
            UpdateJointSpringForces(DeltaTime);

            FrontSpear.FollowAnchor(World);
            BackSpear.FollowAnchor(World);
            if (!IsFullRetracting)
            {
                PayOutNode();
            }

            Vector3 FrontStartPosition = FrontSpear.Position;
            Vector3 BackStartPosition = BackSpear.Position;
            SimulateRope(DeltaTime);

            CableSpear.SpearStates FrontStateBeforeHook = FrontSpear.State;
            FrontSpear.HookAlongPath(FrontStartPosition, DeltaTime, Standings, ListCable, World);
            CreditSpearHook(FrontSpear, BackSpear, FrontStateBeforeHook, Standings);

            CableSpear.SpearStates BackStateBeforeHook = BackSpear.State;
            BackSpear.HookAlongPath(BackStartPosition, DeltaTime, Standings, ListCable, World);
            CreditSpearHook(BackSpear, FrontSpear, BackStateBeforeHook, Standings);

            UpdateDeadSpearTime(DeltaTime);
            UpdateFullRetractTime(DeltaTime);
        }

        /// <summary>
        /// A spear that hooked a ship other than the owner earns the owner combat points. A player owner also earns the two vehicles bonus
        /// when the other spear is in another ship than the owner's and this one's, or the snag bonus when the other spear is in the track.
        /// A spear planted in the track earns a player owner the snag bonus when the other spear is in a ship other than the owner's.
        /// The bonuses are earned whether or not the ships hit have finished. Vampire cables earn nothing.
        /// </summary>
        private void CreditSpearHook(CableSpear HookedSpear, CableSpear OtherSpear, CableSpear.SpearStates StateBeforeHook, RaceStandings Standings)
        {
            if (IsVampireCable || HookedSpear.State == StateBeforeHook)
            {
                return;
            }

            Vehicule CableOwner = HookedSpear.CableOwner;
            RaceProgress OwnerProgress = Standings.GetRaceProgress(CableOwner);
            Vehicule OtherHookedShip = OtherSpear.AttachedShip;
            bool IsOtherSpearInOtherShip = OtherHookedShip != null && OtherHookedShip != CableOwner;

            if (HookedSpear.State == CableSpear.SpearStates.ShipAttached)
            {
                Vehicule HookedShip = HookedSpear.AttachedShip;
                if (HookedShip != CableOwner)
                {
                    Standings.AddWeaponHit(CableOwner, HookedShip, RacingWeapon.WeaponTypes.Cable, Settings.CombatPoints);
                }

                if (CableOwner.Simulation.IsBot)
                {
                    return;
                }

                if (IsOtherSpearInOtherShip && OtherHookedShip != HookedShip)
                {
                    OwnerProgress.AddCombatPoints(Settings.CombatPointsTwoVehiclesBonus);
                }
                else if (OtherSpear.State == CableSpear.SpearStates.GroundAttached)
                {
                    OwnerProgress.AddCombatPoints(Settings.CombatPointsSnagBonus);
                }
            }
            else if (HookedSpear.State == CableSpear.SpearStates.GroundAttached && !CableOwner.Simulation.IsBot && IsOtherSpearInOtherShip)
            {
                OwnerProgress.AddCombatPoints(Settings.CombatPointsSnagBonus);
            }
        }

        private void UpdateRetraction()
        {
            if (IsFullRetracting)
            {
                return;
            }

            bool IsBackSpearFixed = BackSpear.IsHooked || BackSpear.State == CableSpear.SpearStates.OwnerAttached;
            if (IsRetracting && FrontSpear.IsHooked && IsBackSpearFixed)
            {
                if (SpringForceGoal != Settings.RetractForceGoal)
                {
                    ++TightenCount;
                }

                SpringForceGoal = Settings.RetractForceGoal;
                RetractionSpeed = Settings.RetractSpeed;
            }
        }

        private void UpdateJointSpringForces(float DeltaTime)
        {
            float SpringForceStep = RetractionSpeed * DeltaTime;

            for (int J = 0; J < ListJointSpringForce.Count; ++J)
            {
                float JointSpringForce = ListJointSpringForce[J];
                if (JointSpringForce < SpringForceGoal)
                {
                    ListJointSpringForce[J] = MathF.Min(JointSpringForce + SpringForceStep, SpringForceGoal);
                }
                else
                {
                    ListJointSpringForce[J] = MathF.Max(JointSpringForce - SpringForceStep, SpringForceGoal);
                }
            }
        }

        /// <summary>
        /// Once the last node is farther from the back spear than a joint's maximum distance plus the spears' size,
        /// a new node comes out of the back spear toward it, one joint length away.
        /// </summary>
        private void PayOutNode()
        {
            if (ListNode.Count >= MaxNodeCount)
            {
                return;
            }

            Vector3 LastPosition = FrontSpear.Position;
            if (ListNode.Count > 0)
            {
                LastPosition = ListNode[ListNode.Count - 1].Position;
            }

            Vector3 GapToLast = LastPosition - BackSpear.Position;
            float GapLength = GapToLast.Length();
            if (GapLength <= 2f * Settings.SpearRadius + Settings.SpringDistanceMax)
            {
                return;
            }

            ListNode.Add(new CableNode(BackSpear.Position + GapToLast / GapLength * Settings.SpringDistanceMax, BackSpear.Velocity));
            ListJointSpringForce.Add(Settings.SpringForce * NewJointSpringForceScale);
        }

        /// <summary>
        /// Moves the free points with the joints' pull and gravity, and the fixed spears with their ship.
        /// The pull on a spear fixed to a ship goes to that ship once the frame is simulated.
        /// </summary>
        private void SimulateRope(float DeltaTime)
        {
            FillPoints();

            int LastPointIndex = ListPointPosition.Count - 1;
            int StepCount = (int)MathF.Ceiling(DeltaTime / MaxRopeStepTime);
            float StepTime = DeltaTime / StepCount;
            Vector3 FrontSpearImpulse = Vector3.Zero;
            Vector3 BackSpearImpulse = Vector3.Zero;
            float FrontJointMaxTension = 0f;
            float BackJointMaxTension = 0f;

            for (int S = 0; S < StepCount; ++S)
            {
                for (int P = 0; P <= LastPointIndex; ++P)
                {
                    ListPointForce[P] = Vector3.Zero;
                }

                for (int J = 0; J < LastPointIndex; ++J)
                {
                    float JointTension = AddJointForce(J);
                    if (J == 0)
                    {
                        FrontJointMaxTension = MathF.Max(FrontJointMaxTension, JointTension);
                    }

                    if (J == LastPointIndex - 1)
                    {
                        BackJointMaxTension = MathF.Max(BackJointMaxTension, JointTension);
                    }
                }

                FrontSpearImpulse += ListPointForce[0] * StepTime;
                BackSpearImpulse += ListPointForce[LastPointIndex] * StepTime;
                MovePoints(StepTime);
            }

            ReadPoints();

            if (FrontSpear.IsAnchored)
            {
                FrontSpear.ApplyImpulseToAnchor(World, FrontSpearImpulse);
                if (FrontJointMaxTension > Settings.MaxSpearJointForce)
                {
                    FrontSpear.Detach();
                }
            }

            if (BackSpear.IsAnchored)
            {
                BackSpear.ApplyImpulseToAnchor(World, BackSpearImpulse);
                if (BackJointMaxTension > Settings.MaxSpearJointForce)
                {
                    BackSpear.Detach();
                }
            }
        }

        private void FillPoints()
        {
            ListPointPosition.Clear();
            ListPointVelocity.Clear();
            ListPointForce.Clear();
            ListPointInverseMass.Clear();

            AddSpearPoint(FrontSpear);
            foreach (CableNode ActiveNode in ListNode)
            {
                ListPointPosition.Add(ActiveNode.Position);
                ListPointVelocity.Add(ActiveNode.Velocity);
                ListPointForce.Add(Vector3.Zero);
                ListPointInverseMass.Add(1f / Settings.NodeMass);
            }

            AddSpearPoint(BackSpear);
        }

        /// <summary>
        /// A fixed spear has no inverse mass: the joints cannot move it, it moves with what holds it.
        /// </summary>
        private void AddSpearPoint(CableSpear ActiveSpear)
        {
            ListPointPosition.Add(ActiveSpear.Position);
            ListPointVelocity.Add(ActiveSpear.Velocity);
            ListPointForce.Add(Vector3.Zero);
            if (ActiveSpear.IsAnchored)
            {
                ListPointInverseMass.Add(0f);
            }
            else
            {
                ListPointInverseMass.Add(1f / Settings.SpearMass);
            }
        }

        private void ReadPoints()
        {
            int LastPointIndex = ListPointPosition.Count - 1;

            FrontSpear.Position = ListPointPosition[0];
            FrontSpear.Velocity = ListPointVelocity[0];
            for (int N = 0; N < ListNode.Count; ++N)
            {
                ListNode[N].Position = ListPointPosition[N + 1];
                ListNode[N].Velocity = ListPointVelocity[N + 1];
            }

            BackSpear.Position = ListPointPosition[LastPointIndex];
            BackSpear.Velocity = ListPointVelocity[LastPointIndex];
        }

        /// <summary>
        /// A joint only pulls, once its points are farther apart than the maximum distance: its spring force per unit past that distance,
        /// plus its damping on the speed at which they separate.
        /// </summary>
        private float AddJointForce(int JointIndex)
        {
            Vector3 Gap = ListPointPosition[JointIndex + 1] - ListPointPosition[JointIndex];
            float GapLength = Gap.Length();
            if (GapLength <= Settings.SpringDistanceMax)
            {
                return 0f;
            }

            Vector3 GapDirection = Gap / GapLength;
            float SeparationSpeed = Vector3.Dot(ListPointVelocity[JointIndex + 1] - ListPointVelocity[JointIndex], GapDirection);
            float JointTension = ListJointSpringForce[JointIndex] * (GapLength - Settings.SpringDistanceMax) + Settings.SpringDamp * SeparationSpeed;
            if (JointTension <= 0f)
            {
                return 0f;
            }

            ListPointForce[JointIndex] += GapDirection * JointTension;
            ListPointForce[JointIndex + 1] -= GapDirection * JointTension;

            return JointTension;
        }

        private void MovePoints(float StepTime)
        {
            int LastPointIndex = ListPointPosition.Count - 1;
            float NodeDampFactor = MathF.Max(1f - Settings.NodeDamp * StepTime, 0f);
            float SpearDampFactor = MathF.Max(1f - CableSpear.LinearDamping * StepTime, 0f);

            for (int P = 0; P <= LastPointIndex; ++P)
            {
                float InverseMass = ListPointInverseMass[P];
                Vector3 PointVelocity = ListPointVelocity[P];
                if (InverseMass > 0f)
                {
                    PointVelocity += (ListPointForce[P] * InverseMass + Gravity) * StepTime;
                    if (P > 0 && P < LastPointIndex)
                    {
                        PointVelocity *= NodeDampFactor;
                    }
                    else
                    {
                        PointVelocity *= SpearDampFactor;
                    }
                }

                ListPointVelocity[P] = PointVelocity;
                ListPointPosition[P] += PointVelocity * StepTime;
            }
        }

        private void UpdateFullRetractTime(float DeltaTime)
        {
            if (!IsFullRetracting)
            {
                return;
            }

            FullRetractElapsedTime += DeltaTime;
            if (FullRetractElapsedTime > FullRetractTime)
            {
                IsFinished = true;
            }
        }

        /// <summary>
        /// A cable with a dead spear goes away after the dead time.
        /// </summary>
        private void UpdateDeadSpearTime(float DeltaTime)
        {
            if (FrontSpear.State != CableSpear.SpearStates.Dead && BackSpear.State != CableSpear.SpearStates.Dead)
            {
                return;
            }

            DeadSpearTime += DeltaTime;
            if (DeadSpearTime > Settings.DeadTime)
            {
                IsFinished = true;
            }
        }
    }
}
