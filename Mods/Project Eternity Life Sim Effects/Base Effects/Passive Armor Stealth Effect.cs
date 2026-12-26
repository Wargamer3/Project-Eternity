using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character quiets the armor it is trained in: its check penalty to Stealth is lower. A noisy armor makes no more noise than another one instead.
    public sealed class PassiveArmorStealthEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Armor Stealth";

        private int _PenaltyReduction = 1;

        public PassiveArmorStealthEffect()
            : base(Name, false)
        {
        }

        public PassiveArmorStealthEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PenaltyReduction = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_PenaltyReduction);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.ArmorStealthReduction = Math.Max(Combat.ArmorStealthReduction, _PenaltyReduction);
            return "Quieter armor";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveArmorStealthEffect NewEffect = new PassiveArmorStealthEffect(Params);
            NewEffect._PenaltyReduction = _PenaltyReduction;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveArmorStealthEffect CopyEffect = (PassiveArmorStealthEffect)Copy;
            _PenaltyReduction = CopyEffect._PenaltyReduction;
        }

        #region Properties

        [Category("Armor")]
        [Description("How much lower the penalty of an armor that isn't noisy is. The best one counts.")]
        [DefaultValue(1)]
        public int PenaltyReduction
        {
            get
            {
                return _PenaltyReduction;
            }

            set
            {
                _PenaltyReduction = value;
            }
        }

        #endregion
    }
}
