using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DungeonPay
    {
        public static void Claim(HouseholdState Home, DungeonSpawn Foe)
        {
            if (Home == null || Foe == null || Foe.Paid || Foe.Kind != DungeonPersonKind.Monster)
            {
                return;
            }

            bool Dead = Foe.HP <= 0 || (Foe.Body != null && Foe.Body.CurrentHP <= 0);
            if (!Dead)
            {
                return;
            }

            Foe.Paid = true;
            int Purse;
            if (Foe.Purse > 0)
            {
                Purse = Foe.Purse;
            }
            else
            {
                Purse = 8;
            }
            Home.Funds += Purse;
            if (!string.IsNullOrEmpty(Foe.Drop))
            {
                Work.Add(Home.Pouch, Foe.Drop, 1);
            }
        }

        public static void Sweep(DungeonRun Run, HouseholdState Home)
        {
            if (Run == null || Home == null)
            {
                return;
            }

            foreach (KeyValuePair<int, DungeonFloor> DungeonFloorEntry in Run.Floors)
            {
                DungeonFloor Floor = DungeonFloorEntry.Value;
                if (Floor == null)
                {
                    continue;
                }

                for (int S = 0; S < Floor.Spawns.Count; S++)
                {
                    Claim(Home, Floor.Spawns[S]);
                }
            }
        }

        public static void CashOut(HouseholdState Home)
        {
            if (Home == null)
            {
                return;
            }

            foreach (KeyValuePair<string, int> PouchStack in new List<KeyValuePair<string, int>>(Home.Pouch))
            {
                Work.Add(Home.Pantry, PouchStack.Key, PouchStack.Value);
            }

            Home.Pouch.Clear();
            Requests.Deliver(Home);
        }
    }

    public static class WorkJob
    {
        public static List<AutomatedAction> StepsFor(PlayerCharacter Who, HouseholdState Home, LifeSkill Skill, double Now)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Who == null || Home == null)
            {
                return ListSteps;
            }

            if (Skill == LifeSkill.Mining)
            {
                GatherNode Node = Gather.ReadyNode(Home, Who.Life, Now);
                if (Node == null)
                {
                    if (Gather.Offers(Home, Who.Life))
                    {
                        ListSteps.Add(new WaitAction(Who, 2));
                    }

                    return ListSteps;
                }

                if (!Travel(Who, Node, ListSteps))
                {
                    return new List<AutomatedAction>();
                }

                ListSteps.Add(new MineStep(Who, Node, Home));
                return ListSteps;
            }

            GatherNode Field = Gather.Prop(Home, Skill);
            if (Field != null && (Skill == LifeSkill.Hunting || Skill == LifeSkill.Foraging))
            {
                if (!Travel(Who, Field, ListSteps))
                {
                    return new List<AutomatedAction>();
                }

                ListSteps.Add(new MineStep(Who, Field, Home));
                return ListSteps;
            }

            string Prop;
            if (Skill == LifeSkill.Cooking)
            {
                Prop = "Counter";
            }
            else
            {
                Prop = Trades.Station(Skill);
            }
            Vector3 Target;
            FurnitureItem Box = Find(Who, Prop, out Target);
            if (Box == null)
            {
                return ListSteps;
            }

            MapInfo Here;
            if (Who.SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = Who.SharedMapContex.CurrentMapInfo;
            }
            ListSteps.AddRange(LifePlan.GoTo(Who, Here, Target));
            ListSteps.Add(new StationStep(Who, Home, Skill));
            return ListSteps;
        }

        static bool Travel(PlayerCharacter Who, GatherNode Node, List<AutomatedAction> Steps)
        {
            if (Node.Chunk == null)
            {
                return true;
            }

            MapInfo Here;
            if (Who.SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = Who.SharedMapContex.CurrentMapInfo;
            }
            bool Elsewhere = Here != null && Node.Chunk != Here;
            List<AutomatedAction> ListWalk = LifePlan.GoTo(Who, Node.Chunk, Node.Place);
            if (Elsewhere && ListWalk.Count == 0)
            {
                return false;
            }

            Steps.AddRange(ListWalk);
            return true;
        }

        static FurnitureItem Find(PlayerCharacter Who, string Interaction, out Vector3 Target)
        {
            Target = Vector3.Zero;
            if (Who == null || Who.SharedMapContex == null || string.IsNullOrEmpty(Interaction))
            {
                return null;
            }

            MapInfo Here = Who.SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return null;
            }

            MapInfo.PieceSelection Selection = Here.SelectPieces(Who.Position);
            for (int F = 0; F < Selection.Furniture.Count; F++)
            {
                FurnitureItem Box = Selection.Furniture[F];
                if (Box != null && Box.Interaction == Interaction)
                {
                    Target = Selection.ToChunk(Box.Beside());
                    return Box;
                }
            }

            return null;
        }
    }

    public class MineStep : LifeSimStep
    {
        readonly GatherNode Node;
        readonly HouseholdState Home;

        public MineStep(PlayerCharacter Owner, GatherNode Node, HouseholdState Home)
            : base("Mine", Owner, 0.5)
        {
            this.Node = Node;
            this.Home = Home;
        }

        protected override void OnFinished()
        {
            Gather.Take(Owner.Life, Node, Home, Owner.SimHour);
            string Id;
            if (!string.IsNullOrEmpty(Owner.PartyId))
            {
                Id = Owner.PartyId;
            }
            else
            {
                Id = Owner.Name;
            }
            LifeSkill Trade = LifeSkill.None;
            PartyMember Member = Trades.Match(Home, Owner);
            if (Member != null)
            {
                Trade = Member.Trade;
            }

            SkillBook.Store(Home, Id, Owner.Life, Trade);
            Requests.Consider(Home, Owner.Life, Owner.Name);
        }

        protected override AutomatedAction Copy()
        {
            return new MineStep(Owner, Node, Home);
        }
    }

    // Leaving to hunt or forage away from the household when no field is there to walk to.
    public class AwayWorkStep : LifeSimStep
    {
        private readonly HouseholdState Home;
        private readonly LifeSkill Skill;

        public AwayWorkStep(PlayerCharacter Owner, HouseholdState Home, LifeSkill Skill)
            : base(Skill.ToString(), Owner, 0.5)
        {
            this.Home = Home;
            this.Skill = Skill;
        }

        protected override void OnFinished()
        {
            if (Owner.CityId >= 0)
            {
                TownBook.DepositAway(Owner.Life, Skill, TownLife.Pile(Owner, Home.Pantry));
            }
            else
            {
                DungeonOrders.SendAway(Owner, Skill, Home, Owner.SimHour);
            }
        }

        protected override AutomatedAction Copy()
        {
            return new AwayWorkStep(Owner, Home, Skill);
        }
    }

    public class StationStep : LifeSimStep
    {
        readonly HouseholdState Home;
        readonly LifeSkill Skill;

        public StationStep(PlayerCharacter Owner, HouseholdState Home, LifeSkill Skill)
            : base(Skill.ToString(), Owner, 0.5)
        {
            this.Home = Home;
            this.Skill = Skill;
        }

        protected override void OnFinished()
        {
            if (Home == null || Owner == null)
            {
                return;
            }

            Dictionary<string, int> DicPile = TownLife.Pile(Owner, Home.Pantry);
            if (Skill == LifeSkill.Gardening || Skill == LifeSkill.Fishing)
            {
                Work.Tend(Owner.Life, Skill, DicPile);
            }
            else if (Skill == LifeSkill.Cooking)
            {
                PreparedMeal Meal = Kitchen.Cook(Owner.Life.Cooking, Cookbook.Stew, DicPile);
                if (Meal == null)
                {
                    Meal = Kitchen.FromNothing();
                }

                Kitchen.PlaceOnTable(Meal, Owner.SimHour);
                Home.Meals.Add(Meal);
                Owner.Life.AddRank(LifeSkill.Cooking);
            }
            else if (Skill == LifeSkill.Blacksmithing)
            {
                Recipe Next = Cookbook.BestSmith(Owner.Life, DicPile);
                Recipe Next2 = Next;

                Recipe NextOrDefault;

                if (Next2 != null)
                {
                    NextOrDefault = Next2;
                }
                else
                {
                    NextOrDefault = Cookbook.Blade;
                }

                Work.Craft(Owner.Life, NextOrDefault, DicPile, Home.Reserved);
            }
            else if (Skill == LifeSkill.Alchemy)
            {
                Work.Craft(Owner.Life, Cookbook.Tonic, DicPile, Home.Reserved);
            }

            string Id;
            if (!string.IsNullOrEmpty(Owner.PartyId))
            {
                Id = Owner.PartyId;
            }
            else
            {
                Id = Owner.Name;
            }
            PartyMember Member = Trades.Match(Home, Owner);
            LifeSkill SelectedTrade;

            if (Member == null)
            {
                SelectedTrade = LifeSkill.None;
            }
            else
            {
                SelectedTrade = Member.Trade;
            }

            SkillBook.Store(Home, Id, Owner.Life, SelectedTrade);
            Requests.Consider(Home, Owner.Life, Owner.Name);
        }

        protected override AutomatedAction Copy()
        {
            return new StationStep(Owner, Home, Skill);
        }
    }
}
