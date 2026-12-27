using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A condition the character has does nothing to it for a time, whatever it came from. It can be put aside only once. Goes with a requirement that the character has it.
    public sealed class SuspendsHeldConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Suspends Held Condition";

        private string _ConditionName = "Doomed";
        private int _TurnEnds = 10;

        public SuspendsHeldConditionEffect()
            : base(Name, false)
        {
        }

        public SuspendsHeldConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _TurnEnds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_TurnEnds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            ActiveCondition HeldCondition = Self.Combat.FindCondition(_ConditionName);
            if (HeldCondition.WasSuspended)
            {
                return "Put aside before";
            }

            Self.Combat.SuspendCondition(HeldCondition, _TurnEnds);
            return "Ignores " + HeldCondition.Name;
        }

        protected override BaseEffect DoCopy()
        {
            SuspendsHeldConditionEffect NewEffect = new SuspendsHeldConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._TurnEnds = _TurnEnds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SuspendsHeldConditionEffect CopyEffect = (SuspendsHeldConditionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _TurnEnds = CopyEffect._TurnEnds;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The condition put aside.")]
        [DefaultValue("Doomed")]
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

        [Category("Reaction")]
        [Description("How many of the turns of the character end before it comes back.")]
        [DefaultValue(10)]
        public int TurnEnds
        {
            get
            {
                return _TurnEnds;
            }

            set
            {
                _TurnEnds = value;
            }
        }

        #endregion
    }
}
