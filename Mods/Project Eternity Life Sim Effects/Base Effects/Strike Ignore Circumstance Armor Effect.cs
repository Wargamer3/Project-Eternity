using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike ignores part of the circumstance bonus to the Armor Class of its target. Only the highest amount applies.
    public sealed class StrikeIgnoreCircumstanceArmorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Ignore Circumstance Armor";

        private int _Amount = 2;

        public StrikeIgnoreCircumstanceArmorEffect()
            : base(Name, false)
        {
        }

        public StrikeIgnoreCircumstanceArmorEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (_Amount > Roll.IgnoreCircumstance)
            {
                Roll.IgnoreCircumstance = _Amount;
            }

            return "Ignores circumstance armor " + _Amount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeIgnoreCircumstanceArmorEffect NewEffect = new StrikeIgnoreCircumstanceArmorEffect(Params);

            NewEffect._Amount = _Amount;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeIgnoreCircumstanceArmorEffect CopyEffect = (StrikeIgnoreCircumstanceArmorEffect)Copy;

            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Attack")]
        [Description("Circumstance bonus to Armor Class the Strike ignores.")]
        [DefaultValue(2)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
