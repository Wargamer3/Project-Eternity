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
                ActiveMind.Owner.AdvanceMealRecovery(ActiveMind.Owner.RecoveryHours(Time.ElapsedGameTime.TotalSeconds));
                ActiveMind.Owner.AdvanceDungeonNeeds(Time);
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
                            DungeonCombat.Tick(ActiveSpawn.Body, Time.ElapsedGameTime.TotalSeconds);
                            ActiveSpawn.Body.AdvanceDungeonAnimation(Time);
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

    public sealed partial class DungeonCharacterMind
    {
        private readonly struct CreatureHealth
        {
            public readonly int HP;
            public readonly int TemporaryHP;

            public CreatureHealth(int HP, int TemporaryHP)
            {
                this.HP = HP;
                this.TemporaryHP = TemporaryHP;
            }
        }
        public readonly DungeonRun Run;
        public readonly PartyMember Member;
        public readonly DungeonSpawn Spawn;
        public readonly DungeonFloor Floor;
        public PlayerCharacter Owner { get; }
        public PlayerCharacter Target { get; private set; }
        public Vector3 LastSeenPosition { get; private set; }
        public bool WindingUp => PendingTarget != null || PendingSpell != null;
        public bool Casting => PendingSpell != null;
        public PlayerCharacter ActionTarget
        {
            get
            {
                if (PendingTarget != null)
                {
                    return PendingTarget;
                }
                if (PendingSpell != null && PendingSpell.Target != null)
                {
                    return PendingSpell.Target;
                }
                AIObjective CurrentObjective = Owner.TopObjective();
                if (CurrentObjective != null && CurrentObjective.GoalName == "Fight")
                {
                    return Target;
                }
                return null;
            }
        }
        public string SpellStatus { get; private set; } = "";
        public string SpellFeedback
        {
            get
            {
                if (Casting)
                {
                    return "Casting " + PendingSpell.Name;
                }
                else
 if (FeedbackRemaining > 0d)
                    {
                        return FeedbackMessage;
                    }
                    else
                    {
                        return "";
                    }
            }
        }
        public Color SpellFeedbackColor { get; private set; } = Color.Gold;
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
        public string CastingStatus
        {
            get
            {
                if (Casting)
                {
                    return "Casting " + PendingSpell.Name + ": " + Math.Max(0d, CastRemaining).ToString("0.0", CultureInfo.InvariantCulture) + "s";
                }
                else
 if (Owner.SwingRemaining > 0d)
                    {
                        return "Recovery: " + Owner.SwingRemaining.ToString("0.0", CultureInfo.InvariantCulture) + "s";
                    }
                    else
                    {
                        return SpellStatus;
                    }
            }
        }
        internal bool StationaryCasting => (PendingSpell != null && PendingSpell.Stationary == true);
        internal bool StrikeAnimationPlaying { get; private set; }
        internal bool SpellAnimationPlaying { get; private set; }
        internal double SpellAnimationRate { get; private set; } = 1d;
        public const double StrikeImpactFraction = 1d / 3d;
        public bool CanFollow => Member != null && Member != Run.Party.Lead() && LeaderPosition(out Vector3 Position);
        public bool CanFight => Target != null && Owner.CurrentWeapon() != null
            && Owner.CurrentWeapon().WeaponType != Weapon.WeaponTypes.Range;

        readonly AIObjective Root;
        readonly bool WasAIControlled;
        bool ControlChanged;
        AIObjective Combat;
        PlayerCharacter PendingTarget;
        PreparedSpellCast PendingSpell;
        Skirmish SpellField;
        SpellCard CastingCard;
        double CastRemaining;
        AIObjective CastObjective;
        double FeedbackRemaining;
        string FeedbackMessage = "";
        bool SpellReleasing;
        double WindupRemaining;
        double RecoverySeconds;
        double PerceptionRemaining;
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
            PositionPath = new List<Point>();
            this.Run = Run;
            this.Member = Member;
            this.Spawn = Spawn;
            this.Floor = Floor;
            this.Owner = Owner;
            WasAIControlled = Owner.AIControlled;
            TownPosition = Owner.Position;
            if (Member == null || Member.Seat < 0)
            {
                Owner.AIControlled = true;
            }

            if (Owner.AIProfile == null)
            {
                DefaultAI.ApplyDefaults(Owner);
            }

            Root = new AIObjective { GoalName = "Dungeon", HasFixedPlan = true };
            Owner.DungeonMind = this;
            Owner.SuspendDungeonTownBody();
            Owner.MovementSpeed = Vector3.Zero;
            Owner.ExternalSpeed = Vector3.Zero;
            Owner.DungeonPose = true;
            Owner.PushShortTerm(Root);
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
            return Other != null && Other.CurrentHP > 0 && !Other.Dead && Observable(Other);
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
            return Present && Other != Owner && Vector3.DistanceSquared(Owner.Position, Other.Position) <= Owner.PerceptionRadius * Owner.PerceptionRadius
                && HasLineOfSight(Floor, Owner.Position, Other.Position);
        }

        bool Hostile(PlayerCharacter Other)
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

        static bool AbleToFight(PlayerCharacter Character)
        {
            return Character.CurrentHP > 0 && !Character.Dead && !Character.KnockedOut && !Character.Dying;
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
            Owner.Belief.ListVisibleCharacter.Clear();
            PlayerCharacter Nearest = null;
            float Distance = float.MaxValue;
            foreach (DungeonSpawn ActiveSpawn in Floor.Spawns)
            {
                if (!Visible(ActiveSpawn.Body))
                {
                    continue;
                }

                Owner.Belief.ListVisibleCharacter.Add(ActiveSpawn.Body);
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

                    Owner.Belief.ListVisibleCharacter.Add(Character);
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

            AIObjective Top = Owner.TopObjective();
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
            RememberedPositionSpell = null;
            RememberedPositionTarget = null;
            PositionPlanCurrent = false;
            Route.Clear();
            RouteGoal = new Point(-1, -1);
        }

        internal void Update(GameTime Time)
        {
            double Seconds = Time.ElapsedGameTime.TotalSeconds;
            FeedbackRemaining = Math.Max(0d, FeedbackRemaining - Seconds);
            CombatFeedbackRemaining = Math.Max(0d, CombatFeedbackRemaining - Seconds);
            CombatResultRemaining = Math.Max(0d, CombatResultRemaining - Seconds);
            BodyRetryRemaining = Math.Max(0d, BodyRetryRemaining - Seconds);
            DungeonCombat.Tick(Owner, Seconds);
            Owner.AdvanceDungeonAnimation(Time);
            if (Owner.Incapacitated)
            {
                CancelAttack();
                Owner.EnterIncapacitated();
                return;
            }

            PerceptionRemaining -= Seconds;
            bool DecisionDue = PerceptionRemaining <= 0d;
            if (DecisionDue)
            {
                PositionPlanCurrent = false;
                PerceptionRemaining = 0.25d;
                Perceive();
            }

            AIObjective Top = Owner.TopObjective();
            if (Top == Combat && Combat != null && !Owner.CanUseDungeonCombatBehavior(Combat.ChosenBehavior))
            {
                CancelAttack();
                Owner.PopTopObjective();
                Combat = null;
                return;
            }

            bool WasCasting = Casting;
            TickSpell(Seconds);
            TickAttack(Seconds);
            if (StrikeAnimationPlaying && !WindingUp && Owner.SwingRemaining <= 0d)
            {
                EndStrikeAnimation();
            }
            if (!Casting && Owner.SwingRemaining <= 0d)
            {
                SpellReleasing = false;
                EndSpellAnimation();
            }

            if (WasCasting)
            {
                return;
            }

            if (UpdateYield(Time))
            {
                return;
            }

            if (Top != Root && Top != Combat)
            {
                if ((Top != null && Top.IsPlayerOrder == true))
                {
                    Owner.AdvanceObjectiveSteps(Top, Time);
                    if (Top.ListRemainingStep.Count == 0 && Owner.TopObjective() == Top)
                    {
                        Owner.PopTopObjective();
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

            if (Seat2 >= 0 || !Owner.AIControlled)
            {
                return;
            }

            AIBehavior Chosen;
            if (DecisionDue && !WindingUp && Owner.SwingRemaining <= 0d)
            {
                Chosen = Owner.PickDungeonBehavior();
            }
            else
            {
                Chosen = null;
            }
            if (Chosen is DungeonMeleeBehaviorBase || Chosen is DungeonSpellBehaviorBase || Chosen is DungeonSpellPositionBehaviorBase)
            {
                if (Combat == null || Combat.ChosenBehavior != Chosen)
                {
                    RemoveObjective(Combat);
                    Combat = new AIObjective { GoalName = "Fight", IsFight = true, ChosenBehavior = Chosen };
                    Owner.PushShortTerm(Combat);
                    return;
                }
            }

            if (Owner.TopObjective() == Combat && Combat != null)
            {
                Owner.AdvanceObjectiveSteps(Combat, Time);
                if (Combat.ListRemainingStep.Count == 0)
                {
                    Owner.PopTopObjective();
                    Combat = null;
                }

                return;
            }

            if (Chosen != null && !(Chosen is DungeonMeleeBehaviorBase) && !(Chosen is DungeonSpellBehaviorBase) && !(Chosen is DungeonSpellPositionBehaviorBase) && Root.ListRemainingStep.Count == 0)
            {
                Root.ChosenBehavior = Chosen;
                Root.ListRemainingStep = Chosen.GetAIExecutionPlan(null);
                if (Root.ListRemainingStep.Count > 0)
                {
                    Root.ListRemainingStep[0].OnStarted();
                }
            }

            if (Owner.TopObjective() == Root && Root.ListRemainingStep.Count > 0 && Owner.CanUseDungeonCombatBehavior(Root.ChosenBehavior))
            {
                Owner.AdvanceObjectiveSteps(Root, Time);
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
            if (Owner.Incapacitated)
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
                return WindingUp || Owner.SwingRemaining > 0d;
            }

            if (Visible(Target))
            {
                LastSeenPosition = Target.Position;
                if (InReach(Target))
                {
                    Owner.MovementSpeed = Vector3.Zero;
                    Owner.PlayClip("Idle");
                    if (!WindingUp && Owner.SwingRemaining <= 0d)
                    {
                        BeginStrike(Target, 0.45d);
                    }

                    return true;
                }
            }

            if (!MoveToward(LastSeenPosition, 2f, Time) && !WindingUp && Owner.SwingRemaining <= 0d)
            {
                if (RouteFailed && Visible(Target))
                {
                    Owner.MovementSpeed = Vector3.Zero;
                    Owner.PlayClip("Idle");
                    return true;
                }

                ForgetTarget();
                return false;
            }

            return true;
        }

        bool InReach(PlayerCharacter Other)
        {
            Weapon Attack = Owner.CurrentWeapon();
            return Attack != null && Attack.WeaponType != Weapon.WeaponTypes.Range && Vector3.Distance(Owner.Position,
                Other.Position) <= PracticeMath.ToUnits(Attack.FarRange / PracticeMath.FeetToMeters + Owner.ReachBonusFeet);
        }

        public bool BeginStrike(PlayerCharacter Other, double TotalSeconds)
        {
            if (!double.IsFinite(TotalSeconds) || TotalSeconds <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(TotalSeconds));
            }

            if (WindingUp || Owner.SwingRemaining > 0d || !AbleToFight(Owner) || !Visible(Other) || !AbleToFight(Other) || !Hostile(Other) || !InReach(Other))
            {
                return false;
            }

            double ClipSeconds = Owner.BeginDungeonStrikeAnimation();
            Face(Other);

            StrikeAnimationPlaying = ClipSeconds > 0d;
            PendingTarget = Other;
            if (StrikeAnimationPlaying)
            {
                WindupRemaining = ClipSeconds * StrikeImpactFraction;
            }
            else
            {
                WindupRemaining = Math.Min(0.15d, TotalSeconds);
            }
            if (StrikeAnimationPlaying)
            {
                RecoverySeconds = ClipSeconds - WindupRemaining;
            }
            else
            {
                RecoverySeconds = Math.Max(0.2d, TotalSeconds - WindupRemaining);
            }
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
            SpellReleasing = false;
            if (PendingSpell != null)
            {
                ShowSpellFeedback("Interrupted " + PendingSpell.Name, Color.Orange);
                string SpellStatusAdjustment;

                if (PendingSpell.Cantrip)
                {
                    SpellStatusAdjustment = "";
                }
                else
                {
                    SpellStatusAdjustment = " The committed slot is not refunded.";
                }

                SpellStatus = "Dungeon spell cancelled." + (SpellStatusAdjustment);
                Owner.Logs.AddLog(SpellStatus);
                PendingSpell = null;
                SpellField = null;
                CastingCard = null;
                CastObjective = null;
                Owner.SwingRemaining = Math.Max(Owner.SwingRemaining, DungeonCombat.SpellRecoverySeconds);
            }

            if (PendingTarget != null)
            {
                PendingTarget = null;
                Owner.SwingRemaining = Math.Max(Owner.SwingRemaining, RecoverySeconds);
                Owner.Logs.AddLog("Dungeon attack cancelled.");
            }

            EndStrikeAnimation();
            EndSpellAnimation();
        }

        public bool BeginSpell(PlayerCharacter Other, SpellCard Card)
        {
            if (!PrepareSpell(Other, Card, out Skirmish Field, out PreparedSpellCast Prepared, out string Result))
            {
                SpellStatus = Result;
                Owner.Logs.AddLog(Result);
                return false;
            }

            StopYield();
            PositionPlanCurrent = false;
            Field.Spells.Commit(Prepared, false);
            PendingSpell = Prepared;
            CastingCard = Card;
            SpellField = Field;
            CastRemaining = Prepared.Actions * DungeonCombat.SpellSecondsPerAction;
            CastObjective = Owner.TopObjective();
            if (Prepared.Stationary)
            {
                Owner.MovementSpeed = Vector3.Zero;
                Owner.PlayClip("Idle");
            }

            Face(Other);
            SpellReleasing = false;
            SpellFeedbackColor = Color.Gold;
            BeginSpellAnimation(false, CastRemaining);
            SpellStatus = "Casting " + Prepared.Name + ".";
            Owner.Logs.AddLog(SpellStatus);
            return true;
        }

        public bool CanBeginSpell(PlayerCharacter Other, SpellCard Card, out string Result)
        {
            return PrepareSpell(Other, Card, out Skirmish Field, out PreparedSpellCast Prepared, out Result);
        }

        bool PrepareSpell(PlayerCharacter Other, SpellCard Card, out Skirmish Field, out PreparedSpellCast Prepared, out string Result, Vector3? Origin = null)
        {
            Field = null;
            Prepared = null;
            Result = "";
            if (WindingUp || Owner.SwingRemaining > 0d || !AbleToFight(Owner) || Owner.DungeonMind != this || !Run.AwakeFloors().Contains(Floor.Index) || Card == null || Card.Spell == null
                || !Owner.CombatSpellLoadout.Contains(Card))
            {
                if (Casting)
                {
                    Result = "Already casting.";
                }
                else
 if (WindingUp)
                    {
                        Result = "A melee attack is committed.";
                    }
                    else
 if (Owner.SwingRemaining > 0d)
                        {
                            Result = "Still recovering.";
                        }
                        else
 if (!AbleToFight(Owner))
                            {
                                Result = "Caster is incapacitated.";
                            }
                            else
                            {
                                Result = "Cannot cast that dungeon spell now.";
                            }
                return false;
            }

            Field = new Skirmish();
            if (!Field.Spells.TryPrepare(Owner, Card, Other, Card.BaseRank, false, out Prepared, Origin))
            {
                Result = Field.LastResult;
                return false;
            }

            StrikeRoll Roll = Prepared.Roll;
            if (Roll.IsZone || Roll.UseSustain || !string.IsNullOrEmpty(Roll.SummonEntry) || !string.IsNullOrEmpty(Roll.FormName) || Roll.Sacrifice)
            {
                Result = "This spell requires persistent dungeon effects that are not supported yet.";
                return false;
            }

            if (!ValidSpellTarget(Card, Prepared, Origin))
            {
                Result = "Invalid dungeon spell target: check visibility, range and relationship.";
                return false;
            }

            return true;
        }

        public List<PlayerCharacter> SpellTargets(SpellCard Card)
        {
            List<PlayerCharacter> ListOptions = new List<PlayerCharacter>();
            if (CanBeginSpell(null, Card, out string Result))
            {
                ListOptions.Add(null);
                return ListOptions;
            }

            foreach (KeyValuePair<PlayerCharacter, Vector3> ActiveBody in Run.FloorBodies(Floor))
            {
                if ((ActiveBody.Key == Owner || Observable(ActiveBody.Key)) && !ListOptions.Contains(ActiveBody.Key) && CanBeginSpell(ActiveBody.Key, Card, out Result))
                {
                    ListOptions.Add(ActiveBody.Key);
                }
            }

            return ListOptions;
        }

        internal bool ChooseSpell(out SpellCard Card, out PlayerCharacter Other)
        {
            Card = null;
            Other = null;
            if (Owner.CombatSpellLoadout.Count == 0 || WindingUp || Owner.SwingRemaining > 0d || !AbleToFight(Owner))
            {
                return false;
            }

            CombatSpellUtility Utility = KnownSpellUtility(out Skirmish Known);
            CombatTaste Taste = FightStand.TasteOf(Owner);
            float WeaponRange;
            if (Owner.CurrentWeapon() == null)
            {
                WeaponRange = 0f;
            }
            else
            {
                WeaponRange = Owner.CurrentWeapon().FarRange / PracticeMath.FeetToMeters + Owner.ReachBonusFeet;
            }
            bool StrikeAvailable = Target != null && Visible(Target) && InReach(Target) && Owner.HasEligibleDungeonMelee();
            bool ThreatVisible = Target != null && Visible(Target);
            float BestValue = 0f;
            foreach (SpellCard ActiveCard in Owner.CombatSpellLoadout)
            {
                foreach (PlayerCharacter ActiveTarget in Known.Bodies)
                {
                    if (!PrepareSpell(ActiveTarget, ActiveCard, out Skirmish Field, out PreparedSpellCast Prepared, out string Result))
                    {
                        continue;
                    }

                    StrikeRoll Probe = Prepared.Roll;
                    if (!ThreatVisible && Probe.HealAmount <= 0 && !Probe.ClearDying && string.IsNullOrEmpty(Probe.RecoverPersistent))
                    {
                        continue;
                    }

                    float Value = Utility.ScoreSpellTarget(Owner, ActiveCard, ActiveTarget, Probe, Hostile(ActiveTarget), Taste, WeaponRange);
                    float StrikeOpportunity;
                    if (StrikeAvailable)
                    {
                        StrikeOpportunity = CombatSpellUtility.StrikeValueForActions(Owner, Target, ActiveCard.Actions);
                    }
                    else
                    {
                        StrikeOpportunity = 0f;
                    }
                    float RequiredValueAdjustment;

                    if (ActiveCard.Cantrip)
                    {
                        RequiredValueAdjustment = 0.25f;
                    }
                    else
                    {
                        RequiredValueAdjustment = 2f;
                    }

                    float RequiredValue = StrikeOpportunity + (RequiredValueAdjustment);
                    if (Value > RequiredValue && (Value > BestValue || Value == BestValue && ActiveCard.Cantrip && (Card != null && Card.Cantrip == false)))
                    {
                        BestValue = Value;
                        Card = ActiveCard;
                        Other = ActiveTarget;
                    }
                }
            }

            return Card != null;
        }

        CombatSpellUtility KnownSpellUtility(out Skirmish Known)
        {
            Known = new Skirmish();
            foreach (KeyValuePair<PlayerCharacter, Vector3> ActiveBody in Run.FloorBodies(Floor))
            {
                if (ActiveBody.Key == Owner || Observable(ActiveBody.Key))
                {
                    Known.Bodies.Add(ActiveBody.Key);
                }
            }

            return new CombatSpellUtility(Known, (Caster, Target) => Hostile(Target), (Caster, Target) => Target == Owner
                || Friendly(Target.DungeonMind), (From, To) => HasLineOfSight(Floor, From, To));
        }

        bool ValidSpellTarget(SpellCard Card, PreparedSpellCast Prepared, Vector3? Origin = null)
        {
            PlayerCharacter Other = Prepared.Target;
            if (!Prepared.InRange(Origin) || Other != null && (Other.Dead || Other.CurrentHP <= 0 && !OverworldSpellTargeting.CanTargetAtZeroHP(Other, Prepared.Roll) || Other != Owner
                && !Observable(Other)))
            {
                return false;
            }

            PlayerCharacter OwnerBeforeSelection = Owner;

            StrikeRoll RollBeforeSelection = Prepared.Roll;

            bool IsHostileTarget = Other != null && Hostile(Other);

            bool OtherCondition = Other == Owner;

            if (!OtherCondition)
            {
                PlayerCharacter Other2 = Other;
                DungeonCharacterMind DungeonMind4 = null;
                if (Other2 != null)
                {
                    DungeonMind4 = Other2.DungeonMind;
                }
            
                OtherCondition = Friendly(DungeonMind4);
            }

            return OverworldSpellTargeting.IsValidRelationship(OwnerBeforeSelection, Card, Other, RollBeforeSelection, IsHostileTarget, OtherCondition);
        }

        void TickSpell(double Seconds)
        {
            if (PendingSpell == null)
            {
                return;
            }
        
        
            if (Owner.TopObjective() != CastObjective)
            {
                CancelAttack();
                return;
            }
        
        
            CastRemaining -= Seconds;
            if (CastRemaining > 0d)
            {
                return;
            }
        
        
            PreparedSpellCast Prepared = PendingSpell;
            SpellCard Card = CastingCard;
            Skirmish Field = SpellField;
            PendingSpell = null;
            SpellField = null;
            CastingCard = null;
            CastObjective = null;
            bool Released = ValidSpellTarget(Card, Prepared);
            if (Released)
            {
                Vector3 Center;
                if (Prepared.Target == null)
                {
                    Center = Owner.Position;
                }
                else
                {
                    Center = Prepared.Target.Position;
                }
                foreach (KeyValuePair<PlayerCharacter, Vector3> ActiveBody in Run.FloorBodies(Floor))
                {
                    if (HasLineOfSight(Floor, Center, ActiveBody.Value))
                    {
                        Field.Add(ActiveBody.Key);
                    }
                }
        
        
                Dictionary<PlayerCharacter, CreatureHealth> DicHealthBeforeSpell = new Dictionary<PlayerCharacter, CreatureHealth>();
                foreach (PlayerCharacter ActiveBody in Field.Bodies)
                {
                    DicHealthBeforeSpell[ActiveBody] = new CreatureHealth(ActiveBody.CurrentHP, ActiveBody.TempHP);
                }
        
                Field.Spells.Resolve(Prepared, null, RandomHelper.Next(20) + 1, 0);
                foreach (KeyValuePair<PlayerCharacter, CreatureHealth> ActiveHealth in DicHealthBeforeSpell)
                {
                    if (ActiveHealth.Key.DungeonMind != null)
                    {
                        ActiveHealth.Key.DungeonMind.ShowHealthChange(ActiveHealth.Value.HP, ActiveHealth.Value.TemporaryHP);
                    }
                }
        
                ShowCombatResult(Field.LastResult);
                if (Prepared.Target != null && DicHealthBeforeSpell.TryGetValue(Prepared.Target, out CreatureHealth Before) && Before.HP == Prepared.Target.CurrentHP
                    && Before.TemporaryHP == Prepared.Target.TempHP && Prepared.Roll.IsSpellAttack)
                {
                    if (Prepared.Target.DungeonMind != null)
                    {
                        string SelectedMessage;

                        if (Field.LastDegree == StrikeDegree.Failure || Field.LastDegree == StrikeDegree.CriticalFailure)
                        {
                            SelectedMessage = "Miss";
                        }
                        else
                        {
                            SelectedMessage = "No damage";
                        }

                        Prepared.Target.DungeonMind.ShowCombatFeedback(SelectedMessage, Color.LightGray);
                    }
                }
        
                ShowSpellFeedback("Released " + Prepared.Name, Color.LightGreen);
                SpellStatus = Field.LastResult;
                Owner.Logs.AddLog(SpellStatus);
                if (Prepared.Target != null && Prepared.Target != Owner)
                {
                    Prepared.Target.Logs.AddLog(Field.LastResult);
                }
        
        
                foreach (DungeonSpawn ActiveSpawn in Floor.Spawns)
                {
                    if (ActiveSpawn.Body != null)
                    {
                        ActiveSpawn.HP = ActiveSpawn.Body.CurrentHP;
                        if (ActiveSpawn.Kind == DungeonPersonKind.Monster)
                        {
                            DungeonPay.Claim(LifeSync.Home, ActiveSpawn);
                        }
                    }
                }
            }
            else
            {
                ShowSpellFeedback("Failed " + Prepared.Name, Color.OrangeRed);
                string SpellStatusAdjustment2;

                if (Prepared.Cantrip)
                {
                    SpellStatusAdjustment2 = "";
                }
                else
                {
                    SpellStatusAdjustment2 = " The committed slot is not refunded.";
                }

                SpellStatus = "Dungeon spell failed: target is no longer valid, visible or within range." + (SpellStatusAdjustment2);
                Owner.Logs.AddLog(SpellStatus);
            }
        
        
            Owner.SwingRemaining = Math.Max(0d, DungeonCombat.SpellRecoverySeconds + CastRemaining);
            EndSpellAnimation();
            SpellReleasing = Owner.SwingRemaining > 0d && Released;
            if (SpellReleasing)
            {
                BeginSpellAnimation(true, DungeonCombat.SpellRecoverySeconds);
                if (SpellAnimationPlaying && CastRemaining < 0d)
                {
                    Owner.AdvanceDungeonSpellAnimation(-CastRemaining);
                }
            }
        }

        void ShowSpellFeedback(string Message, Color Color)
        {
            FeedbackMessage = Message;
            FeedbackRemaining = 1d;
            SpellFeedbackColor = Color;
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
            int TemporaryChange = Owner.TempHP - TemporaryBefore;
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

        void BeginSpellAnimation(bool Release, double Seconds)
        {
            double Duration = Owner.BeginDungeonSpellAnimation(Release);
            SpellAnimationPlaying = Duration > 0d;
            if (SpellAnimationPlaying)
            {
                SpellAnimationRate = Duration / Seconds;
            }
            else
            {
                SpellAnimationRate = 1d;
            }
        }

        internal void RefreshSpellAnimation()
        {
            SpellAnimationPlaying = false;
            SpellAnimationRate = 1d;
            double Seconds;
            if (Casting)
            {
                Seconds = PendingSpell.Actions * DungeonCombat.SpellSecondsPerAction;
            }
            else
 if (SpellReleasing)
                {
                    Seconds = DungeonCombat.SpellRecoverySeconds;
                }
                else
                {
                    Seconds = 0d;
                }
            if (Seconds > 0d)
            {
                BeginSpellAnimation(SpellReleasing, Seconds);
                if (SpellAnimationPlaying)
                {
                    double CastRemaining2;

                    if (Casting)
                    {
                        CastRemaining2 = CastRemaining;
                    }
                    else
                    {
                        CastRemaining2 = Owner.SwingRemaining;
                    }

                    Owner.AdvanceDungeonSpellAnimation(Math.Max(0d, Seconds - (CastRemaining2)));
                }
            }
        }

        void EndSpellAnimation()
        {
            if (SpellAnimationPlaying)
            {
                SpellAnimationPlaying = false;
                SpellAnimationRate = 1d;
                Owner.EndDungeonActionAnimation();
            }
        }

        void EndStrikeAnimation()
        {
            if (StrikeAnimationPlaying)
            {
                StrikeAnimationPlaying = false;
                Owner.EndDungeonActionAnimation();
            }
        }

        internal void ChangeControl()
        {
            ControlChanged = true;
            CancelAttack();
        }

        void TickAttack(double Seconds)
        {
            if (PendingTarget == null)
            {
                return;
            }
        
        
            WindupRemaining -= Seconds;
            if (WindupRemaining > 0d)
            {
                return;
            }
        
        
            PlayerCharacter Victim = PendingTarget;
            PendingTarget = null;
            if (Visible(Victim) && AbleToFight(Victim) && Hostile(Victim) && InReach(Victim))
            {
                int Before = Victim.CurrentHP;
                int TemporaryBefore = Victim.TempHP;
                LifeSimCombatOperations.TryBeginRealTimeStrike(Owner, Victim, RecoverySeconds, out string Result, out StrikeDegree? Degree);
                ShowCombatResult(Result);
                if (Before == Victim.CurrentHP && TemporaryBefore == Victim.TempHP)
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
        
        
            Owner.SwingRemaining = Math.Max(0d, RecoverySeconds + WindupRemaining);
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

            if (Casting)
            {
                CancelAttack();
            }

            Target = Spawn.Body;
            LastSeenPosition = Target.Position;
            AIObjective SelectedAIObjective = Owner.TopObjective();

            bool? IsPlayerOrder2 = null;

            if (SelectedAIObjective != null)
            {
                IsPlayerOrder2 = SelectedAIObjective.IsPlayerOrder;
            }

            if (IsPlayerOrder2 == true && Owner.TopObjective().GoalName == "Fight")
            {
                return true;
            }

            CancelAttack();
            Owner.GiveOrder("Fight", new List<AutomatedAction> { new DungeonFightStep(Owner) });
            return true;
        }

        internal DungeonSpawn VisibleFoe()
        {
            Perceive();
            DungeonSpawn Nearest = null;
            float Distance = float.MaxValue;
            foreach (DungeonSpawn ActiveSpawn in Floor.Spawns)
            {
                if (ActiveSpawn.Kind != DungeonPersonKind.Monster || !Owner.Belief.ListVisibleCharacter.Contains(ActiveSpawn.Body))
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

        bool MoveToward(Vector3 Goal, float StopDistance, GameTime Time)
        {
            Vector2 Delta = new Vector2(Goal.X - Owner.Position.X, Goal.Y - Owner.Position.Y);
            if (Delta.Length() <= StopDistance)
            {
                Owner.MovementSpeed = Vector3.Zero;
                Owner.PlayClip("Idle");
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
            AIObjective Top = Owner.TopObjective();
            bool ShouldUpdateCombatAI = Owner.DungeonMind == this && AbleToFight(Owner) && Owner.AIControlled && (Member == null || Member.Seat < 0) && !WindingUp && Owner.SwingRemaining <= 0d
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
            
                    IsFollowingCombatOrder = Owner.CanUseDungeonCombatBehavior(ChosenBehaviorOrDefault);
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

            foreach (KeyValuePair<PlayerCharacter, Vector3> ActiveBody in Run.FloorBodies(Floor))
            {
                DungeonCharacterMind Other = ActiveBody.Key.DungeonMind;
                Vector2 Offset = new Vector2(ActiveBody.Value.X - Owner.Position.X, ActiveBody.Value.Y - Owner.Position.Y);
                if (!Friendly(Other) || Other == this || Other == YieldingFor || Other.YieldingFor != null || Other.Passing != null || Offset.LengthSquared() > 24f * 24f
                    || Math.Abs(ActiveBody.Value.Z - Owner.Position.Z) >= PhysicsManager.CharacterLength || Vector2.Dot(Offset, Direction) <= 0f || !Visible(Other.Owner) || !Other.CanYield())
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
                    PassObjective = Requester.Owner.TopObjective();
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
                        || Vector3.DistanceSquared(Owner.Position, End) > Owner.PerceptionRadius * Owner.PerceptionRadius || !HasLineOfSight(Floor, Owner.Position, End)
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

        Vector3 CellPosition(Point Cell)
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
            if (!CanYield() || !Friendly(YieldingFor) || YieldingFor.Owner.DungeonMind != YieldingFor || !AbleToFight(YieldingFor.Owner) || YieldingFor.Owner.TopObjective() != PassObjective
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
                Owner.MovementSpeed = Vector3.Zero;
                Owner.PlayClip("Idle");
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
            FeedbackRemaining = 0d;
            CombatFeedbackRemaining = 0d;
            CombatResultRemaining = 0d;
            if (!ControlChanged)
            {
                Owner.AIControlled = WasAIControlled;
            }
            if (Member != null)
            {
                Owner.Position = TownPosition;
            }
            Owner.MovementSpeed = Vector3.Zero;
            for (int A = Owner.ListAIObjective.Count - 1; A >= 0; A--)
            {
                AIObjective ActiveObjective = Owner.ListAIObjective[A];
                if (ActiveObjective.IsPlayerOrder && ActiveObjective.ListRemainingStep.Exists(ActiveStep => ActiveStep is DungeonFightStep))
                {
                    RemoveObjective(ActiveObjective);
                }
            }

            RemoveObjective(Combat);
            RemoveObjective(Root);
            Owner.DungeonMind = null;
            Owner.DungeonPose = false;
            Owner.ExternalSpeed = Vector3.Zero;
            if (Member != null)
            {
                Owner.RestoreDungeonTownBody();
            }
            Owner.DungeonPose = false;
            Owner.Belief.ListVisibleCharacter.Clear();
        }

        void RemoveObjective(AIObjective Objective)
        {
            if (Objective == null)
            {
                return;
            }

            if (Owner.TopObjective() == Objective)
            {
                Owner.PopTopObjective();
            }
            else
            {
                Owner.RemoveDungeonObjective(Objective);
            }
        }
    }

    public abstract class DungeonBehavior : LifeSimBehavior
    {
        protected DungeonBehavior(string Goal, string Name)
            : base(Goal, Name)
        {
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            throw new NotSupportedException("Dungeon behaviors execute through objective plans.");
        }
    }

    public abstract class DungeonMeleeBehaviorBase : DungeonBehavior
    {
        protected DungeonMeleeBehaviorBase()
            : base("Fight", "Dungeon Melee")
        {
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if ((Params != null && Params.Owner != null && Params.Owner.DungeonMind != null && Params.Owner.DungeonMind.CanFight == true))
            {
                EligibilityWeight = 40;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if ((Params == null || Params.Owner == null || Params.Owner.DungeonMind == null))
            {
                return new List<AutomatedAction>();
            }
            else
            {
                return new List<AutomatedAction>
                {
                    new DungeonFightStep(Params.Owner)
                };
            }
        }
    }

    public abstract class DungeonSpellBehaviorBase : DungeonBehavior
    {
        internal const int CastingWeight = 60;

        protected DungeonSpellBehaviorBase()
            : base("Fight", "Dungeon Spell")
        {
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            DungeonCharacterMind Mind;

            if (Params != null)
            {
                if (Params.Owner != null)
                {
                    Mind = Params.Owner.DungeonMind;
                }
                else
                {
                    Mind = null;
                }
            }
            else
            {
                Mind = null;
            }
            if (Mind != null && Mind.ChooseSpell(out SpellCard Card, out PlayerCharacter Target))
            {
                EligibilityWeight = CastingWeight;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            DungeonCharacterMind Mind;

            if (Params != null)
            {
                if (Params.Owner != null)
                {
                    Mind = Params.Owner.DungeonMind;
                }
                else
                {
                    Mind = null;
                }
            }
            else
            {
                Mind = null;
            }
            if (Mind != null && Mind.ChooseSpell(out SpellCard Card, out PlayerCharacter Target))
            {
                return new List<AutomatedAction>
                {
                    new DungeonSpellStep(Params.Owner, Card, Target)
                };
            }
            else
            {
                return new List<AutomatedAction>();
            }
        }
    }

    sealed class DungeonSpellStep : LifeSimStep
    {
        readonly SpellCard Card;
        readonly PlayerCharacter Target;
        bool Started;

        public DungeonSpellStep(PlayerCharacter Owner, SpellCard Card, PlayerCharacter Target)
            : base("Dungeon Spell", Owner, 0d)
        {
            this.Card = Card;
            this.Target = Target;
        }

        public override bool Update(GameTime gameTime)
        {
            if (Owner.DungeonMind == null)
            {
                return false;
            }

            if (!Started)
            {
                if (!Owner.DungeonMind.ChooseSpell(out SpellCard CurrentCard, out PlayerCharacter CurrentTarget) || CurrentCard != Card || CurrentTarget != Target)
                {
                    Owner.Logs.AddLog("Dungeon spell plan is no longer useful or available.");
                    return false;
                }

                Started = Owner.DungeonMind.BeginSpell(Target, Card);
                return Started;
            }

            return Owner.DungeonMind.Casting || Owner.SwingRemaining > 0d;
        }

        public override void OnCancel()
        {
            if (Started)
            {
                if (Owner.DungeonMind != null)
                {
                    Owner.DungeonMind.CancelAttack();
                }
            }

            base.OnCancel();
        }

        protected override AutomatedAction Copy()
        {
            return new DungeonSpellStep(Owner, Card, Target);
        }
    }

    sealed class DungeonFightStep : LifeSimStep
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

    public partial class PlayerCharacter
    {
        public DungeonCharacterMind DungeonMind { get; internal set; }

        internal void SuspendDungeonTownBody()
        {
            if (Physics != null)
            {
                Physics.Release(this);
            }
        }

        internal void RestoreDungeonTownBody()
        {
            if (!AIControlled)
            {
                if (Physics != null)
                {
                    Physics.Adopt(this);
                }
            }
        }

        internal void AdvanceDungeonNeeds(GameTime Time)
        {
            AdvanceNeeds(Time, true);
        }

        internal void RemoveDungeonObjective(AIObjective Objective)
        {
            foreach (AutomatedAction ActiveStep in Objective.ListRemainingStep)
            {
                ActiveStep.OnCancel();
            }

            ListAIObjective.Remove(Objective);
            RefreshCombatFlag();
        }

        internal AIBehavior PickDungeonBehavior()
        {
            List<AIBehavior> ListForbidden;
            List<AIBehavior> ListCandidates = AutonomousBehaviors(out ListForbidden);
            ListCandidates.RemoveAll(ActiveBehavior => !(ActiveBehavior is DungeonBehavior));
            ListForbidden.RemoveAll(ActiveBehavior => !(ActiveBehavior is DungeonBehavior));
            AIDecisionTrace Decision = ScoreCandidates(ListCandidates, "Dungeon action", ListForbidden);
            LastAIDecision = Decision;
            return SelectBestBehavior(ListCandidates, Decision);
        }

        internal bool CanUseDungeonCombatBehavior(AIBehavior Behavior)
        {
            List<AIBehavior> ListForbidden;
            return AutonomousBehaviors(out ListForbidden).Contains(Behavior) && (!(Behavior is DungeonSpellPositionBehaviorBase) || HasDungeonSpellCapability());
        }

        internal bool HasDungeonSpellCapability()
        {
            List<AIBehavior> ListForbidden;
            return AutonomousBehaviors(out ListForbidden).Exists(ActiveBehavior => ActiveBehavior is DungeonSpellBehaviorBase
                && (long)DungeonSpellBehaviorBase.CastingWeight + ActiveBehavior.WeightAdjustment + WeightDelta(ActiveBehavior.BehaviorName) > 0 && !MissesRealTimeWindow(ActiveBehavior)
                && !MissesTurnPoints(ActiveBehavior));
        }

        internal bool HasEligibleDungeonMelee()
        {
            List<AIBehavior> ListForbidden;
            List<AIBehavior> ListCandidates = AutonomousBehaviors(out ListForbidden);
            ListCandidates.RemoveAll(ActiveBehavior => !(ActiveBehavior is DungeonMeleeBehaviorBase));
            ScoreCandidates(ListCandidates, "Dungeon melee opportunity", new List<AIBehavior>());
            return ListCandidates.Exists(ActiveBehavior => ActiveBehavior.EligibilityWeight > 0);
        }
    }
}
