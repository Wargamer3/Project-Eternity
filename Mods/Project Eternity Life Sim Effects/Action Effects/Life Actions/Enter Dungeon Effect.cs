using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Entering the dungeon through the gate the activation context targets.
    /// </summary>
    public class EnterDungeonEffect : LifeFurnitureEffect
    {
        public const string EnterDungeonEffectName = "Enter Dungeon";
        public const string DungeonGateName = "Dungeon Gate";
        public const float GateReachSquared = 16f;

        private const string EnterDungeonGoalName = "Enter Dungeon";

        public EnterDungeonEffect()
            : base(EnterDungeonEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EnterDungeonEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlaySession Session = Params.ActivationContext.Session;

            return IsTargetingFurniture() && Params.ActivationContext.TargetObject.Tag == DungeonGateName && Session != null && Session.Home != null;
        }

        // A character already standing at the gate enters without walking.
        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            PlayerCharacter User = ActivationContext.User;
            PlaySession Session = ActivationContext.Session;
            MapInfo GateArea = ActivationContext.TargetObject.Chunk;
            Vector3 GateApproach = ActivationContext.TargetUsePosition;
            Vector3 GateApproachInUserArea = ChunkOrigin.Rebase(GateApproach, GateArea, User.SharedMapContex.CurrentMapInfo);
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            bool IsAtGate = Vector3.DistanceSquared(User.Position, GateApproachInUserArea) <= GateReachSquared;

            if (!IsAtGate && !CharacterJourney.AppendTravelSteps(User, GateArea, GateApproach, ListStep))
            {
                Session.PracticeNote = "Cannot reach dungeon gate.";
                User.Logs.AddLog(Session.PracticeNote);
                return;
            }

            Session.PracticeNote = "Walking to dungeon gate.";
            ActivationContext.ListPlannedStep = ListStep;
            foreach (ActionEffect ActiveEffect in ActionToExecute.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            User.Orders.GiveOrder(EnterDungeonGoalName, ListStep);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetGate = ActivationContext.TargetObject;
            EnterDungeonGateStep EnterStep = new EnterDungeonGateStep(ActivationContext.User, ActivationContext.Session, TargetGate.Chunk, TargetGate.Furniture, ActivationContext.TargetUsePosition);

            ActivationContext.ListPlannedStep.Add(EnterStep);
        }
    }

    public class EnterDungeonGateStep : LifeSimStep
    {
        private const string StepName = "Enter Dungeon";

        private readonly PlaySession Session;
        private readonly MapInfo GateArea;
        private readonly FurnitureItem Gate;
        private readonly Vector3 GateApproach;
        private bool Entered;

        public EnterDungeonGateStep(PlayerCharacter Owner, PlaySession Session, MapInfo GateArea, FurnitureItem Gate, Vector3 GateApproach)
            : base(StepName, Owner, 0d)
        {
            this.Session = Session;
            this.GateArea = GateArea;
            this.Gate = Gate;
            this.GateApproach = GateApproach;
        }

        public override bool Update(GameTime Time)
        {
            if (Entered)
            {
                return false;
            }

            Entered = true;
            Vector3 CurrentGateApproach = ChunkOrigin.PieceToChunk(GateArea, Gate, Gate.Beside());
            Vector3 CurrentGateApproachInOwnerArea = ChunkOrigin.Rebase(CurrentGateApproach, GateArea, Owner.SharedMapContex.CurrentMapInfo);
            bool IsGateStillThere = Gate.Interaction == EnterDungeonEffect.DungeonGateName && FurnitureUse.GetRoomFurniture(GateArea, Gate).Contains(Gate);
            bool IsGateWhereItWas = Vector3.DistanceSquared(CurrentGateApproach, GateApproach) <= 0.01f;
            bool IsOwnerAtGate = Vector3.DistanceSquared(Owner.Position, CurrentGateApproachInOwnerArea) <= EnterDungeonEffect.GateReachSquared;

            if (Owner.Combat.Incapacitated || !IsGateStillThere || !IsGateWhereItWas || !IsOwnerAtGate)
            {
                Session.PracticeNote = "Cannot enter: character did not reach the dungeon gate.";
                Owner.Logs.AddLog(Session.PracticeNote);
                return false;
            }

            DungeonOrders.Enter(Session.Home, Session, Owner, GateArea, Gate);
            return false;
        }

        protected override AutomatedAction Copy()
        {
            return new EnterDungeonGateStep(Owner, Session, GateArea, Gate, GateApproach);
        }

        public override void OnCancel()
        {
            Entered = true;
            base.OnCancel();
        }
    }
}
