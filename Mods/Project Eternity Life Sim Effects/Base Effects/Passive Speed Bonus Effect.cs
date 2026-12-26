using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character walks faster at some moments, as one that runs on all fours when its hands are free. The bonus adds to every other one.
    public sealed class PassiveSpeedBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Speed Bonus";

        private int _Feet = 5;
        private int _FreeHands = 0;
        private string _ConditionName = "";

        public PassiveSpeedBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveSpeedBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
            _FreeHands = BR.ReadInt32();
            _ConditionName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
            BW.Write(_FreeHands);
            BW.Write(_ConditionName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListRunningSpeed.Add(new RunningSpeed(_Feet, _FreeHands, _ConditionName));
            return "Speed +" + _Feet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSpeedBonusEffect NewEffect = new PassiveSpeedBonusEffect(Params);
            NewEffect._Feet = _Feet;
            NewEffect._FreeHands = _FreeHands;
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSpeedBonusEffect CopyEffect = (PassiveSpeedBonusEffect)Copy;
            _Feet = CopyEffect._Feet;
            _FreeHands = CopyEffect._FreeHands;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Speed")]
        [Description("The feet added to the land Speed.")]
        [DefaultValue(5)]
        public int Feet
        {
            get
            {
                return _Feet;
            }

            set
            {
                _Feet = value;
            }
        }

        [Category("Speed")]
        [Description("How many of its hands must hold nothing. 0 for none.")]
        [DefaultValue(0)]
        public int FreeHands
        {
            get
            {
                return _FreeHands;
            }

            set
            {
                _FreeHands = value;
            }
        }

        [Category("Speed")]
        [Description("The condition it must have, as Fleeing. Empty for none.")]
        [DefaultValue("")]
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

        #endregion
    }
}
