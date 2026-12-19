using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class DungeonRun
    {
        readonly Dictionary<string, DungeonCharacterMind> Minds;
        readonly Dictionary<DungeonSpawn, DungeonCharacterMind> MonsterMinds;

        public DungeonRun()
        {
            Minds = new Dictionary<string, DungeonCharacterMind>();
            MonsterMinds = new Dictionary<DungeonSpawn, DungeonCharacterMind>();
            Prepared = new Dictionary<int, PreparedFloor>();
            Floors = new Dictionary<int, DungeonFloor>();
            Party = new DungeonParty();
            FloorOf = new Dictionary<string, int>();
            CellX = new Dictionary<string, int>();
            CellY = new Dictionary<string, int>();
            PosX = new Dictionary<string, float>();
            PosY = new Dictionary<string, float>();
            Facing = new Dictionary<string, float>();
            Altitude = new Dictionary<string, float>();
            Lift = new Dictionary<string, float>();
            RescuedMembers = new HashSet<string>();
        }


        internal void AttachMind(string Id)
        {
            PartyMember Member = Party.Find(Id);
            if ((Member == null || Member.Body == null) || !FloorOf.TryGetValue(Id, out int Floor))
            {
                return;
            }

            if (Member.Body.DungeonMind != null)
            {
                throw new InvalidOperationException("The character is already attached to a dungeon.");
            }

            DungeonCharacterMind Mind = new DungeonCharacterMind(this, Member, Visit(Floor));
            Minds.Add(Id, Mind);
        }

        void DetachMind(string Id)
        {
            if (Minds.TryGetValue(Id, out DungeonCharacterMind Mind))
            {
                Mind.Leave();
                Minds.Remove(Id);
            }
        }

        public void UpdateCharacters(GameTime Time)
        {
            if (Time == null || !double.IsFinite(Time.ElapsedGameTime.TotalSeconds) || Time.ElapsedGameTime.TotalSeconds < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(Time));
            }

            List<string> ListRemoved = new List<string>();
            foreach (KeyValuePair<string, DungeonCharacterMind> ActiveMind in Minds)
            {
                if (!Party.Roster.Contains(ActiveMind.Value.Member))
                {
                    ListRemoved.Add(ActiveMind.Key);
                }
            }

            foreach (string ActiveId in ListRemoved)
            {
                DetachMind(ActiveId);
            }

            foreach (PartyMember ActiveMember in Party.Roster)
            {
                if (!FloorOf.TryGetValue(ActiveMember.Id, out int Floor) || ActiveMember.Body == null)
                {
                    DetachMind(ActiveMember.Id);
                    continue;
                }

                if (!Minds.TryGetValue(ActiveMember.Id, out DungeonCharacterMind Mind) || Mind.Floor.Index != Floor || Mind.Owner != ActiveMember.Body)
                {
                    DetachMind(ActiveMember.Id);
                    AttachMind(ActiveMember.Id);
                }
            }

            foreach (DungeonCharacterMind ActiveMind in Minds.Values)
            {
                ActiveMind.SynchronizePosition();
            }

            HashSet<int> Awake = AwakeFloors();
            List<DungeonSpawn> ListRemovedMonsters = new List<DungeonSpawn>();
            foreach (KeyValuePair<DungeonSpawn, DungeonCharacterMind> ActiveMind in MonsterMinds)
            {
                if (!Floors.TryGetValue(ActiveMind.Value.Floor.Index, out DungeonFloor Floor) || Floor != ActiveMind.Value.Floor || !Floor.Spawns.Contains(ActiveMind.Key)
                    || ActiveMind.Key.Kind != DungeonPersonKind.Monster || ActiveMind.Key.Body != ActiveMind.Value.Owner)
                {
                    ListRemovedMonsters.Add(ActiveMind.Key);
                }
            }

            foreach (DungeonSpawn ActiveSpawn in ListRemovedMonsters)
            {
                MonsterMinds[ActiveSpawn].Leave();
                MonsterMinds.Remove(ActiveSpawn);
            }

            foreach (int ActiveFloor in Awake)
            {
                DungeonFloor Floor = Visit(ActiveFloor);
                foreach (DungeonSpawn ActiveSpawn in Floor.Spawns)
                {
                    if (ActiveSpawn.Kind == DungeonPersonKind.Monster && ActiveSpawn.Body != null && !MonsterMinds.ContainsKey(ActiveSpawn))
                    {
                        if (ActiveSpawn.Body.DungeonMind != null)
                        {
                            throw new InvalidOperationException("The monster is already attached to a dungeon.");
                        }

                        MonsterMinds.Add(ActiveSpawn, new DungeonCharacterMind(this, ActiveSpawn, Floor));
                    }
                }
            }

            foreach (DungeonCharacterMind ActiveMind in Minds.Values)
            {
                ActiveMind.Owner.HealthRecovery.AdvanceMealRecovery(ActiveMind.Owner.HealthRecovery.RecoveryHours(Time.ElapsedGameTime.TotalSeconds));
                ActiveMind.Owner.AI.AdvanceDungeonNeeds(Time);
                if (Awake.Contains(ActiveMind.Floor.Index))
                {
                    ActiveMind.Update(Time);
                    PoseCharacter(ActiveMind.Owner, ActiveMind.Floor, Time);
                }
            }

            foreach (DungeonCharacterMind ActiveMind in MonsterMinds.Values)
            {
                if (Awake.Contains(ActiveMind.Floor.Index))
                {
                    ActiveMind.Update(Time);
                    ActiveMind.SynchronizePosition();
                    PoseCharacter(ActiveMind.Owner, ActiveMind.Floor, Time);
                }
            }

            HashSet<PlayerCharacter> PartyBodies = new HashSet<PlayerCharacter>();
            foreach (DungeonCharacterMind ActiveMind in Minds.Values)
            {
                PartyBodies.Add(ActiveMind.Owner);
            }

            foreach (int ActiveFloor in Awake)
            {
                foreach (DungeonSpawn ActiveSpawn in Visit(ActiveFloor).Spawns)
                {
                    if (ActiveSpawn.Body != null && !PartyBodies.Contains(ActiveSpawn.Body))
                    {
                        if (!MonsterMinds.ContainsKey(ActiveSpawn))
                        {
                            RealTimeCombat.Tick(ActiveSpawn.Body, Time.ElapsedGameTime.TotalSeconds);
                            ActiveSpawn.Body.Animation.AdvanceDungeonAnimation(Time);
                        }

                        ActiveSpawn.HP = ActiveSpawn.Body.CurrentHP;
                    }
                }
            }
            RescueDefeatedParties();
        }

        public bool OrderStrike(string Id, DungeonSpawn Target)
        {
            if (!Minds.TryGetValue(Id, out DungeonCharacterMind Mind))
            {
                return false;
            }

            return Mind.OrderStrike(Target);
        }

        public DungeonSpawn VisibleFoe(string Id)
        {
            if (Minds.TryGetValue(Id, out DungeonCharacterMind Mind))
            {
                return Mind.VisibleFoe();
            }
            else
            {
                return null;
            }
        }
    }

    public sealed class DungeonCharacterMind
    {
        public readonly DungeonRun Run;
        public readonly PartyMember Member;
        public readonly DungeonSpawn Spawn;
        public readonly DungeonFloor Floor;
        public PlayerCharacter Owner { get; }
        public PlayerCharacter Target { get; private set; }
        public Vector3 LastSeenPosition { get; private set; }

        /// <summary>
        /// Goes up whenever a plan made from what the character knew is stale: it perceived again, forgot its target or began a spell.
        /// </summary>
        public int PlanRevision { get; private set; }

        public int ForgottenTargetCount { get; private set; }

        /// <summary>
        /// The behavior of the fight objective the mind is running, or null when it is not fighting.
        /// </summary>
        public AIBehavior CombatBehavior
        {
            get
            {
                if (Combat == null)
                {
                    return null;
                }

                return Combat.ChosenBehavior;
            }
        }

        public PlayerCharacter ActionTarget
        {
            get
            {
                if (Owner.RealTimeAction.IsWindingUp())
                {
                    return Owner.RealTimeAction.GetPendingTarget();
                }
                AIObjective CurrentObjective = Owner.Orders.TopObjective();
                if (CurrentObjective != null && CurrentObjective.GoalName == "Fight")
                {
                    return Target;
                }
                return null;
            }
        }
        public string CombatFeedback
        {
            get
            {
                if (CombatFeedbackRemaining > 0d)
                {
                    return CombatFeedbackMessage;
                }
                else
                {
                    return "";
                }
            }
        }
        public Color CombatFeedbackColor { get; private set; } = Color.White;
        public string CombatResult
        {
            get
            {
                if (CombatResultRemaining > 0d)
                {
                    return CombatResultMessage;
                }
                else
                {
                    return "";
                }
            }
        }
        double CombatFeedbackRemaining;
        string CombatFeedbackMessage = "";
        double CombatResultRemaining;
        string CombatResultMessage = "";
        public string RecoveryStatus
        {
            get
            {
                if (Owner.RealTimeAction.RecoveryRemaining > 0d)
                {
                    return "Recovery: " + Owner.RealTimeAction.RecoveryRemaining.ToString("0.0", CultureInfo.InvariantCulture) + "s";
                }

                return "";
            }
        }
        public bool CanFollow => Member != null && Member != Run.Party.Lead() && LeaderPosition(out Vector3 Position);
        public bool CanFight => Target != null && Owner.Combat.CurrentWeapon() != null
            && Owner.Combat.CurrentWeapon().WeaponType != Weapon.WeaponTypes.Range;

        readonly AIObjective Root;
        readonly bool WasAIControlled;
        bool ControlChanged;
        AIObjective Combat;
        readonly List<Point> Route;
        Point RouteGoal;
        int RouteIndex;
        bool RouteFailed;
        double BodyRetryRemaining;
        DungeonCharacterMind YieldingFor;
        DungeonCharacterMind Passing;
        readonly List<Vector3> YieldRoute;
        int YieldIndex;
        Vector3 PassOrigin;
        Vector2 PassDirection;
        AIObjective PassObjective;
        Vector3 PassLastPosition;
        double PassIdleSeconds;
        readonly Vector3 TownPosition;
        float Lift;

        internal DungeonCharacterMind(DungeonRun Run, PartyMember Member, DungeonFloor Floor)
            : this(Run, Member, null, Member.Body, Floor)
        {
        }

        internal DungeonCharacterMind(DungeonRun Run, DungeonSpawn Spawn, DungeonFloor Floor)
            : this(Run, null, Spawn, Spawn.Body, Floor)
        {
        }

        DungeonCharacterMind(DungeonRun Run, PartyMember Member, DungeonSpawn Spawn, PlayerCharacter Owner, DungeonFloor Floor)
        {
            Route = new List<Point>();
            RouteGoal = new Point(-1, -1);
            YieldRoute = new List<Vector3>();
            this.Run = Run;
            this.Member = Member;
            this.Spawn = Spawn;
            this.Floor = Floor;
            this.Owner = Owner;
            WasAIControlled = Owner.AI.AIControlled;
            TownPosition = Owner.Position;
            if (Member == null || Member.Seat < 0)
            {
                Owner.AI.AIControlled = true;
            }

            if (!Owner.AI.HasAnyBehavior())
            {
                Owner.AI.InitAI();
            }

            Root = new AIObjective { GoalName = "Dungeon", HasFixedPlan = true };
            Owner.DungeonMind = this;
            Owner.Movement.SuspendDungeonTownBody();
            Owner.Movement.MovementSpeed = Vector3.Zero;
            Owner.Movement.ExternalSpeed = Vector3.Zero;
            Owner.Movement.DungeonPose = true;
            Owner.Orders.PushShortTerm(Root);
            SynchronizePosition();
        }

        internal void SynchronizePosition()
        {
            if (Spawn != null)
            {
                Spawn.X = (int)Math.Floor(Owner.Position.X / DungeonView.Cell);
                Spawn.Y = (int)Math.Floor(Owner.Position.Y / DungeonView.Cell);
                Spawn.HP = Owner.CurrentHP;
                return;
            }

            Run.Settle(Member.Id);
            float X = Run.PosX[Member.Id];
            float Y = Run.PosY[Member.Id];
            float Z;
            if (Run.Altitude.TryGetValue(Member.Id, out float Height))
            {
                Z = Height;
            }
            else
            {
                Z = DungeonRun.GroundAt(Floor, X, Y);
            }
            Owner.Position = new Vector3(X, Y, Z);
        }

        public bool Visible(PlayerCharacter Other)
        {
            return Other != null && Other.CurrentHP > 0 && !Other.Combat.Dead && Observable(Other);
        }

        public bool Observable(PlayerCharacter Other)
        {
            bool IsSpawnedDungeonCharacter = Floor.Spawns.Exists(ActiveSpawn => ActiveSpawn.Body == Other);

            if (!IsSpawnedDungeonCharacter)
            {
                DungeonCharacterMind DungeonMind2 = Other.DungeonMind;
                DungeonRun Run2 = null;
                if (DungeonMind2 != null)
                {
                    Run2 = DungeonMind2.Run;
                }
            
                IsSpawnedDungeonCharacter = (Run2 == Run && Other.DungeonMind.Floor == Floor && Other.DungeonMind.Member != null && Run.Party.Roster.Contains(Other.DungeonMind.Member)
                    && Run.FloorOf.TryGetValue(Other.DungeonMind.Member.Id, out int Index) && Index == Floor.Index);
            }

            bool Present = IsSpawnedDungeonCharacter;
            return Present && Other != Owner && Vector3.DistanceSquared(Owner.Position, Other.Position) <= Owner.AI.PerceptionRadius * Owner.AI.PerceptionRadius
                && HasLineOfSight(Floor, Owner.Position, Other.Position);
        }

        public bool Hostile(PlayerCharacter Other)
        {
            if (Spawn == null)
            {
                return Floor.Spawns.Exists(ActiveSpawn => ActiveSpawn.Kind == DungeonPersonKind.Monster && ActiveSpawn.Body == Other);
            }
            else
            {
                DungeonCharacterMind DungeonMind3 = Other.DungeonMind;

                DungeonRun Run3 = null;

                if (DungeonMind3 != null)
                {
                    Run3 = DungeonMind3.Run;
                }

                return Run3 == Run && Other.DungeonMind.Floor == Floor && Other.DungeonMind.Member != null;
            }
        }

        public static bool AbleToFight(PlayerCharacter Character)
        {
            return Character.CurrentHP > 0 && !Character.Combat.Dead && !Character.Combat.KnockedOut && !Character.Combat.Dying;
        }

        public static bool HasLineOfSight(DungeonFloor Floor, Vector3 From, Vector3 To)
        {
            int Samples = Math.Max(1, (int)Math.Ceiling(Vector2.Distance(new Vector2(From.X, From.Y), new Vector2(To.X, To.Y)) / 4f));
            Point Previous = new Point((int)Math.Floor(From.X / DungeonView.Cell), (int)Math.Floor(From.Y / DungeonView.Cell));
            for (int I = 0; I <= Samples; I++)
            {
                Vector3 Point = Vector3.Lerp(From, To, I / (float)Samples);
                int X = (int)Math.Floor(Point.X / DungeonView.Cell);
                int Y = (int)Math.Floor(Point.Y / DungeonView.Cell);
                DungeonCell Cell = Floor.At(X, Y);
                if (Cell == null || !Cell.Walkable() || Cell.Height * DungeonView.Rise > Point.Z + DungeonView.Rise * 0.75f)
                {
                    return false;
                }

                bool IsDiagonalMovement = X != Previous.X && Y != Previous.Y;

                if (IsDiagonalMovement)
                {
                    DungeonCell SelectedDungeonCell = Floor.At(X, Previous.Y);
                    bool? Walkable2 = null;
                    if (SelectedDungeonCell != null)
                    {
                        Walkable2 = SelectedDungeonCell.Walkable();
                    }
                
                    bool WalkableCondition = Walkable2 != true;
                    if (!WalkableCondition)
                    {
                        DungeonCell SelectedDungeonCell2 = Floor.At(Previous.X, Y);
                        bool? Walkable3 = null;
                        if (SelectedDungeonCell2 != null)
                        {
                            Walkable3 = SelectedDungeonCell2.Walkable();
                        }
                
                        WalkableCondition = Walkable3 != true;
                    }
                
                    IsDiagonalMovement = (WalkableCondition);
                }

                if (IsDiagonalMovement)
                {
                    return false;
                }

                Previous = new Point(X, Y);
            }

            return true;
        }

        void Perceive()
        {
            Owner.AI.Belief.ListVisibleCharacter.Clear();
            PlayerCharacter Nearest = null;
            float Distance = float.MaxValue;
            foreach (DungeonSpawn ActiveSpawn in Floor.Spawns)
            {
                if (!Visible(ActiveSpawn.Body))
                {
                    continue;
                }

                Owner.AI.Belief.ListVisibleCharacter.Add(ActiveSpawn.Body);
                if (Spawn != null || ActiveSpawn.Kind != DungeonPersonKind.Monster || !AbleToFight(ActiveSpawn.Body))
                {
                    continue;
                }

                float ActiveDistance = Vector3.DistanceSquared(Owner.Position, ActiveSpawn.Body.Position);
                if (ActiveDistance < Distance)
                {
                    Nearest = ActiveSpawn.Body;
                    Distance = ActiveDistance;
                }
            }

            if (Spawn != null)
            {
                foreach (PartyMember ActiveMember in Run.Party.Roster)
                {
                    PlayerCharacter Character = ActiveMember.Body;
                    if (Character == null || !Visible(Character) || !AbleToFight(Character))
                    {
                        continue;
                    }

                    Owner.AI.Belief.ListVisibleCharacter.Add(Character);
                    float ActiveDistance = Vector3.DistanceSquared(Owner.Position, Character.Position);
                    if (ActiveDistance < Distance)
                    {
                        Nearest = Character;
                        Distance = ActiveDistance;
                    }
                }
            }

            if (Target != null && Observable(Target) && (!AbleToFight(Target) || !Hostile(Target)))
            {
                ForgetTarget();
            }

            AIObjective Top = Owner.Orders.TopObjective();
            bool KeepTarget = YieldingFor != null || (Top != null && Top.IsPlayerOrder == true) && Top.ListRemainingStep.Exists(ActiveStep => ActiveStep is DungeonFightStep);
            if (Target != null && Visible(Target))
            {
                LastSeenPosition = Target.Position;
            }
            else if (Nearest != null && (Target == null || !KeepTarget))
            {
                Target = Nearest;
                LastSeenPosition = Target.Position;
            }
            else if (Target != null && HasLineOfSight(Floor, Owner.Position, LastSeenPosition) && Vector3.DistanceSquared(Owner.Position, LastSeenPosition) <= 16f)
            {
                ForgetTarget();
            }
        }

        public void ForgetTarget()
        {
            Target = null;
            ForgottenTargetCount++;
            PlanRevision++;
            Route.Clear();
            RouteGoal = new Point(-1, -1);
        }

        internal void Update(GameTime Time)
        {
            double Seconds = Time.ElapsedGameTime.TotalSeconds;
            CombatFeedbackRemaining = Math.Max(0d, CombatFeedbackRemaining - Seconds);
            CombatResultRemaining = Math.Max(0d, CombatResultRemaining - Seconds);
            BodyRetryRemaining = Math.Max(0d, BodyRetryRemaining - Seconds);
            RealTimeCombat.Tick(Owner, Seconds);
            Owner.Animation.AdvanceDungeonAnimation(Time);
            if (Owner.Combat.Incapacitated)
            {
                CancelAttack();
                Owner.Orders.EnterIncapacitated();
                return;
            }

            bool DecisionDue = Owner.RealTimeAction.AdvanceDecisionClock(Seconds);
            if (DecisionDue)
            {
                PlanRevision++;
                Perceive();
            }

            AIObjective Top = Owner.Orders.TopObjective();
            if (Top == Combat && Combat != null && !Owner.AISelection.CanUseDungeonCombatBehavior(Combat.ChosenBehavior))
            {
                CancelAttack();
                Owner.Orders.PopTopObjective();
                Combat = null;
                return;
            }

            TickAttack(Seconds);
            Owner.RealTimeAction.EndFinishedStrikeAnimation();

            if (UpdateYield(Time))
            {
                return;
            }

            if (Top != Root && Top != Combat)
            {
                if ((Top != null && Top.IsPlayerOrder == true))
                {
                    Owner.Orders.AdvanceObjectiveSteps(Top, Time);
                    if (Top.ListRemainingStep.Count == 0 && Owner.Orders.TopObjective() == Top)
                    {
                        Owner.Orders.PopTopObjective();
                    }
                }

                return;
            }

            PartyMember Member2 = Member;

            int? Seat2 = null;

            if (Member2 != null)
            {
                Seat2 = Member2.Seat;
            }

            if (Seat2 >= 0 || !Owner.AI.AIControlled)
            {
                return;
            }

            AIBehavior Chosen;
            if (DecisionDue && Owner.RealTimeAction.IsFree())
            {
                Chosen = Owner.AISelection.PickAIDungeonBehavior();
            }
            else
            {
                Chosen = null;
            }

            bool ChoseFightBehavior = Chosen != null && Chosen.GoalName == "Fight";
            if (ChoseFightBehavior)
            {
                if (Combat == null || Combat.ChosenBehavior != Chosen)
                {
                    RemoveObjective(Combat);
                    Combat = new AIObjective { GoalName = "Fight", IsFight = true, ChosenBehavior = Chosen };
                    Owner.Orders.PushShortTerm(Combat);
                    return;
                }
            }

            if (Owner.Orders.TopObjective() == Combat && Combat != null)
            {
                Owner.Orders.AdvanceObjectiveSteps(Combat, Time);
                if (Combat.ListRemainingStep.Count == 0)
                {
                    Owner.Orders.PopTopObjective();
                    Combat = null;
                }

                return;
            }

            if (Chosen != null && !ChoseFightBehavior && Root.ListRemainingStep.Count == 0)
            {
                Root.ChosenBehavior = Chosen;
                Root.ListRemainingStep = Chosen.GetAIExecutionPlan(null);
                if (Root.ListRemainingStep.Count > 0)
                {
                    Root.ListRemainingStep[0].OnStarted();
                }
            }

            if (Owner.Orders.TopObjective() == Root && Root.ListRemainingStep.Count > 0 && Owner.AISelection.CanUseDungeonCombatBehavior(Root.ChosenBehavior))
            {
                Owner.Orders.AdvanceObjectiveSteps(Root, Time);
            }
        }

        bool LeaderPosition(out Vector3 Position)
        {
            Position = Vector3.Zero;
            PartyMember Lead = Run.Party.Lead();
            if (Lead == null || !Run.FloorOf.TryGetValue(Lead.Id, out int Index) || Index != Floor.Index || !Run.PosX.TryGetValue(Lead.Id, out float X) || !Run.PosY.TryGetValue(Lead.Id, out float Y))
            {
                return false;
            }

            Position = new Vector3(X, Y, DungeonRun.GroundAt(Floor, X, Y));
            return true;
        }

        internal bool WalkOrder(Vector3 Goal, GameTime Time)
        {
            if (Owner.Combat.Incapacitated)
            {
                return false;
            }

            bool Moving = MoveToward(Goal, 1f, Time);
            if (!Moving && Vector2.Distance(new Vector2(Goal.X, Goal.Y), new Vector2(Owner.Position.X, Owner.Position.Y)) > 2f)
            {
                Owner.Logs.AddLog("Could not reach dungeon destination.");
            }
            return Moving;
        }

        internal bool Follow(GameTime Time)
        {
            if (LeaderPosition(out Vector3 Position))
            {
                MoveToward(Position, DungeonView.Cell * 1.25f, Time);
            }

            return true;
        }

        internal bool Fight(GameTime Time)
        {
            if (Target == null)
            {
                return !Owner.RealTimeAction.IsFree();
            }

            if (Visible(Target))
            {
                LastSeenPosition = Target.Position;
                if (InReach(Target))
                {
                    Owner.Movement.MovementSpeed = Vector3.Zero;
                    if (Owner.RealTimeAction.IsFree())
                    {
                        BeginStrike(Target, CharacterRealTimeAction.FallbackActionSeconds);
                    }

                    return true;
                }
            }

            if (!MoveToward(LastSeenPosition, 2f, Time) && Owner.RealTimeAction.IsFree())
            {
                if (RouteFailed && Visible(Target))
                {
                    Owner.Movement.MovementSpeed = Vector3.Zero;
                    return true;
                }

                ForgetTarget();
                return false;
            }

            return true;
        }

        public bool InReach(PlayerCharacter Other)
        {
            Weapon Attack = Owner.Combat.CurrentWeapon();
            return Attack != null && Attack.WeaponType != Weapon.WeaponTypes.Range && Vector3.Distance(Owner.Position,
                Other.Position) <= PracticeMath.ToUnits(Attack.FarRange / PracticeMath.FeetToMeters + Owner.Combat.ReachBonusFeet);
        }

        public bool BeginStrike(PlayerCharacter Other, double TotalSeconds)
        {
            if (!Owner.RealTimeAction.IsFree() || !AbleToFight(Owner) || !Visible(Other) || !AbleToFight(Other) || !Hostile(Other) || !InReach(Other))
            {
                return false;
            }

            Owner.RealTimeAction.BeginStrike(Other, TotalSeconds);
            Face(Other);
            return true;
        }

        void Face(PlayerCharacter Other)
        {
            if (Other == null || Other == Owner)
            {
                return;
            }

            Vector3 Direction = Other.Position - Owner.Position;
            if (Direction.X * Direction.X + Direction.Y * Direction.Y > 0.0001f)
            {
                float Yaw = (float)Math.Atan2(Direction.X, Direction.Y);
                Owner.RotationMatrix = Matrix.CreateRotationY(Yaw);
                if (Member != null)
                {
                    Run.Facing[Member.Id] = Yaw;
                }
            }
        }

        public void CancelAttack()
        {
            StopYield();
            if (Owner.RealTimeAction.IsWindingUp())
            {
                Owner.RealTimeAction.CancelWindup();
                Owner.Logs.AddLog("Dungeon attack cancelled.");
            }

            Owner.RealTimeAction.EndStrikeAnimation();
        }

        void ShowCombatResult(string Message)
        {
            CombatResultMessage = Message;
            CombatResultRemaining = 3d;
        }

        void ShowCombatFeedback(string Message, Color Color)
        {
            CombatFeedbackMessage = Message;
            CombatFeedbackColor = Color;
            CombatFeedbackRemaining = 1.5d;
        }

        void ShowHealthChange(int Before, int TemporaryBefore)
        {
            int Change = Owner.CurrentHP - Before;
            int TemporaryChange = Owner.Combat.TempHP - TemporaryBefore;
            if (Change != 0 || TemporaryChange != 0)
            {
                string Message;
                if (Change != 0)
                {
                    string MessageAdjustment;

                    if (Change > 0)
                    {
                        MessageAdjustment = "+";
                    }
                    else
                    {
                        MessageAdjustment = "";
                    }

                    Message = (MessageAdjustment) + Change + " HP";
                }
                else
                {
                    Message = "";
                }
                if (TemporaryChange != 0)
                {
                    string MessageAdjustment2;

                    if (Message.Length > 0)
                    {
                        MessageAdjustment2 = " / ";
                    }
                    else
                    {
                        MessageAdjustment2 = "";
                    }

                    string MessageAdjustment3;

                    if (TemporaryChange > 0)
                    {
                        MessageAdjustment3 = "+";
                    }
                    else
                    {
                        MessageAdjustment3 = "";
                    }

                    Message += (MessageAdjustment2) + (MessageAdjustment3) + TemporaryChange + " temp HP";
                }
        
                Color SelectedColor;

                if (Change > 0 || Change == 0 && TemporaryChange > 0)
                {
                    SelectedColor = Color.LightGreen;
                }
                else
                {
                    SelectedColor = Color.OrangeRed;
                }

                ShowCombatFeedback(Message, SelectedColor);
            }
        }

        internal void ChangeControl()
        {
            ControlChanged = true;
            CancelAttack();
        }

        void TickAttack(double Seconds)
        {
            if (!Owner.RealTimeAction.AdvanceWindup(Seconds))
            {
                return;
            }

            PlayerCharacter Victim = Owner.RealTimeAction.EndWindup();
            if (Visible(Victim) && AbleToFight(Victim) && Hostile(Victim) && InReach(Victim))
            {
                int Before = Victim.CurrentHP;
                int TemporaryBefore = Victim.Combat.TempHP;
                LifeSimCombatOperations.TryBeginRealTimeStrike(Owner, Victim, Owner.RealTimeAction.GetRecoverySeconds(), out string Result, out StrikeDegree? Degree);
                ShowCombatResult(Result);
                if (Before == Victim.CurrentHP && TemporaryBefore == Victim.Combat.TempHP)
                {
                    if (Victim.DungeonMind != null)
                    {
                        string SelectedMessage2;

                        if (Degree == StrikeDegree.Failure || Degree == StrikeDegree.CriticalFailure)
                        {
                            SelectedMessage2 = "Miss";
                        }
                        else
                        {
                            SelectedMessage2 = "No damage";
                        }

                        Victim.DungeonMind.ShowCombatFeedback(SelectedMessage2, Color.LightGray);
                    }
                }
                else
 if (Victim.DungeonMind != null)
                    {
                        Victim.DungeonMind.ShowHealthChange(Before, TemporaryBefore);
                    }
            }
            else
            {
                Owner.Logs.AddLog("Dungeon attack missed: target is no longer visible or within reach.");
                ShowCombatFeedback("Miss", Color.LightGray);
                ShowCombatResult("Attack missed: target left visibility or reach.");
            }
        
        
            Owner.RealTimeAction.FinishStrike();
            foreach (DungeonSpawn ActiveSpawn in Floor.Spawns)
            {
                if (ActiveSpawn.Body == Victim)
                {
                    ActiveSpawn.HP = Victim.CurrentHP;
                    DungeonPay.Claim(LifeSync.Home, ActiveSpawn);
                    break;
                }
            }
        }

        public bool OrderStrike(DungeonSpawn Spawn)
        {
            Perceive();
            if (Spawn == null || Spawn.Kind != DungeonPersonKind.Monster || !Floor.Spawns.Contains(Spawn) || !Visible(Spawn.Body))
            {
                Owner.Logs.AddLog("Could not attack: the dungeon target is not visible.");
                return false;
            }

            Target = Spawn.Body;
            LastSeenPosition = Target.Position;
            AIObjective SelectedAIObjective = Owner.Orders.TopObjective();

            bool? IsPlayerOrder2 = null;

            if (SelectedAIObjective != null)
            {
                IsPlayerOrder2 = SelectedAIObjective.IsPlayerOrder;
            }

            if (IsPlayerOrder2 == true && Owner.Orders.TopObjective().GoalName == "Fight")
            {
                return true;
            }

            CancelAttack();
            Owner.Orders.GiveOrder("Fight", new List<AutomatedAction> { new DungeonFightStep(Owner) });
            return true;
        }

        internal DungeonSpawn VisibleFoe()
        {
            Perceive();
            DungeonSpawn Nearest = null;
            float Distance = float.MaxValue;
            foreach (DungeonSpawn ActiveSpawn in Floor.Spawns)
            {
                if (ActiveSpawn.Kind != DungeonPersonKind.Monster || !Owner.AI.Belief.ListVisibleCharacter.Contains(ActiveSpawn.Body))
                {
                    continue;
                }

                float ActiveDistance = Vector3.DistanceSquared(Owner.Position, ActiveSpawn.Body.Position);
                if (ActiveDistance < Distance)
                {
                    Nearest = ActiveSpawn;
                    Distance = ActiveDistance;
                }
            }

            return Nearest;
        }

        /// <summary>
        /// Walks a route the caller planned instead of one the mind would build itself.
        /// </summary>
        public bool FollowRoute(List<Point> ListRouteCell, Vector3 RouteEnd, GameTime Time)
        {
            Point RouteEndCell = new Point((int)Math.Floor(RouteEnd.X / DungeonView.Cell), (int)Math.Floor(RouteEnd.Y / DungeonView.Cell));
            if (RouteGoal != RouteEndCell || RouteFailed)
            {
                Route.Clear();
                Route.AddRange(ListRouteCell);
                RouteGoal = RouteEndCell;
                RouteIndex = 0;
                RouteFailed = false;
            }

            return MoveToward(RouteEnd, 1f, Time);
        }

        public bool MoveToward(Vector3 Goal, float StopDistance, GameTime Time)
        {
            Vector2 Delta = new Vector2(Goal.X - Owner.Position.X, Goal.Y - Owner.Position.Y);
            if (Delta.Length() <= StopDistance)
            {
                Owner.Movement.MovementSpeed = Vector3.Zero;
                return false;
            }

            Point Destination = new Point((int)Math.Floor(Goal.X / DungeonView.Cell), (int)Math.Floor(Goal.Y / DungeonView.Cell));
            if (Destination != RouteGoal || (RouteIndex >= Route.Count && !RouteFailed))
            {
                BuildRoute(Destination);
            }

            if (RouteFailed)
            {
                return false;
            }

            Vector3 Waypoint = Goal;
            if (RouteIndex < Route.Count)
            {
                Point Cell = Route[RouteIndex];
                Waypoint = new Vector3((Cell.X + 0.5f) * DungeonView.Cell, (Cell.Y + 0.5f) * DungeonView.Cell, 0f);
                if (Vector2.Distance(new Vector2(Owner.Position.X, Owner.Position.Y), new Vector2(Waypoint.X, Waypoint.Y)) <= 1f)
                {
                    RouteIndex++;
                    return true;
                }
            }

            Vector2 Wish = new Vector2(Waypoint.X - Owner.Position.X, Waypoint.Y - Owner.Position.Y);
            float Remaining = Wish.Length();
            if (Remaining <= 0.001f)
            {
                return false;
            }

            Wish /= Remaining;
            Vector3 Before = Owner.Position;
            MoveAlong(Wish, Remaining, Time);

            if (Time.ElapsedGameTime.TotalSeconds > 0d && Vector3.DistanceSquared(Before, Owner.Position) < 0.01f && BodyRetryRemaining <= 0d)
            {
                BodyRetryRemaining = 0.5d;
                BuildRoute(Destination, true);
                RequestYield(Wish);
            }

            return true;
        }

        void MoveAlong(Vector2 Wish, float Remaining, GameTime Time)
        {
            if (Member != null)
            {
                Run.Stride(Member.Id, Owner, Wish.X, Wish.Y, 1f, (float)Time.ElapsedGameTime.TotalSeconds, false, Remaining);
            }
            else
            {
                Run.MoveCharacter(Floor, Owner, Owner.Position, ref Lift, Wish.X, Wish.Y, 1f, (float)Time.ElapsedGameTime.TotalSeconds, false, Remaining);
                SynchronizePosition();
            }
        }

        bool CanYield()
        {
            AIObjective Top = Owner.Orders.TopObjective();
            bool ShouldUpdateCombatAI = Owner.DungeonMind == this && AbleToFight(Owner) && Owner.AI.AIControlled && (Member == null || Member.Seat < 0) && Owner.RealTimeAction.IsFree()
                && (Top == Root || Top == Combat || (Top != null && Top.IsPlayerOrder == true));

            if (ShouldUpdateCombatAI)
            {
                bool IsFollowingCombatOrder = (Top != null && Top.IsPlayerOrder == true) && Top.ListRemainingStep.Exists(ActiveStep => ActiveStep is DungeonFightStep);
                if (!IsFollowingCombatOrder)
                {
                    AIObjective Top2 = Top;
                    AIBehavior ChosenBehavior2 = null;
                    if (Top2 != null)
                    {
                        ChosenBehavior2 = Top2.ChosenBehavior;
                    }
            
                    AIBehavior ChosenBehavior3 = ChosenBehavior2;
                    AIBehavior ChosenBehaviorOrDefault;
                    if (ChosenBehavior3 != null)
                    {
                        ChosenBehaviorOrDefault = ChosenBehavior3;
                    }
                    else
                    {
                        ChosenBehaviorOrDefault = Root.ChosenBehavior;
                    }
            
                    IsFollowingCombatOrder = Owner.AISelection.CanUseDungeonCombatBehavior(ChosenBehaviorOrDefault);
                }
            
                ShouldUpdateCombatAI = (IsFollowingCombatOrder);
            }

            return ShouldUpdateCombatAI;
        }

        bool Friendly(DungeonCharacterMind Other)
        {
            return Other != null && Other.Run == Run && Other.Floor == Floor && (Member != null) == (Other.Member != null);
        }

        void RequestYield(Vector2 Direction)
        {
            if (Passing != null || !AbleToFight(Owner))
            {
                return;
            }

            foreach (KeyValuePair<PlayerCharacter, Vector3> FloorCharacterEntry in Run.FloorBodies(Floor))
            {
                DungeonCharacterMind Other = FloorCharacterEntry.Key.DungeonMind;
                Vector2 Offset = new Vector2(FloorCharacterEntry.Value.X - Owner.Position.X, FloorCharacterEntry.Value.Y - Owner.Position.Y);
                if (!Friendly(Other) || Other == this || Other == YieldingFor || Other.YieldingFor != null || Other.Passing != null || Offset.LengthSquared() > 24f * 24f
                    || Math.Abs(FloorCharacterEntry.Value.Z - Owner.Position.Z) >= PhysicsManager.CharacterLength || Vector2.Dot(Offset, Direction) <= 0f || !Visible(Other.Owner) || !Other.CanYield())
                {
                    continue;
                }

                if (Other.FindYieldPocket(this, Direction))
                {
                    Passing = Other;
                    return;
                }
            }
        }

        bool FindYieldPocket(DungeonCharacterMind Requester, Vector2 Direction)
        {
            Point Start = new Point((int)Math.Floor(Owner.Position.X / DungeonView.Cell), (int)Math.Floor(Owner.Position.Y / DungeonView.Cell));
            Dictionary<Point, Point> DicPrevious = new Dictionary<Point, Point> { { Start, Start } };
            Queue<Point> Pending = new Queue<Point>();
            Pending.Enqueue(Start);
            Point[] ArrayOffsets = { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) };
            while (Pending.Count > 0)
            {
                Point Current = Pending.Dequeue();
                Vector3 Position = CellPosition(Current);
                Vector2 Offset = new Vector2(Position.X - Requester.Owner.Position.X, Position.Y - Requester.Owner.Position.Y);
                float Side = Math.Abs(Offset.X * Direction.Y - Offset.Y * Direction.X);
                if (Current != Start && Side >= PhysicsManager.CharacterRadius * 2f + 2f)
                {
                    YieldRoute.Clear();
                    while (Current != Start)
                    {
                        YieldRoute.Add(CellPosition(Current));
                        if (DicPrevious[Current] == Start)
                        {
                            YieldRoute.Add(YieldEntry(Start, Current));
                        }

                        Current = DicPrevious[Current];
                    }

                    YieldRoute.Reverse();
                    YieldIndex = 0;
                    YieldingFor = Requester;
                    PassOrigin = Owner.Position;
                    PassDirection = Direction;
                    PassObjective = Requester.Owner.Orders.TopObjective();
                    PassLastPosition = Requester.Owner.Position;
                    PassIdleSeconds = 0d;
                    Owner.Logs.AddLog("Yielding the dungeon passage to " + Requester.Owner.Name + ".");
                    return true;
                }

                foreach (Point ActiveOffset in ArrayOffsets)
                {
                    Point Next = new Point(Current.X + ActiveOffset.X, Current.Y + ActiveOffset.Y);
                    Vector3 End = CellPosition(Next);
                    Vector3 From;
                    if (Current == Start)
                    {
                        From = Owner.Position;
                    }
                    else
                    {
                        From = Position;
                    }
                    Vector3 Entry;
                    if (Current == Start)
                    {
                        Entry = YieldEntry(Start, Next);
                    }
                    else
                    {
                        Entry = End;
                    }
                    if (DicPrevious.ContainsKey(Next) || Math.Abs(Next.X - Start.X) + Math.Abs(Next.Y - Start.Y) > 4
                        || !DungeonObjects.CanCross(Floor, Floor.At(Current.X, Current.Y), Floor.At(Next.X, Next.Y))
                        || Vector3.DistanceSquared(Owner.Position, End) > Owner.AI.PerceptionRadius * Owner.AI.PerceptionRadius || !HasLineOfSight(Floor, Owner.Position, End)
                        || !DungeonRun.ClearMove(Floor, From.X, From.Y, Entry.X, Entry.Y) || !DungeonRun.ClearMove(Floor, Entry.X, Entry.Y, End.X, End.Y)
                        || Run.BodyMoveFraction(Floor, Owner, From, Entry) < 1f || Run.BodyMoveFraction(Floor, Owner, Entry, End) < 1f)
                    {
                        continue;
                    }

                    DicPrevious.Add(Next, Current);
                    Pending.Enqueue(Next);
                }
            }

            return false;
        }

        Vector3 YieldEntry(Point Start, Point Next)
        {
            Vector3 Entry = CellPosition(Next);
            if (Next.X == Start.X)
            {
                Entry.X = Owner.Position.X;
            }
            else
            {
                Entry.Y = Owner.Position.Y;
            }

            Entry.Z = DungeonRun.GroundAt(Floor, Entry.X, Entry.Y);
            return Entry;
        }

        public Vector3 CellPosition(Point Cell)
        {
            float X = (Cell.X + 0.5f) * DungeonView.Cell;
            float Y = (Cell.Y + 0.5f) * DungeonView.Cell;
            return new Vector3(X, Y, DungeonRun.GroundAt(Floor, X, Y));
        }

        bool UpdateYield(GameTime Time)
        {
            if (YieldingFor == null)
            {
                return false;
            }

            Vector2 Passed = new Vector2(YieldingFor.Owner.Position.X - PassOrigin.X, YieldingFor.Owner.Position.Y - PassOrigin.Y);
            if (YieldIndex < YieldRoute.Count || Vector3.DistanceSquared(PassLastPosition, YieldingFor.Owner.Position) >= 0.01f)
            {
                PassIdleSeconds = 0d;
            }
            else
            {
                PassIdleSeconds = PassIdleSeconds + Time.ElapsedGameTime.TotalSeconds;
            }
            PassLastPosition = YieldingFor.Owner.Position;
            if (!CanYield() || !Friendly(YieldingFor) || YieldingFor.Owner.DungeonMind != YieldingFor || !AbleToFight(YieldingFor.Owner) || YieldingFor.Owner.Orders.TopObjective() != PassObjective
                || PassIdleSeconds >= 0.75d || Vector2.Dot(Passed, PassDirection) > PhysicsManager.CharacterRadius * 2f
                || Vector2.DistanceSquared(new Vector2(Owner.Position.X, Owner.Position.Y), new Vector2(YieldingFor.Owner.Position.X,
                YieldingFor.Owner.Position.Y)) > DungeonView.Cell * DungeonView.Cell * 16f)
            {
                StopYield();
                return false;
            }

            if (YieldIndex < YieldRoute.Count)
            {
                Vector3 Goal = YieldRoute[YieldIndex];
                Vector2 Delta = new Vector2(Goal.X - Owner.Position.X, Goal.Y - Owner.Position.Y);
                if (Delta.LengthSquared() <= 1f)
                {
                    YieldIndex++;
                }
                else
                {
                    Vector3 Before = Owner.Position;
                    MoveAlong(Vector2.Normalize(Delta), Delta.Length(), Time);
                    if (Time.ElapsedGameTime.TotalSeconds > 0d && Vector3.DistanceSquared(Before, Owner.Position) < 0.01f && BodyRetryRemaining <= 0d)
                    {
                        BodyRetryRemaining = 0.5d;
                        StopYield();
                        return false;
                    }
                }
            }
            else
            {
                Owner.Movement.MovementSpeed = Vector3.Zero;
            }

            return true;
        }

        void StopYield()
        {
            if (YieldingFor != null)
            {
                YieldingFor.Passing = null;
                YieldingFor = null;
                YieldRoute.Clear();
                RouteGoal = new Point(-1, -1);
            }

            if (Passing != null)
            {
                DungeonCharacterMind Other = Passing;
                Passing = null;
                Other.StopYield();
            }
        }

        void BuildRoute(Point Goal, bool AvoidBodies = false)
        {
            Point Start = new Point((int)Math.Floor(Owner.Position.X / DungeonView.Cell), (int)Math.Floor(Owner.Position.Y / DungeonView.Cell));
            Dictionary<Point, Point> DicPrevious = new Dictionary<Point, Point>();
            Queue<Point> Queue = new Queue<Point>();
            DicPrevious.Add(Start, Start);
            Queue.Enqueue(Start);
            Point[] ArrayOffsets = { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) };
            while (Queue.Count > 0)
            {
                Point Current = Queue.Dequeue();
                if (Current == Goal)
                {
                    Route.Clear();
                    RouteIndex = 0;
                    RouteGoal = Goal;
                    while (Current != Start)
                    {
                        Route.Add(Current);
                        Current = DicPrevious[Current];
                    }

                    Route.Reverse();
                    RouteFailed = false;
                    return;
                }

                foreach (Point ActiveOffset in ArrayOffsets)
                {
                    Point Next = new Point(Current.X + ActiveOffset.X, Current.Y + ActiveOffset.Y);
                    if (!DicPrevious.ContainsKey(Next) && DungeonObjects.CanCross(Floor, Floor.At(Current.X, Current.Y), Floor.At(Next.X, Next.Y)) && (!AvoidBodies || Next == Goal
                        || LocalRouteClear(Current, Next)))
                    {
                        DicPrevious.Add(Next, Current);
                        Queue.Enqueue(Next);
                    }
                }
            }

            if (AvoidBodies)
            {
                return;
            }

            Route.Clear();
            RouteIndex = 0;
            RouteGoal = Goal;
            RouteFailed = true;
            Owner.Logs.AddLog("Could not reach the dungeon destination.");
        }

        bool LocalRouteClear(Point From, Point To)
        {
            Vector3 Start = new Vector3((From.X + 0.5f) * DungeonView.Cell, (From.Y + 0.5f) * DungeonView.Cell, 0f);
            Vector3 End = new Vector3((To.X + 0.5f) * DungeonView.Cell, (To.Y + 0.5f) * DungeonView.Cell, 0f);
            Start.Z = DungeonRun.GroundAt(Floor, Start.X, Start.Y);
            End.Z = DungeonRun.GroundAt(Floor, End.X, End.Y);
            if (Vector2.DistanceSquared(new Vector2(End.X, End.Y), new Vector2(Owner.Position.X, Owner.Position.Y)) > DungeonView.Cell * DungeonView.Cell * 4f
                || !HasLineOfSight(Floor, Owner.Position, End))
            {
                return true;
            }

            if ((int)Math.Floor(Owner.Position.X / DungeonView.Cell) == From.X && (int)Math.Floor(Owner.Position.Y / DungeonView.Cell) == From.Y)
            {
                Start = Owner.Position;
            }

            return Run.BodyMoveFraction(Floor, Owner, Start, End) >= 1f;
        }

        internal void Leave()
        {
            CancelAttack();
            CombatFeedbackRemaining = 0d;
            CombatResultRemaining = 0d;
            if (!ControlChanged)
            {
                Owner.AI.AIControlled = WasAIControlled;
            }
            if (Member != null)
            {
                Owner.Position = TownPosition;
            }
            Owner.Movement.MovementSpeed = Vector3.Zero;
            for (int A = Owner.Orders.ListAIObjective.Count - 1; A >= 0; A--)
            {
                AIObjective ActiveObjective = Owner.Orders.ListAIObjective[A];
                if (ActiveObjective.IsPlayerOrder && ActiveObjective.ListRemainingStep.Exists(ActiveStep => ActiveStep is DungeonFightStep))
                {
                    RemoveObjective(ActiveObjective);
                }
            }

            RemoveObjective(Combat);
            RemoveObjective(Root);
            Owner.DungeonMind = null;
            Owner.Movement.DungeonPose = false;
            Owner.Movement.ExternalSpeed = Vector3.Zero;
            if (Member != null)
            {
                Owner.Movement.RestoreDungeonTownBody();
            }
            Owner.Movement.DungeonPose = false;
            Owner.AI.Belief.ListVisibleCharacter.Clear();
        }

        void RemoveObjective(AIObjective Objective)
        {
            if (Objective == null)
            {
                return;
            }

            if (Owner.Orders.TopObjective() == Objective)
            {
                Owner.Orders.PopTopObjective();
            }
            else
            {
                Owner.Orders.RemoveDungeonObjective(Objective);
            }
        }
    }

    public abstract class DungeonBehavior : LifeSimBehavior
    {
        protected DungeonBehavior(string Goal, string Name)
            : base(Goal, Name)
        {
        }
    }

    public sealed class DungeonFightStep : LifeSimStep
    {
        public DungeonFightStep(PlayerCharacter Owner)
            : base("Dungeon Melee", Owner, 0d)
        {
        }

        public override bool Update(GameTime gameTime)
        {
            return (Owner.DungeonMind != null && Owner.DungeonMind.Fight(gameTime) == true);
        }

        public override void OnCancel()
        {
            if (Owner.DungeonMind != null)
            {
                Owner.DungeonMind.CancelAttack();
            }
            base.OnCancel();
        }

        protected override AutomatedAction Copy()
        {
            return new DungeonFightStep(Owner);
        }
    }

    public sealed class DungeonFollowStep : LifeSimStep
    {
        public DungeonFollowStep(PlayerCharacter Owner)
            : base("Follow dungeon leader", Owner, 0d)
        {
        }

        public override bool Update(GameTime gameTime)
        {
            return (Owner.DungeonMind != null && Owner.DungeonMind.Follow(gameTime) == true);
        }

        protected override AutomatedAction Copy()
        {
            return new DungeonFollowStep(Owner);
        }
    }
}
