using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character sees through the illusions that hide a creature, when its Perception counteracts them.
    public sealed class PassiveTrueSightEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive True Sight";

        private int _RangeFeet = 60;
        private int _CounteractRank = 6;

        public PassiveTrueSightEffect()
            : base(Name, false)
        {
        }

        public PassiveTrueSightEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
            _CounteractRank = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
            BW.Write(_CounteractRank);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.TrueSight = new TrueSight(_RangeFeet, _CounteractRank);
            return "True sight " + _RangeFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTrueSightEffect NewEffect = new PassiveTrueSightEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._CounteractRank = _CounteractRank;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveTrueSightEffect CopyEffect = (PassiveTrueSightEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
            _CounteractRank = CopyEffect._CounteractRank;
        }

        #region Properties

        [Category("Sight")]
        [Description("How far it sees so, in feet.")]
        [DefaultValue(60)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        [Category("Sight")]
        [Description("The rank of its counteract check.")]
        [DefaultValue(6)]
        public int CounteractRank
        {
            get
            {
                return _CounteractRank;
            }

            set
            {
                _CounteractRank = value;
            }
        }

        #endregion
    }
}
