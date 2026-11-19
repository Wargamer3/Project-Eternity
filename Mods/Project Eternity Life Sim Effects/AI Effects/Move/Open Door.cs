using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class GoThroughDoorBehavior : LifeSimBehavior
    {
        public const string GoThroughDoorGoal = "GoThroughDoor";
        private const string GoThroughDoorBehaviorName = "Go Through Door";

        [Category("Targeting"), Description("Specific door name; leave empty to use the AI's current Door objective.")]
        public string TargetName { get; set; }

        [Category("Targeting"), Description("How this action approaches the door.")]
        public DoorOpenManner Manner { get; set; } = DoorOpenManner.Normally;

        public GoThroughDoorBehavior()
            : base(GoThroughDoorGoal, GoThroughDoorBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            GoThroughDoorBehavior Clone = new GoThroughDoorBehavior();
            CopyTo(Clone);
            Clone.TargetName = TargetName;
            Clone.Manner = Manner;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(TargetName ?? string.Empty);
            BW.Write((int)Manner);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            TargetName = BR.ReadString();
            int MannerValue = BR.ReadInt32();
            if (!Enum.IsDefined(typeof(DoorOpenManner), MannerValue))
            {
                throw new InvalidDataException("Invalid door opening manner: " + MannerValue);
            }

            Manner = (DoorOpenManner)MannerValue;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            throw new NotImplementedException();
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            return LifePlan.UseDoor(Params.Owner, DoorName(), "Open Door", Manner);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = LifePlan.CanOpen(Params.Owner, DoorName()) ? 1 : 0;
        }

        string DoorName()
        {
            if (!string.IsNullOrEmpty(TargetName))
            {
                return TargetName;
            }

            object Stored = Params.Owner.GetObjective("Door");
            return Stored as string;
        }
    }

    public class BreakThroughDoorBehavior : LifeSimBehavior
    {
        private const string BreakThroughDoorBehaviorName = "Break Through Door";

        [Category("Targeting"), Description("Specific door name; leave empty to use the AI's current Door objective.")]
        public string TargetName { get; set; }

        public BreakThroughDoorBehavior()
            : base(MovementBehavior.MoveGoal, BreakThroughDoorBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            BreakThroughDoorBehavior Clone = new BreakThroughDoorBehavior();
            CopyTo(Clone);
            Clone.TargetName = TargetName;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(TargetName ?? string.Empty);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            TargetName = BR.ReadString();
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            throw new NotImplementedException();
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            return LifePlan.UseDoor(Params.Owner, DoorName(), "Break Door");
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = LifePlan.CanBreak(Params.Owner, DoorName()) ? 1 : 0;
        }

        string DoorName()
        {
            if (!string.IsNullOrEmpty(TargetName))
            {
                return TargetName;
            }

            object Stored = Params.Owner.GetObjective("Door");
            return Stored as string;
        }
    }

    public class LockDoorBehavior : LifeSimBehavior
    {
        private const string LockDoorBehaviorName = "Lock Door";

        [Category("Targeting"), Description("Specific door name; leave empty to use the AI's current Door objective.")]
        public string TargetName { get; set; }

        public LockDoorBehavior()
            : base(MovementBehavior.MoveGoal, LockDoorBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            LockDoorBehavior Clone = new LockDoorBehavior();
            CopyTo(Clone);
            Clone.TargetName = TargetName;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(TargetName ?? string.Empty);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            TargetName = BR.ReadString();
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            throw new NotImplementedException();
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            return LifePlan.UseDoor(Params.Owner, DoorName(), "Lock Door");
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = LifePlan.CanLock(Params.Owner, DoorName()) ? 1 : 0;
        }

        string DoorName()
        {
            if (!string.IsNullOrEmpty(TargetName))
            {
                return TargetName;
            }

            object Stored = Params.Owner.GetObjective("Door");
            return Stored as string;
        }
    }

    public class UnlockDoorBehavior : LifeSimBehavior
    {
        private const string UnlockDoorBehaviorName = "Unlock Door";

        [Category("Targeting"), Description("Specific door name; leave empty to use the AI's current Door objective.")]
        public string TargetName { get; set; }

        public UnlockDoorBehavior()
            : base(MovementBehavior.MoveGoal, UnlockDoorBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            UnlockDoorBehavior Clone = new UnlockDoorBehavior();
            CopyTo(Clone);
            Clone.TargetName = TargetName;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(TargetName ?? string.Empty);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            TargetName = BR.ReadString();
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            throw new NotImplementedException();
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            return LifePlan.UseDoor(Params.Owner, DoorName(), "Unlock Door");
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = LifePlan.CanUnlock(Params.Owner, DoorName()) ? 1 : 0;
        }

        string DoorName()
        {
            if (!string.IsNullOrEmpty(TargetName))
            {
                return TargetName;
            }

            object Stored = Params.Owner.GetObjective("Door");
            return Stored as string;
        }
    }
}
