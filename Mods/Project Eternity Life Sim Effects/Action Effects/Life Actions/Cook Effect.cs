using System;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Cooking a meal for the household at the counter or cooking station the activation context targets.
    /// </summary>
    public class CookEffect : LifeFurnitureEffect
    {
        public const string CookEffectName = "Cook";

        private const string CookGoalName = "Cook";
        private const string CounterName = "Counter";

        public CookEffect()
            : base(CookEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new CookEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            if (!IsTargetingFurniture() || ActivationContext.Session == null || ActivationContext.Session.Home == null)
            {
                return false;
            }

            if (ActivationContext.TargetObject.Tag == CounterName)
            {
                return true;
            }

            CatalogItem StationCatalogItem = BuildCatalog.Find(ActivationContext.TargetObject.Tag);

            return StationCatalogItem != null && StationCatalogItem.CookingStation;
        }

        // A plain counter cooks at once from where the cook stands. A cooking station is walked to first.
        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            if (ActivationContext.TargetObject.Tag == CounterName)
            {
                CookHouseholdMeal(ActivationContext.User, ActivationContext.Session.Home);
                return;
            }

            GiveFurnitureUseOrder(ActionToExecute, CookGoalName);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            CookStoveAction CookStep = new CookStoveAction(ActivationContext.User, ActivationContext.Session.Home);

            CookStep.AtFurniture(ActivationContext.TargetObject, ActivationContext.TargetUsePosition);
            ActivationContext.ListPlannedStep.Add(CookStep);
        }

        // Cooks the best meal the pantry allows and puts it on the household's table.
        public static void CookHouseholdMeal(PlayerCharacter Cook, HouseholdState Home)
        {
            PreparedMeal Meal = Kitchen.Cook(Cook.Life.Cooking, Cookbook.Feast, Home.Pantry);
            if (Meal == null)
            {
                Meal = Kitchen.Cook(Cook.Life.Cooking, Cookbook.Stew, Home.Pantry);
            }

            if (Meal == null)
            {
                Meal = Kitchen.FromNothing();
            }

            Kitchen.PlaceOnTable(Meal, Cook.SimHour);
            Home.Meals.Add(Meal);
            Cook.Life.AddRank(LifeSkill.Cooking);
            Cook.Logs.AddLog("Cooked " + Meal.Name + ".");
        }
    }

    public class CookStoveAction : LifeSimStep
    {
        private const string StepName = "Cook";
        private const double CookSeconds = 4;

        private readonly HouseholdState Home;
        private bool AtStove;

        public CookStoveAction(PlayerCharacter Owner, HouseholdState Home)
            : base(StepName, Owner, CookSeconds)
        {
            this.Home = Home;
        }

        protected override bool AdvanceUse(GameTime Time)
        {
            AtStove = GroundController.IsAtGroundDestination(Owner.Position, FurnitureUsePosition, NavMeshLimits.AgentRadius);
            if (!AtStove)
            {
                return false;
            }

            Vector3 StovePosition = ChunkOrigin.PieceToChunk(FurnitureTargetChunk, FurnitureTarget, FurnitureTarget.Position);
            Vector3 Facing = StovePosition - Owner.Position;
            Owner.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(Facing.X, Facing.Y));
            return base.AdvanceUse(Time);
        }

        protected override void OnFinished()
        {
            if (AtStove)
            {
                CookEffect.CookHouseholdMeal(Owner, Home);
            }
        }

        protected override AutomatedAction Copy()
        {
            return new CookStoveAction(Owner, Home);
        }
    }
}
