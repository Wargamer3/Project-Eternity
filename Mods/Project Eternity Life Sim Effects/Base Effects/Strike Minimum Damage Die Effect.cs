using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage dice of the Strike have at least that many faces. Nothing changes for a Strike without damage dice.
    public sealed class StrikeMinimumDamageDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Minimum Damage Die";

        private int _DiceFaces = 6;

        public StrikeMinimumDamageDieEffect()
            : base(Name, false)
        {
        }

        public StrikeMinimumDamageDieEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (Roll.DiceCount > 0 && _DiceFaces > Roll.DiceFaces)
            {
                Roll.DiceFaces = _DiceFaces;
            }

            return "Damage die d" + _DiceFaces;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeMinimumDamageDieEffect NewEffect = new StrikeMinimumDamageDieEffect(Params);

            NewEffect._DiceFaces = _DiceFaces;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeMinimumDamageDieEffect CopyEffect = (StrikeMinimumDamageDieEffect)Copy;

            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Damage")]
        [Description("Minimum faces of the damage dice of the Strike.")]
        [DefaultValue(6)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }
            set
            {
                _DiceFaces = value;
            }
        }

        #endregion
    }
}
