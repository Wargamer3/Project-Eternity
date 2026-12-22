using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character takes a condition whose source is its opponent at the moment, as the attacker or the source of an effect it saves against: a flag of the
    // condition can name that creature, as eyes that keep it from being off-guard to the attacker.
    public sealed class ConditionFromOpponentEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Condition From Opponent";

        private string _ConditionName = "Not off-guard";
        private string _Flag = "NotOffGuardToSource";
        private string _Clock = "Start";
        private int _Rounds = 1;

        public ConditionFromOpponentEffect()
            : base(Name, false)
        {
        }

        public ConditionFromOpponentEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Flag = BR.ReadString();
            _Clock = BR.ReadString();
            _Rounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Flag);
            BW.Write(_Clock);
            BW.Write(_Rounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            RollCondition OpponentCondition = new RollCondition();
            OpponentCondition.Name = _ConditionName;
            OpponentCondition.Flag = _Flag;
            OpponentCondition.Clock = _Clock;
            OpponentCondition.Rounds = _Rounds;
            Params.BattleContext.Self.Combat.TakeCondition(OpponentCondition, Params.BattleContext.Opponent);

            return "Condition from opponent";
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            ConditionFromOpponentEffect NewEffect = new ConditionFromOpponentEffect(Params);

            NewEffect._ConditionName = _ConditionName;
            NewEffect._Flag = _Flag;
            NewEffect._Clock = _Clock;
            NewEffect._Rounds = _Rounds;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ConditionFromOpponentEffect CopyEffect = (ConditionFromOpponentEffect)Copy;

            _ConditionName = CopyEffect._ConditionName;
            _Flag = CopyEffect._Flag;
            _Clock = CopyEffect._Clock;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Condition")]
        [Description("Name of the condition.")]
        [DefaultValue("Not off-guard")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }
            set
            {
                _ConditionName = value;
            }
        }

        [Category("Condition")]
        [Description("Flags of the condition, separated by commas, such as NotOffGuardToSource.")]
        [DefaultValue("NotOffGuardToSource")]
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

        [Category("Condition")]
        [Description("Start/End: the character's turns. SourceStart/SourceEnd: the opponent's turns.")]
        [DefaultValue("Start")]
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

        [Category("Condition")]
        [Description("Rounds the condition lasts. 0 lasts until it is removed.")]
        [DefaultValue(1)]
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

        #endregion
    }
}
