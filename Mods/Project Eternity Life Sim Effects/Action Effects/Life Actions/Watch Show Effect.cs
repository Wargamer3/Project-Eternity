using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Watching the open screen the activation context targets.
    /// </summary>
    public class WatchShowEffect : LifeFurnitureEffect
    {
        public const string WatchShowEffectName = "Watch Show";

        private const string WatchGoalName = "Watch";

        public WatchShowEffect()
            : base(WatchShowEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new WatchShowEffect();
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

            FurnitureItem TargetScreen = Params.ActivationContext.TargetObject.Furniture;

            return FurnitureUse.IsScreen(TargetScreen) && TargetScreen.Open;
        }

        // The player's order watches from where the viewer already is when the screen is in view, or from the first reachable viewing spot, a seat included.
        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            PlayerCharacter Viewer = ActivationContext.User;
            FurnitureItem Screen = ActivationContext.TargetObject.Furniture;
            MapInfo ScreenArea = ActivationContext.TargetObject.Chunk;
            float Tile = FurnitureUse.Spacing(ScreenArea);
            IList<FurnitureItem> ListRoomFurniture = FurnitureUse.GetRoomFurniture(ScreenArea, Screen);
            Vector3 ViewerPositionAtScreen = ChunkOrigin.ChunkToPiece(Viewer, Screen, Viewer.Position);

            if (FurnitureUse.CanWatchFrom(Screen, ViewerPositionAtScreen, Viewer.Movement.CurrentPose, Tile))
            {
                Vector3 ViewerPositionInScreenArea = ChunkOrigin.Rebase(Viewer.Position, Viewer.SharedMapContex.CurrentMapInfo, ScreenArea);
                LifeSimStep WatchFromHereStep = new WatchShowAction(Viewer, true).AtFurniture(Screen, ScreenArea, ViewerPositionInScreenArea);
                List<AutomatedAction> ListWatchFromHereStep = new List<AutomatedAction>();

                ListWatchFromHereStep.Add(FurnitureUse.AtCurrentSeat(WatchFromHereStep, Viewer, ListRoomFurniture));
                Viewer.Orders.GiveOrder(WatchGoalName, StanceSequence.Splice(Viewer.Movement.CurrentPose, ListWatchFromHereStep));
                return;
            }

            foreach (UseSpot ViewingSpot in FurnitureUse.Choices(Screen, ListRoomFurniture, ScreenArea.People, Viewer, Tile))
            {
                List<AutomatedAction> ListStep = new List<AutomatedAction>();
                Vector3 ViewingPosition;
                Vector3 ApproachPosition;

                if (ViewingSpot.Seat == null)
                {
                    ViewingPosition = ChunkOrigin.PieceToChunk(ScreenArea, Screen, ViewingSpot.Point);
                    ApproachPosition = ViewingPosition;
                }
                else
                {
                    FurnitureItem ViewingSeat = ViewingSpot.Seat;

                    ViewingPosition = ChunkOrigin.PieceToChunk(ScreenArea, ViewingSeat, ViewingSpot.Point);
                    ApproachPosition = SeatMotion.Approach(ViewingSeat.Interaction, ViewingPosition, ViewingSeat.Angle, ViewingSeat.Length, ViewingSeat.Width, ScreenArea);
                }

                if (!CharacterJourney.AppendTravelSteps(Viewer, ScreenArea, ApproachPosition, ListStep, null, ViewingSpot.Seat))
                {
                    continue;
                }

                LifeSimStep WatchStep = new WatchShowAction(Viewer, ViewingSpot.Sitting).AtFurniture(Screen, ScreenArea, ViewingPosition);
                if (ViewingSpot.Seat != null)
                {
                    WatchStep.AtSeat(ViewingSpot.Seat, ViewingSpot.Point);
                }

                ListStep.Add(WatchStep);
                Viewer.Orders.GiveOrder(WatchGoalName, StanceSequence.Splice(Viewer.Movement.CurrentPose, ListStep));
                return;
            }

            Viewer.Logs.AddLog("Could not watch: no reachable viewing spot is available.");
        }

        // Watches standing at the use position.
        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            WatchShowAction WatchStep = new WatchShowAction(ActivationContext.User, false);

            WatchStep.AtFurniture(ActivationContext.TargetObject, ActivationContext.TargetUsePosition);
            ActivationContext.ListPlannedStep.Add(WatchStep);
        }
    }
}
