using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shield the character holds has the Hardness a reinforcing rune would give it, or 1 more when it is as hard already. For Refresh Passive Bonuses.
    public sealed class PassiveReinforcedShieldEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Reinforced Shield";

        private int _Hardness = 3;
        private int _MaximumHardness = 8;

        public PassiveReinforcedShieldEffect()
            : base(Name, false)
        {
        }

        public PassiveReinforcedShieldEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Hardness = BR.ReadInt32();
            _MaximumHardness = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Hardness);
            BW.Write(_MaximumHardness);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat BearerCombat = Params.BattleContext.Self.Combat;
            int AddedHardness = Math.Min(_Hardness, _MaximumHardness - BearerCombat.ShieldHardness);
            BearerCombat.ReinforcedShieldHardness = Math.Max(BearerCombat.ReinforcedShieldHardness, Math.Max(1, AddedHardness));
            return "Reinforced shield";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveReinforcedShieldEffect NewEffect = new PassiveReinforcedShieldEffect(Params);
            NewEffect._Hardness = _Hardness;
            NewEffect._MaximumHardness = _MaximumHardness;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveReinforcedShieldEffect CopyEffect = (PassiveReinforcedShieldEffect)Copy;
            _Hardness = CopyEffect._Hardness;
            _MaximumHardness = CopyEffect._MaximumHardness;
        }

        #region Properties

        [Category("Shield")]
        [Description("What the rune adds to the Hardness of the shield.")]
        [DefaultValue(3)]
        public int Hardness
        {
            get
            {
                return _Hardness;
            }

            set
            {
                _Hardness = value;
            }
        }

        [Category("Shield")]
        [Description("The most Hardness the rune can bring the shield to.")]
        [DefaultValue(8)]
        public int MaximumHardness
        {
            get
            {
                return _MaximumHardness;
            }

            set
            {
                _MaximumHardness = value;
            }
        }

        #endregion
    }
}
