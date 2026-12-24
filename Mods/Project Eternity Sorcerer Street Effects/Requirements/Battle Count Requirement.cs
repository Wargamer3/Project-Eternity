using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetBattleCountRequirement : SorcererStreetRequirement
    {
        private Operators.LogicOperators _LogicOperator;
        private int _BattleCount;

        public SorcererStreetBattleCountRequirement()
            : this(null)
        {
        }

        public SorcererStreetBattleCountRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Battle Count", Params)
        {
            _LogicOperator = Operators.LogicOperators.GreaterOrEqual;
            _BattleCount = 1;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_LogicOperator);
            BW.Write(_BattleCount);
        }

        protected override void Load(BinaryReader BR)
        {
            _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
            _BattleCount = BR.ReadInt32();
        }

        public override bool CanActivatePassive()
        {
            return Operators.CompareValue(_LogicOperator, Params.GlobalContext.SelfCreature.Creature.BattleCount, _BattleCount);
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetBattleCountRequirement NewRequirement = new SorcererStreetBattleCountRequirement(Params);
            NewRequirement._LogicOperator = _LogicOperator;
            NewRequirement._BattleCount = _BattleCount;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetBattleCountRequirement SourceRequirement = (SorcererStreetBattleCountRequirement)Copy;
            _LogicOperator = SourceRequirement._LogicOperator;
            _BattleCount = SourceRequirement._BattleCount;
        }

        #region Properties

        [Category("Effects")]
        [Description("How the number of battles is compared with the required one.")]
        [DefaultValue(Operators.LogicOperators.GreaterOrEqual)]
        public Operators.LogicOperators LogicOperator
        {
            get
            {
                return _LogicOperator;
            }
            set
            {
                _LogicOperator = value;
            }
        }

        [Category("Effects")]
        [Description("Battles the creature has fought since it was summoned, the current one included.")]
        [DefaultValue(1)]
        public int BattleCount
        {
            get
            {
                return _BattleCount;
            }
            set
            {
                _BattleCount = value;
            }
        }

        #endregion
    }
}
