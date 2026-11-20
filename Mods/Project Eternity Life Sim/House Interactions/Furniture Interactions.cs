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
            Choices.Add(new InteractionChoice { Label = "Wash", Order = 30, Run = () => LifeOrder.Wash(Who, Fixture, Map) });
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
                Run = () => LifeOrder.Toilet(Context.Actor, Fixture, Context.Area),
            });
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
            if (Context == null || Box == null || Context.Other != null || !LifeOrder.IsSeat(Box))
            {
                return;
            }

            PlayerCharacter Who = Context.Actor;
            MapInfo Map = Context.Area;
            Choices.Add(new InteractionChoice { Label = "Sit", Order = 20, Run = () => LifeOrder.Sit(Who, Box, Map) });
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
            Choices.Add(new InteractionChoice { Label = "Eat", Order = 40, Run = () => LifeOrder.Fridge(Who, Box, Map) });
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
            Choices.Add(new InteractionChoice { Label = "Cook", Order = 41, Run = () => LifeOrder.Cook(Who, Home) });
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
            Choices.Add(new InteractionChoice { Label = "Practice", Order = 60, Run = () => LifeOrder.Practice(Who, Box, Map, Session) });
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
            Choices.Add(new InteractionChoice { Label = "Enter", Order = 70, Run = () => LifeOrder.EnterGate(Entry, Box) });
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
            Vector3 Current = LifeOrder.GateApproach(Area, Gate);
            bool CannotUseDungeonGate = Here == null || Owner.Incapacitated || Gate.Interaction != "Dungeon Gate";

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
