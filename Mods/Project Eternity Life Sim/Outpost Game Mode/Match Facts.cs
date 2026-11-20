using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class MatchFacts
    {
        public Vector3 OurFlag;
        public Vector3 EnemyFlag;
        public Vector3 DroppedFlag;
        public bool FlagIsDropped;
        public PlayerCharacter Holder;
        public PlayerCharacter EnemyCarrier;
        public List<Outpost> Outposts;
        public int Eggs;
        public int Points;
        public int TurretCost = 50;
        public int WallCost = 20;
        public int MineCost = 25;
        public int SpikeCost = 15;
        public int RadarCost = 30;
        public int DepotCost = 40;
        public int JumpPadCost = 20;
        public int SpeedStripCost = 15;
        public int FireWallCost = 25;
        public float SecondsPerEgg = 10f;
        public float PointRemainder;
        public float EggRemainder;

        public MatchFacts()
        {
            Outposts = new List<Outpost>();
        }


        public int CountHeldBy(OutpostSide Side)
        {
            int Count = 0;
            for (int O = 0; O < Outposts.Count; O++)
            {
                if (Outposts[O].Side == Side)
                {
                    Count++;
                }
            }

            return Count;
        }

        public void TickBase(float Seconds)
        {
            if (Seconds <= 0f)
            {
                return;
            }

            PointRemainder += Seconds * CountHeldBy(OutpostSide.Ours);
            int Earned = (int)PointRemainder;
            if (Earned > 0)
            {
                Points += Earned;
                PointRemainder -= Earned;
            }

            if (SecondsPerEgg <= 0f)
            {
                return;
            }

            EggRemainder += Seconds;
            while (EggRemainder >= SecondsPerEgg)
            {
                Eggs++;
                EggRemainder -= SecondsPerEgg;
            }
        }

        public Outpost Nearest(Vector3 From, OutpostSide Side, bool NeedsLivingCreature)
        {
            Outpost Best = null;
            float BestDistance = float.MaxValue;
            for (int O = 0; O < Outposts.Count; O++)
            {
                Outpost Candidate = Outposts[O];
                if (Candidate.Side != Side)
                {
                    continue;
                }

                if (NeedsLivingCreature && !Candidate.CreatureAlive)
                {
                    continue;
                }

                float Distance = Vector3.Distance(From, Candidate.Position);
                if (Distance < BestDistance)
                {
                    Best = Candidate;
                    BestDistance = Distance;
                }
            }

            return Best;
        }
    }

    public enum OutpostSide { Empty, Ours, Enemy, }

    public class Outpost
    {
        public string Name;
        public MapInfo Chunk;
        public Vector3 Position;
        public OutpostSide Side;
        public bool CreatureAlive;
    }

    public static class MatchRole
    {
        public static bool Accepts(PlayerCharacter Character, string RoleName)
        {
            return Character != null && !Character.AISelection.Forbids(RoleName);
        }

        public static AIObjective Order(PlayerCharacter Owner, LifeSimBehavior Action, Vector3 Place, float Leash, bool Standing)
        {
            if (Owner == null || Action == null || !Accepts(Owner, Action.BehaviorName))
            {
                return null;
            }

            Action.Init(Owner.SharedMapContex);
            AIObjective Bottom = new AIObjective();
            Bottom.GoalName = Action.GoalName;
            Bottom.ChosenBehavior = Action;
            Bottom.IsStandingOrder = Standing;
            Bottom.HasPlace = true;
            Bottom.Place = Place;
            Bottom.LeashRadius = Leash;
            return Bottom;
        }

        public static void AssignFlagRoles(IList<PlayerCharacter> Team, MatchFacts Match)
        {
            if (Team == null || Match == null)
            {
                return;
            }

            bool[] ArrayTaken = new bool[4];
            string[] ArrayNames = { "Take the Flag", "Guard our Flag", "Disrupt", "Escort the Holder" };
            for (int T = 0; T < Team.Count; T++)
            {
                PlayerCharacter Character = Team[T];
                for (int N = 0; N < ArrayNames.Length; N++)
                {
                    if (ArrayTaken[N] || !Accepts(Character, ArrayNames[N]))
                    {
                        continue;
                    }

                    LifeSimBehavior Action = FlagAction(N, Match);
                    float Leash;
                    if (N == 0)
                    {
                        Leash = 0f;
                    }
                    else
                    {
                        Leash = 40f;
                    }
                    Vector3 Place;
                    if (N == 0)
                    {
                        Place = Match.EnemyFlag;
                    }
                    else
                    {
                        Place = Match.OurFlag;
                    }
                    AIObjective Bottom = Order(Character, Action, Place, Leash, true);
                    if (Bottom == null)
                    {
                        continue;
                    }

                    Character.Orders.CommitBottom(Bottom);
                    ArrayTaken[N] = true;
                    break;
                }
            }
        }

        static LifeSimBehavior FlagAction(int Role, MatchFacts Match)
        {
            if (Role == 0)
            {
                TakeTheFlagBehavior Take = new TakeTheFlagBehavior();
                Take.Match = Match;
                return Take;
            }

            if (Role == 1)
            {
                GuardOurFlagBehavior Guard = new GuardOurFlagBehavior();
                Guard.Match = Match;
                return Guard;
            }

            if (Role == 2)
            {
                DisruptBehavior Disrupt = new DisruptBehavior();
                Disrupt.Match = Match;
                return Disrupt;
            }

            EscortHolderBehavior Escort = new EscortHolderBehavior();
            Escort.Match = Match;
            return Escort;
        }
    }

    public class TakeTheFlagBehavior : LifeSimBehavior
    {
        public MatchFacts Match;

        public TakeTheFlagBehavior()
            : base("Take the Flag", "Take the Flag")
        {
        }

        public override AIBehavior Copy()
        {
            TakeTheFlagBehavior Clone = new TakeTheFlagBehavior();
            CopyTo(Clone);
            Clone.Match = Match;
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || Match == null)
            {
                return new List<AutomatedAction>();
            }

            Vector3 Goal = Match.EnemyFlag;
            if (Match.FlagIsDropped)
            {
                Goal = Match.DroppedFlag;
            }

            if (Match.Holder == Params.Owner)
            {
                Goal = Match.OurFlag;
            }

            return LifePlan.GoTo(Params.Owner, Params.CurrentMapInfo, Goal);
        }

        public override bool Tracks(out Vector3 Point)
        {
            Point = Vector3.Zero;
            if (Params == null || Params.Owner == null || Match == null)
            {
                return false;
            }

            Point = Match.EnemyFlag;
            if (Match.FlagIsDropped)
            {
                Point = Match.DroppedFlag;
            }

            if (Match.Holder == Params.Owner)
            {
                Point = Match.OurFlag;
            }

            return true;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || Match == null || !MatchRole.Accepts(Params.Owner, BehaviorName))
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = 1;
            }
        }
    }

    public class GuardOurFlagBehavior : LifeSimBehavior
    {
        public MatchFacts Match;

        public GuardOurFlagBehavior()
            : base("Guard our Flag", "Guard our Flag")
        {
        }

        public override AIBehavior Copy()
        {
            GuardOurFlagBehavior Clone = new GuardOurFlagBehavior();
            CopyTo(Clone);
            Clone.Match = Match;
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || Match == null)
            {
                return new List<AutomatedAction>();
            }

            return LifePlan.GoTo(Params.Owner, Params.CurrentMapInfo, Match.OurFlag);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || Match == null || !MatchRole.Accepts(Params.Owner, BehaviorName))
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = 1;
            }
        }
    }

    public class DisruptBehavior : LifeSimBehavior
    {
        public MatchFacts Match;

        public DisruptBehavior()
            : base("Disrupt", "Disrupt")
        {
        }

        public override AIBehavior Copy()
        {
            DisruptBehavior Clone = new DisruptBehavior();
            CopyTo(Clone);
            Clone.Match = Match;
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || Match == null)
            {
                return new List<AutomatedAction>();
            }

            if (Match.EnemyCarrier != null)
            {
                MapInfo Chunk = Match.EnemyCarrier.SharedMapContex.CurrentMapInfo;
                return LifePlan.GoTo(Params.Owner, Chunk, Match.EnemyCarrier.Position);
            }

            return LifePlan.GoTo(Params.Owner, Params.CurrentMapInfo, Match.OurFlag);
        }

        public override bool Tracks(out Vector3 Point)
        {
            if (Match == null)
            {
                Point = Vector3.Zero;
            }
            else
            {
                Point = Match.OurFlag;
            }
            if (Params == null || Params.Owner == null || Match == null)
            {
                return false;
            }

            if (Match.EnemyCarrier != null)
            {
                Point = Match.EnemyCarrier.Position;
            }

            return true;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || Match == null || !MatchRole.Accepts(Params.Owner, BehaviorName))
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = 1;
            }
        }
    }

    public class EscortHolderBehavior : LifeSimBehavior
    {
        public MatchFacts Match;
        public Vector3 Offset;

        public EscortHolderBehavior()
            : base("Escort the Holder", "Escort the Holder")
        {
            Offset = new Vector3(0f, 16f, 0f);
        }

        public override AIBehavior Copy()
        {
            EscortHolderBehavior Clone = new EscortHolderBehavior();
            CopyTo(Clone);
            Clone.Match = Match;
            Clone.Offset = Offset;
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || Match == null)
            {
                return new List<AutomatedAction>();
            }

            if (Match.Holder != null && Match.Holder != Params.Owner)
            {
                MapInfo Chunk = Match.Holder.SharedMapContex.CurrentMapInfo;
                return LifePlan.GoTo(Params.Owner, Chunk, Match.Holder.Position + Offset);
            }

            if (Match.FlagIsDropped)
            {
                return LifePlan.GoTo(Params.Owner, Params.CurrentMapInfo, Match.DroppedFlag);
            }

            return new List<AutomatedAction>();
        }

        public override bool Tracks(out Vector3 Point)
        {
            Point = Vector3.Zero;
            if (Params == null || Params.Owner == null || Match == null)
            {
                return false;
            }

            if (Match.Holder != null && Match.Holder != Params.Owner)
            {
                Point = Match.Holder.Position + Offset;
                return true;
            }

            if (Match.FlagIsDropped)
            {
                Point = Match.DroppedFlag;
                return true;
            }

            return false;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (Params == null || Params.Owner == null || Match == null || !MatchRole.Accepts(Params.Owner, BehaviorName))
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = 1;
            }
        }
    }
}
