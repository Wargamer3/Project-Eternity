using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacks the character already made this turn hinder its attempts to Escape with a skill less.
    public sealed class PassiveEscapeAttackPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Escape Attack Penalty";

        private string _SkillName = "Acrobatics";
        private int _Penalty = 4;

        public PassiveEscapeAttackPenaltyEffect()
            : base(Name, false)
        {
        }

        public PassiveEscapeAttackPenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillName = BR.ReadString();
            _Penalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillName);
            BW.Write(_Penalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.LowerEscapeAttackPenalty(_SkillName, _Penalty);
            return "Escapes with " + _SkillName + ": -" + _Penalty;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveEscapeAttackPenaltyEffect NewEffect = new PassiveEscapeAttackPenaltyEffect(Params);
            NewEffect._SkillName = _SkillName;
            NewEffect._Penalty = _Penalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveEscapeAttackPenaltyEffect CopyEffect = (PassiveEscapeAttackPenaltyEffect)Copy;
            _SkillName = CopyEffect._SkillName;
            _Penalty = CopyEffect._Penalty;
        }

        #region Properties

        [Category("Escape")]
        [Description("The skill of the attempt, as Acrobatics or Athletics.")]
        [DefaultValue("Acrobatics")]
        public string SkillName
        {
            get
            {
                return _SkillName;
            }

            set
            {
                _SkillName = value;
            }
        }

        [Category("Escape")]
        [Description("The multiple attack penalty after one attack, doubled after more. 0 for none. The lowest one counts.")]
        [DefaultValue(4)]
        public int Penalty
        {
            get
            {
                return _Penalty;
            }

            set
            {
                _Penalty = value;
            }
        }

        #endregion
    }
}
