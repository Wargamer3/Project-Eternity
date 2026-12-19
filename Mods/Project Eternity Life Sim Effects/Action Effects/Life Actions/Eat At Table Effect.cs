using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Eating the carried food at the table the activation context targets, from the seat the diner already sits on.
    /// </summary>
    public class EatAtTableEffect : LifeFurnitureEffect
    {
        public const string EatAtTableEffectName = "Eat At Table";

        private const string EatAtTableGoalName = "Eat at table";

        public EatAtTableEffect()
            : base(EatAtTableEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EatAtTableEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            if (!IsTargetingFurniture())
            {
                return false;
            }

            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetTable = ActivationContext.TargetObject;
            if (TargetTable.Tag != "Small Round Table" && TargetTable.Tag != "Small Round Table 2")
            {
                return false;
            }

            return IsSeatedWithinReachOfTable(ActivationContext.User, TargetTable.Furniture, TargetTable.Chunk) && ActivationContext.User.Inventory.FindCarriedFood(out string FoodName);
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            if (!CanActivate(ActionToExecute))
            {
                return;
            }

            EffectActivationContext ActivationContext = Params.ActivationContext;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();

            ActivationContext.ListPlannedStep = ListStep;
            foreach (ActionEffect ActiveEffect in ActionToExecute.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            ActivationContext.User.Orders.GiveOrder(EatAtTableGoalName, ListStep);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            PlayerCharacter Diner = ActivationContext.User;
            SeatMotion.Target Seat = Diner.Movement.Seating.Chair;
            MapInfo DinerArea = Diner.SharedMapContex.CurrentMapInfo;
            Vector3 SeatedPosition = ChunkOrigin.Rebase(Seat.Point, Seat.Map, DinerArea);
            Vector3 SeatSpot = Seat.Furniture.Position + Seat.Point - ChunkOrigin.PieceToChunk(Seat.Map, Seat.Furniture, Seat.Furniture.Position);

            Diner.Inventory.FindCarriedFood(out string FoodName);
            LifeSimStep MealStep = new EatMealAction(Diner, FoodName, Pose.Sit).AtFurniture(ActivationContext.TargetObject.Furniture, DinerArea, SeatedPosition).AtSeat(Seat.Furniture, SeatSpot);
            ActivationContext.ListPlannedStep.Add(MealStep);
        }

        // A place setting must fit in front of the seated diner and above their lap.
        private static bool IsSeatedWithinReachOfTable(PlayerCharacter Diner, FurnitureItem Table, MapInfo Map)
        {
            if (Map == null || Diner.Movement.CurrentPose != Pose.Sit || Diner.Movement.Seating.Transition)
            {
                return false;
            }

            SeatMotion.Target Seat = Diner.Movement.Seating.Chair;
            if (Seat == null || !Seat.Present() || !LifeKnowledge.FurniturePresent(Map, Table) || Table.Width <= 0f || Table.Length <= 0f)
            {
                return false;
            }

            Vector3 Hip = ChunkOrigin.Rebase(Seat.Point, Seat.Map, Map);
            CatalogItem ChairCatalogItem = BuildCatalog.Find(Seat.Furniture.Interaction);
            if (ChairCatalogItem == null)
            {
                return false;
            }

            float SeatHeight = Hip.Z + Seat.Furniture.Height * ChairCatalogItem.SeatSurface;
            BoxVolume Top = Table.Body;
            Top.Position = ChunkOrigin.PieceToChunk(Map, Table, Table.Position);
            float Rise = Top.Position.Z + Top.Height - SeatHeight;
            float Reach = .42f * PracticeMath.UnitsPerMeter;
            float Angle = Seat.Furniture.Angle;
            Top.MapToLocal(Hip.X - MathF.Sin(Angle) * Reach, Hip.Y + MathF.Cos(Angle) * Reach, out float Along, out float Across);
            float X = 2f * Along / Top.Width;
            float Y = 2f * Across / Top.Length;

            return X * X + Y * Y <= 1f && Rise > 0f && Rise <= Reach;
        }
    }
}
