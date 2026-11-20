using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ConditionEffect : TraitEffect
    {
        private string _Name = "Frightened";
        private int _Value = 1;
        private int _Floor;
        private string _When = "Failure";
        private string _Scope = "Target";
        private string _Activity = "";
        private string _Status = "";
        private string _Circumstance = "";
        private int _CircumstanceValue;
        private int _Actions;
        private int _FlatCheck;
        private int _CastCheck;
        private string _Clock = "";
        private int _Rounds;
        private string _Flag = "";
        private int _Speed;
        private bool _LosesReaction;
        private bool _Help;
        private float _Weight;

        public ConditionEffect()
            : base("Condition")
        {
        }

        public override void AlterAttack(StrikeRoll Roll)
        {
            if (Roll == null || Roll.Trigger == "List")
            {
                return;
            }

            if (!string.IsNullOrEmpty(Activity) && Roll.Activity != Activity)
            {
                return;
            }

            RollCondition Condition = new RollCondition();
            Condition.Name = Name;
            Condition.Value = Value;
            Condition.Floor = Floor;
            Condition.When = When;
            Condition.Scope = Scope;
            Condition.Status = Status;
            Condition.Circumstance = Circumstance;
            Condition.CircumstanceValue = CircumstanceValue;
            Condition.Actions = Actions;
            Condition.FlatCheck = FlatCheck;
            Condition.CastCheck = CastCheck;
            Condition.Clock = Clock;
            Condition.Rounds = Rounds;
            Condition.Flag = Flag;
            Condition.Speed = Speed;
            Condition.LosesReaction = LosesReaction;
            Condition.Help = Help;
            Condition.Weight = Weight;
            Roll.Conditions.Add(Condition);
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(Value);
            BW.Write(Floor);
            BW.Write(When);
            BW.Write(Scope);
            BW.Write(Activity);
            BW.Write(Status);
            BW.Write(Circumstance);
            BW.Write(CircumstanceValue);
            BW.Write(Actions);
            BW.Write(FlatCheck);
            BW.Write(CastCheck);
            BW.Write(Clock);
            BW.Write(Rounds);
            BW.Write(Flag);
            BW.Write(Speed);
            BW.Write(LosesReaction);
            BW.Write(Help);
            BW.Write(Weight);
        }

        public override TraitEffect LoadCopy(BinaryReader BR)
        {
            ConditionEffect Copy = new ConditionEffect();
            Copy.Name = BR.ReadString();
            Copy.Value = BR.ReadInt32();
            Copy.Floor = BR.ReadInt32();
            Copy.When = BR.ReadString();
            Copy.Scope = BR.ReadString();
            Copy.Activity = BR.ReadString();
            if (BR.BaseStream.Position >= BR.BaseStream.Length)
            {
                return Copy;
            }

            Copy.Status = BR.ReadString();
            Copy.Circumstance = BR.ReadString();
            Copy.CircumstanceValue = BR.ReadInt32();
            Copy.Actions = BR.ReadInt32();
            Copy.FlatCheck = BR.ReadInt32();
            Copy.CastCheck = BR.ReadInt32();
            Copy.Clock = BR.ReadString();
            Copy.Rounds = BR.ReadInt32();
            Copy.Flag = BR.ReadString();
            Copy.Speed = BR.ReadInt32();
            Copy.LosesReaction = BR.ReadBoolean();
            Copy.Help = BR.ReadBoolean();
            Copy.Weight = BR.ReadSingle();
            return Copy;
        }

        #region Properties


        [CategoryAttribute("Condition"),
        DescriptionAttribute("Label for this condition. The operations below decide what it does. A blank operation list still understands the conditions that were already in the game."),
        DefaultValueAttribute("Frightened")]
        public string Name
        {
            get
            {
                return _Name;
            }
        
            set
            {
                _Name = value;
            }
        }

        [CategoryAttribute("Condition"),
        DefaultValueAttribute(1)]
        public int Value
        {
            get
            {
                return _Value;
            }
        
            set
            {
                _Value = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("The condition cannot drop below this value."),
        DefaultValueAttribute(0)]
        public int Floor
        {
            get
            {
                return _Floor;
            }
        
            set
            {
                _Floor = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Hit, Failure, CriticalFailure, Critical, or Always."),
        DefaultValueAttribute("Failure")]
        public string When
        {
            get
            {
                return _When;
            }
        
            set
            {
                _When = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Target or Sight."),
        DefaultValueAttribute("Target")]
        public string Scope
        {
            get
            {
                return _Scope;
            }
        
            set
            {
                _Scope = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Only during this activity. Empty means any."),
        DefaultValueAttribute("")]
        public string Activity
        {
            get
            {
                return _Activity;
            }
        
            set
            {
                _Activity = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Comma-separated rolls that take this value as a status penalty. Attack, AC, Fortitude, Reflex, Will, Spell, STR, DEX, CON, INT, WIS, CHA."),
        DefaultValueAttribute("")]
        public string Status
        {
            get
            {
                return _Status;
            }
        
            set
            {
                _Status = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Comma-separated rolls that take a circumstance penalty."),
        DefaultValueAttribute("")]
        public string Circumstance
        {
            get
            {
                return _Circumstance;
            }
        
            set
            {
                _Circumstance = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Circumstance penalty. Zero uses the condition value."),
        DefaultValueAttribute(0)]
        public int CircumstanceValue
        {
            get
            {
                return _CircumstanceValue;
            }
        
            set
            {
                _CircumstanceValue = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Actions removed at the start of the target's turn."),
        DefaultValueAttribute(0)]
        public int Actions
        {
            get
            {
                return _Actions;
            }
        
            set
            {
                _Actions = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Flat check difficulty class required to target this creature. Zero skips the check. Concealed uses 5 and hidden uses 11."),
        DefaultValueAttribute(0)]
        public int FlatCheck
        {
            get
            {
                return _FlatCheck;
            }
        
            set
            {
                _FlatCheck = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Flat check difficulty class the affected creature must pass to cast a spell. Zero skips the check."),
        DefaultValueAttribute(0)]
        public int CastCheck
        {
            get
            {
                return _CastCheck;
            }
        
            set
            {
                _CastCheck = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("End reduces the value by one at the end of the target's turn. Source clears it when the source starts a turn."),
        DefaultValueAttribute("")]
        public string Clock
        {
            get
            {
                return _Clock;
            }
        
            set
            {
                _Clock = value;
            }
        }

        [CategoryAttribute("Condition"),
        DefaultValueAttribute(0)]
        public int Rounds
        {
            get
            {
                return _Rounds;
            }
        
            set
            {
                _Rounds = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Off-guard, Prone, Grabbed, Concealed, Hidden, Muzzled, Charmed, or Commanded."),
        DefaultValueAttribute("")]
        public string Flag
        {
            get
            {
                return _Flag;
            }
        
            set
            {
                _Flag = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("Speed penalty in feet."),
        DefaultValueAttribute(0)]
        public int Speed
        {
            get
            {
                return _Speed;
            }
        
            set
            {
                _Speed = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("The target cannot take reactions while this value is above zero."),
        DefaultValueAttribute(false)]
        public bool LosesReaction
        {
            get
            {
                return _LosesReaction;
            }
        
            set
            {
                _LosesReaction = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("The effect helps the target."),
        DefaultValueAttribute(false)]
        public bool Help
        {
            get
            {
                return _Help;
            }
        
            set
            {
                _Help = value;
            }
        }

        [CategoryAttribute("Condition"),
        DescriptionAttribute("How much an ally or enemy values applying this. Zero uses 2."),
        DefaultValueAttribute(0f)]
        public float Weight
        {
            get
            {
                return _Weight;
            }
        
            set
            {
                _Weight = value;
            }
        }

        #endregion
    }
}
