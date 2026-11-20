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
        private string _TargetName;
        private DoorOpenManner _Manner = DoorOpenManner.Normally;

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
            string TargetName2 = TargetName;

            string TargetNameOrDefault;

            if (TargetName2 != null)
            {
                TargetNameOrDefault = TargetName2;
            }
            else
            {
                TargetNameOrDefault = string.Empty;
            }

            BW.Write(TargetNameOrDefault);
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
            if (LifePlan.CanOpen(Params.Owner, DoorName()))
            {
                EligibilityWeight = 1;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        string DoorName()
        {
            if (!string.IsNullOrEmpty(TargetName))
            {
                return TargetName;
            }

            object Stored = Params.Owner.AI.GetObjective("Door");
            return Stored as string;
        }

        #region Properties


        [Category("Targeting"),
        Description("Specific door name; leave empty to use the AI's current Door objective.")]
        public string TargetName
        {
            get
            {
                return _TargetName;
            }
        
            set
            {
                _TargetName = value;
            }
        }

        [Category("Targeting"),
        Description("How this action approaches the door.")]
        public DoorOpenManner Manner
        {
            get
            {
                return _Manner;
            }
        
            set
            {
                _Manner = value;
            }
        }

        #endregion
    }

    public class BreakThroughDoorBehavior : LifeSimBehavior
    {
        private const string BreakThroughDoorBehaviorName = "Break Through Door";
        private string _TargetName;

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
            string TargetName3 = TargetName;

            string TargetNameOrDefault2;

            if (TargetName3 != null)
            {
                TargetNameOrDefault2 = TargetName3;
            }
            else
            {
                TargetNameOrDefault2 = string.Empty;
            }

            BW.Write(TargetNameOrDefault2);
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
            if (LifePlan.CanBreak(Params.Owner, DoorName()))
            {
                EligibilityWeight = 1;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        string DoorName()
        {
            if (!string.IsNullOrEmpty(TargetName))
            {
                return TargetName;
            }

            object Stored = Params.Owner.AI.GetObjective("Door");
            return Stored as string;
        }

        #region Properties


        [Category("Targeting"),
        Description("Specific door name; leave empty to use the AI's current Door objective.")]
        public string TargetName
        {
            get
            {
                return _TargetName;
            }
        
            set
            {
                _TargetName = value;
            }
        }

        #endregion
    }

    public class LockDoorBehavior : LifeSimBehavior
    {
        private const string LockDoorBehaviorName = "Lock Door";
        private string _TargetName;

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
            string TargetName4 = TargetName;

            string TargetNameOrDefault3;

            if (TargetName4 != null)
            {
                TargetNameOrDefault3 = TargetName4;
            }
            else
            {
                TargetNameOrDefault3 = string.Empty;
            }

            BW.Write(TargetNameOrDefault3);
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
            if (LifePlan.CanLock(Params.Owner, DoorName()))
            {
                EligibilityWeight = 1;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        string DoorName()
        {
            if (!string.IsNullOrEmpty(TargetName))
            {
                return TargetName;
            }

            object Stored = Params.Owner.AI.GetObjective("Door");
            return Stored as string;
        }

        #region Properties


        [Category("Targeting"),
        Description("Specific door name; leave empty to use the AI's current Door objective.")]
        public string TargetName
        {
            get
            {
                return _TargetName;
            }
        
            set
            {
                _TargetName = value;
            }
        }

        #endregion
    }

    public class UnlockDoorBehavior : LifeSimBehavior
    {
        private const string UnlockDoorBehaviorName = "Unlock Door";
        private string _TargetName;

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
            string TargetName5 = TargetName;

            string TargetNameOrDefault4;

            if (TargetName5 != null)
            {
                TargetNameOrDefault4 = TargetName5;
            }
            else
            {
                TargetNameOrDefault4 = string.Empty;
            }

            BW.Write(TargetNameOrDefault4);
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
            if (LifePlan.CanUnlock(Params.Owner, DoorName()))
            {
                EligibilityWeight = 1;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        string DoorName()
        {
            if (!string.IsNullOrEmpty(TargetName))
            {
                return TargetName;
            }

            object Stored = Params.Owner.AI.GetObjective("Door");
            return Stored as string;
        }

        #region Properties


        [Category("Targeting"),
        Description("Specific door name; leave empty to use the AI's current Door objective.")]
        public string TargetName
        {
            get
            {
                return _TargetName;
            }
        
            set
            {
                _TargetName = value;
            }
        }

        #endregion
    }
}
