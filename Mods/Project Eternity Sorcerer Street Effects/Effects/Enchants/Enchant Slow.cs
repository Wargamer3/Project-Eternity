using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Locks target player's die roll to 1-3 for a few rounds.
    public sealed class EnchantSlowEffect : DiceEnchantEffect
    {
        public static string Name = "Sorcerer Street Enchant Slow";

        public EnchantSlowEffect()
            : this(null)
        {
        }

        public EnchantSlowEffect(SorcererStreetBattleParams Params)
            : base(Name, "Slow", Params, 1, 3, SkillEffect.LifetimeTypeTurns, 2)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Turns = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Turns);
        }

        protected override BaseEffect DoCopy()
        {
            EnchantSlowEffect NewEffect = new EnchantSlowEffect(Params);
            NewEffect._Turns = _Turns;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantSlowEffect SourceEffect = (EnchantSlowEffect)Copy;
            _Turns = SourceEffect._Turns;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The number of rounds the enchantment lasts.")]
        [DefaultValue(2)]
        public int Turns
        {
            get
            {
                return _Turns;
            }
            set
            {
                _Turns = value;
            }
        }

        #endregion
    }
}
