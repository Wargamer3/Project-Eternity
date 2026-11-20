using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class WashAction : LifeSimStep
    {
        private readonly int HygieneRelief;

        public WashAction(PlayerCharacter Owner, int HygieneRelief)
            : base("Wash", Owner, 4)
        {
            this.HygieneRelief = HygieneRelief;
        }

        protected override AutomatedAction Copy()
        {
            return new WashAction(Owner, HygieneRelief);
        }

        protected override void OnFinished()
        {
            Owner.Hygiene = System.Math.Max(0, Owner.Hygiene - HygieneRelief);
        }
    }

    public class WashInteraction : LifeInteraction
    {
        public override string Name => "Wash";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            FurnitureItem Fixture;
            if (Context == null)
            {
                Fixture = null;
            }
            else
            {
                Fixture = Context.Target as FurnitureItem;
            }
            if (Context == null || Fixture == null || Context.Other != null || !FurniturePrivacy.IsWashFixture(Fixture.Interaction))
            {
                return;
            }

            PlayerCharacter Who = Context.Actor;
            MapInfo Map = Context.Area;
            Choices.Add(new InteractionChoice { Label = "Wash", Order = 30, Run = () => WashInteraction.QueueWash(Who, Fixture, Map) });
        }

        public static void QueueWash(PlayerCharacter Character, FurnitureItem Fixture, MapInfo Map)
        {
            string FurnitureName;

            if (Fixture == null)
            {
                FurnitureName = "";
            }
            else
            {
                FurnitureName = Fixture.Interaction;
            }

            CatalogItem Card = BuildCatalog.Find(FurnitureName);
            int Hygiene;
            if (Card == null)
            {
                Hygiene = 0;
            }
            else
            {
                Hygiene = Card.Hygiene;
            }
            FurnitureUse.QueueUse(Character, Fixture, Map, "Hygiene", new WashAction(Character, Hygiene * 5));
        }
    }

    public class ToiletAction : LifeSimStep
    {
        public ToiletAction(PlayerCharacter Owner)
            : base("Use Toilet", Owner, 4d)
        {
        }

        protected override void OnFinished()
        {
            Owner.Bladder = System.Math.Max(0, Owner.Bladder - 60);
        }

        protected override AutomatedAction Copy()
        {
            return new ToiletAction(Owner);
        }
    }

    public class ToiletInteraction : LifeInteraction
    {
        public override string Name => "Use Toilet";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            InteractionContext Context2 = Context;

            ILifeInteractable Target2 = null;

            if (Context2 != null)
            {
                Target2 = Context2.Target;
            }

            FurnitureItem Fixture = Target2 as FurnitureItem;
            if (Fixture == null || Context.Other != null || !FurniturePrivacy.IsToilet(Fixture.Interaction))
            {
                return;
            }

            Choices.Add(new InteractionChoice
            {
                Label = "Use Toilet", Order = 30,
                Run = () => ToiletInteraction.QueueToiletUse(Context.Actor, Fixture, Context.Area),
            });
        }

        public static void QueueToiletUse(PlayerCharacter Character, FurnitureItem Fixture, MapInfo Map)
        {
            FurnitureUse.QueueUse(Character, Fixture, Map, "Bladder", new ToiletAction(Character));
        }
    }

    public class SitAction : LifeSimStep
    {

        public override Pose PoseNeeded => Pose.Sit;

        public override Pose PoseLeft => Pose.Sit;
        public SitAction(PlayerCharacter Owner)
            : base("Sit", Owner, 0.4)
        {
        }

        protected override AutomatedAction Copy()
        {
            return new SitAction(Owner);
        }

        protected override void OnFinished()
        {
            Owner.Comfort = System.Math.Max(0, Owner.Comfort - 20);
        }
    }

    public class SitInteraction : LifeInteraction
    {
        public override string Name => "Sit";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            FurnitureItem Box;
            if (Context == null)
            {
                Box = null;
            }
            else
            {
                Box = Context.Target as FurnitureItem;
            }
            if (Context == null || Box == null || Context.Other != null || !FurnitureUse.IsSeat(Box))
            {
                return;
            }

            PlayerCharacter Who = Context.Actor;
            MapInfo Map = Context.Area;
            Choices.Add(new InteractionChoice { Label = "Sit", Order = 20, Run = () => SitInteraction.QueueSit(Who, Box, Map) });
        }

        public static bool QueueSit(PlayerCharacter Character, FurnitureItem Furniture, MapInfo Map)
        {
            if (Character == null || Furniture == null)
            {
                return false;
            }

            if (Map == null)
            {
                Map = Character.SharedMapContex.CurrentMapInfo;
            }
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            CatalogItem Card = BuildCatalog.Find(Furniture.Interaction);
            int SeatCount;

            if (Card == null)
            {
                SeatCount = 1;
            }
            else
            {
                SeatCount = Card.Seats;
            }

            List<Vector3> ListSpots = FurnitureUse.SeatSpots(Furniture.Position, Furniture.Width, Furniture.Angle, SeatCount);
            Vector3? SeatPosition = null;
            foreach (Vector3 ActiveSpot in ListSpots)
            {
                bool SeatAvailable = FurnitureUse.Available(Furniture, Character, ActiveSpot);

                if (SeatAvailable)
                {
                    MapInfo SeatingArea = Map;
                    List<PlayerCharacter> ListOccupants = null;
                    if (SeatingArea != null)
                    {
                        ListOccupants = SeatingArea.People;
                    }

                    SeatAvailable = !FurnitureUse.Taken(ActiveSpot, ListOccupants, Character, FurnitureUse.Spacing(Map), Furniture);
                }

                if (SeatAvailable)
                {
                    SeatPosition = ActiveSpot;
                    break;
                }
            }

            if (!SeatPosition.HasValue)
            {
                Character.Logs.AddLog("Could not sit: every seat is occupied or reserved.");
                return false;
            }
            Vector3 Point = ChunkOrigin.PieceToChunk(Map, Furniture, SeatPosition.Value);
            SeatMotion.Target ChairTarget = new SeatMotion.Target(Furniture, Map, Point);
            if (!CharacterJourney.AppendTravelSteps(Character, Map, ChairTarget.Approach(), ListSteps, null, Furniture))
            {
                return false;
            }

            ListSteps.Add(new SitAction(Character).AtFurniture(Furniture, Map, Point));
            Character.Orders.GiveOrder("Sit", StanceSequence.Splice(Character.Movement.CurrentPose, ListSteps));
            return true;
        }
    }

    public class EatInteraction : LifeInteraction
    {
        public override string Name => "Eat";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            FurnitureItem Box;
            if (Context == null)
            {
                Box = null;
            }
            else
            {
                Box = Context.Target as FurnitureItem;
            }
            if (Context == null || Box == null || Context.Other != null)
            {
                return;
            }

            string Item = Box.Interaction;
            if (Item != "Fridge" && Item != "Kitchen Fridge")
            {
                return;
            }

            PlayerCharacter Who = Context.Actor;
            MapInfo Map = Context.Area;
            Choices.Add(new InteractionChoice { Label = "Eat", Order = 40, Run = () => EatInteraction.QueueEat(Who, Box, Map) });
        }

        public static void QueueEat(PlayerCharacter Character, FurnitureItem Furniture, MapInfo Map)
        {
            FurnitureUse.QueueUse(Character, Furniture, Map, "Eat", new EatMealAction(Character, null));
        }
    }

    public class CookInteraction : LifeInteraction
    {
        public override string Name => "Cook";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            FurnitureItem Box;
            if (Context == null)
            {
                Box = null;
            }
            else
            {
                Box = Context.Target as FurnitureItem;
            }
            if (Context == null || Box == null || Context.Other != null || Box.Interaction != "Counter")
            {
                return;
            }

            PlayerCharacter Who = Context.Actor;
            HouseholdState Home = Context.Home;
            Choices.Add(new InteractionChoice { Label = "Cook", Order = 41, Run = () => CookInteraction.CookMeal(Who, Home) });
        }

        public static void CookMeal(PlayerCharacter Character, HouseholdState Home)
        {
            if (Character == null || Home == null)
            {
                return;
            }

            PreparedMeal Meal = Kitchen.Cook(Character.Life.Cooking, Cookbook.Feast, Home.Pantry);
            if (Meal == null)
            {
                Meal = Kitchen.Cook(Character.Life.Cooking, Cookbook.Stew, Home.Pantry);
            }

            if (Meal == null)
            {
                Meal = Kitchen.FromNothing();
            }

            Kitchen.PlaceOnTable(Meal, Character.SimHour);
            Home.Meals.Add(Meal);
            Character.Life.AddRank(LifeSkill.Cooking);
        }
    }

    public class WorkInteraction : LifeInteraction
    {
        public override string Name => "Work";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            if (Context == null || Context.Other != null)
            {
                return;
            }

            PlayerCharacter Who = Context.Actor;
            HouseholdState Home = Context.Home;
            GatherNode Node = Context.Target as GatherNode;
            if (Node != null && Node.Skill == LifeSkill.Mining)
            {
                Choices.Add(new InteractionChoice { Label = "Mine", Order = 50, Run = () => DungeonOrders.WorkHere(Who, Node, Home) });
                return;
            }

            FurnitureItem Box = Context.Target as FurnitureItem;
            if (Box == null || !Works(Box.Interaction))
            {
                return;
            }

            Choices.Add(new InteractionChoice { Label = "Work", Order = 50, Run = () => DungeonOrders.WorkHere(Who, Box, Home) });
        }

        static bool Works(string Item)
        {
            return Item == "Garden Plot" || Item == "Fishing Spot" || Item == "Forge" || Item == "Alchemy Bench";
        }
    }

    public class PracticeInteraction : LifeInteraction
    {
        public override string Name => "Practice";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            FurnitureItem Box;
            if (Context == null)
            {
                Box = null;
            }
            else
            {
                Box = Context.Target as FurnitureItem;
            }
            if (Context == null || Box == null || Context.Other != null || Box.Interaction != PracticeEncounter.Interaction)
            {
                return;
            }

            PlayerCharacter Who = Context.Actor;
            MapInfo Map = Context.Area;
            PlaySession Session = Context.Session;
            Choices.Add(new InteractionChoice { Label = "Practice", Order = 60, Run = () => PracticeInteraction.QueuePractice(Who, Box, Map, Session) });
        }

        public static bool QueuePractice(PlayerCharacter Character, FurnitureItem Furniture, MapInfo Map, PlaySession Session)
        {
            if (Character == null || Furniture == null || Session == null || Session.Practice != null)
            {
                return false;
            }

            if (Map == null)
            {
                Map = Character.SharedMapContex.CurrentMapInfo;
            }
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!CharacterJourney.AppendTravelSteps(Character, Map, ChunkOrigin.PieceToChunk(Map, Furniture, Furniture.Beside()), ListSteps, FurnitureUse.GetFurnitureNavigationCuts(Furniture, Map)))
            {
                return false;
            }

            ListSteps.Add(new BeginPracticeStep(Character, Session, Furniture).AtFurniture(Furniture, Map, ChunkOrigin.PieceToChunk(Map, Furniture, Furniture.Beside())));
            Character.Orders.GiveOrder("Practice", ListSteps);
            return true;
        }

        public static bool QueuePracticeStride(PlayerCharacter Character, Vector3 Spot, MapInfo Map, FurnitureItem Dummy)
        {
            if (Character == null || Map == null)
            {
                return false;
            }

            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!CharacterJourney.AppendTravelSteps(Character, Map, Spot, ListSteps, FurnitureUse.GetFurnitureNavigationCuts(Dummy, Map)))
            {
                return false;
            }

            if (!PracticeMath.StrideFits(PracticeMath.PathLength(ListSteps), PracticeMath.StrideUnits(Character)))
            {
                return false;
            }

            Character.Orders.GiveOrder("Stride", ListSteps);
            return true;
        }
    }

    public class DungeonGateInteraction : LifeInteraction
    {
        public override string Name => "DungeonGate";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            FurnitureItem Box;
            if (Context == null)
            {
                Box = null;
            }
            else
            {
                Box = Context.Target as FurnitureItem;
            }
            if (Context == null || Box == null || Context.Other != null || Box.Interaction != "Dungeon Gate" || Context.EnterDungeon == null)
            {
                return;
            }

            InteractionContext Entry = Context.Copy();
            Choices.Add(new InteractionChoice { Label = "Enter", Order = 70, Run = () => DungeonGateInteraction.QueueGateEntry(Entry, Box) });
        }

        public static bool QueueGateEntry(InteractionContext Context, FurnitureItem Gate)
        {
            PlayerCharacter Character = Context.Actor;
            MapInfo Area = Context.Area;
            Vector3 Spot = GetGateApproach(Area, Gate);
            MapInfo Here;

            if (Character.SharedMapContex != null)
            {
                Here = Character.SharedMapContex.CurrentMapInfo;
            }
            else
            {
                Here = null;
            }
            bool AtGate = Here != null && Vector3.DistanceSquared(Character.Position, ChunkOrigin.Rebase(Spot, Area, Here)) <= 16f;
            List<AutomatedAction> ListSteps;
            if (AtGate)
            {
                ListSteps = new List<AutomatedAction>();
            }
            else
            {
                ListSteps = CharacterJourney.GetWalkSteps(Character, Spot, Area);
            }
            if (!AtGate && ListSteps.Count == 0)
            {
                Context.Session.PracticeNote = "Cannot reach dungeon gate.";
                Character.Logs.AddLog(Context.Session.PracticeNote);
                return false;
            }
            Context.Session.PracticeNote = "Walking to dungeon gate.";
            ListSteps.Add(new EnterDungeonGateStep(Character, Context.Copy(), Gate, Spot));
            Character.Orders.GiveOrder("Enter Dungeon", ListSteps);
            return true;
        }

        internal static Vector3 GetGateApproach(MapInfo Area, FurnitureItem Gate)
        {
            return ChunkOrigin.PieceToChunk(Area, Gate, Gate.Beside());
        }
    }

    sealed class EnterDungeonGateStep : LifeSimStep
    {
        readonly InteractionContext Context;
        readonly FurnitureItem Gate;
        readonly Vector3 Approach;
        bool Finished;

        public EnterDungeonGateStep(PlayerCharacter Owner, InteractionContext Context, FurnitureItem Gate, Vector3 Approach)
            : base("Enter Dungeon", Owner, 0d)
        {
            this.Context = Context;
            this.Gate = Gate;
            this.Approach = Approach;
        }

        public override bool Update(GameTime Time)
        {
            if (Finished)
            {
                return false;
            }
            Finished = true;
            MapInfo Area = Context.Area;
            MapInfo Here;

            if (Owner.SharedMapContex != null)
            {
                Here = Owner.SharedMapContex.CurrentMapInfo;
            }
            else
            {
                Here = null;
            }
            Vector3 Current = DungeonGateInteraction.GetGateApproach(Area, Gate);
            bool CannotUseDungeonGate = Here == null || Owner.Combat.Incapacitated || Gate.Interaction != "Dungeon Gate";

            if (!CannotUseDungeonGate)
            {
                Structure Structure2 = Gate.Structure;
                List<FurnitureItem> ListFurniture2 = null;
                if (Structure2 != null)
                {
                    ListFurniture2 = Structure2.Furniture;
                }
            
                List<FurnitureItem> ListFurniture3 = ListFurniture2;
                List<FurnitureItem> ListFurnitureOrDefault;
                if (ListFurniture3 != null)
                {
                    ListFurnitureOrDefault = ListFurniture3;
                }
                else
                {
                    ListFurnitureOrDefault = Area.LooseFurniture;
                }
            
                CannotUseDungeonGate = !(ListFurnitureOrDefault).Contains(Gate);
            }

            if (CannotUseDungeonGate || Vector3.DistanceSquared(Current, Approach) > 0.01f || Vector3.DistanceSquared(Owner.Position, ChunkOrigin.Rebase(Current, Area, Here)) > 16f)
            {
                Context.Session.PracticeNote = "Cannot enter: character did not reach the dungeon gate.";
                Owner.Logs.AddLog(Context.Session.PracticeNote);
                return false;
            }
            Context.EnterDungeon();
            return false;
        }

        protected override AutomatedAction Copy()
        {
            return new EnterDungeonGateStep(Owner, Context.Copy(), Gate, Approach);
        }

        public override void OnCancel()
        {
            Finished = true;
            base.OnCancel();
        }
    }
}
