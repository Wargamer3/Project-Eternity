using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A good result with a social action also makes the listener like the character better.
    public sealed class PassiveSocialGainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Social Gain";

        private string _ActionName = "Lie";
        private StrikeDegree _Degree = StrikeDegree.CriticalSuccess;
        private int _Steps = 1;

        public PassiveSocialGainEffect()
            : base(Name, false)
        {
        }

        public PassiveSocialGainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionName = BR.ReadString();
            _Degree = Enum.GetValues<StrikeDegree>()[BR.ReadByte()];
            _Steps = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionName);
            BW.Write(Convert.ToByte(_Degree));
            BW.Write(_Steps);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.SocialTraining.ListGain.Add(new SocialGain(_ActionName, _Degree, _Steps));
            return "Liked for " + _ActionName;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSocialGainEffect NewEffect = new PassiveSocialGainEffect(Params);
            NewEffect._ActionName = _ActionName;
            NewEffect._Degree = _Degree;
            NewEffect._Steps = _Steps;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSocialGainEffect CopyEffect = (PassiveSocialGainEffect)Copy;
            _ActionName = CopyEffect._ActionName;
            _Degree = CopyEffect._Degree;
            _Steps = CopyEffect._Steps;
        }

        #region Properties

        [Category("Attitude")]
        [Description("The action, as Lie.")]
        [DefaultValue("Lie")]
        public string ActionName
        {
            get
            {
                return _ActionName;
            }

            set
            {
                _ActionName = value;
            }
        }

        [Category("Attitude")]
        [Description("The result it takes.")]
        [DefaultValue(StrikeDegree.CriticalSuccess)]
        public StrikeDegree Degree
        {
            get
            {
                return _Degree;
            }

            set
            {
                _Degree = value;
            }
        }

        [Category("Attitude")]
        [Description("How many steps better the attitude gets.")]
        [DefaultValue(1)]
        public int Steps
        {
            get
            {
                return _Steps;
            }

            set
            {
                _Steps = value;
            }
        }

        #endregion
    }
}
