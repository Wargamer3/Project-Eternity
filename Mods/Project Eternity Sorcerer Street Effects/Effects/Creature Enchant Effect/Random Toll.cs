using System.IO;
using System.Globalization;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Multiplies the toll of the territory by a random value.
    /// </summary>
    public sealed class RandomTollEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Random Toll";

        private int _MinimumPercent = 50;
        private int _MaximumPercent = 250;

        public RandomTollEffect()
            : this(null)
        {
        }

        public RandomTollEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumPercent = BR.ReadInt32();
            _MaximumPercent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumPercent);
            BW.Write(_MaximumPercent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            int Percent = _MinimumPercent + RandomHelper.Next(_MaximumPercent - _MinimumPercent + 1);
            LocalContext.SelfCreature.Creature.TollMultiplier = Percent / 100f;
            return "Toll x" + (Percent / 100m).ToString(CultureInfo.InvariantCulture);
        }

        protected override BaseEffect DoCopy()
        {
            RandomTollEffect NewEffect = new RandomTollEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RandomTollEffect Source = (RandomTollEffect)Copy;
            _MinimumPercent = Source._MinimumPercent;
            _MaximumPercent = Source._MaximumPercent;
        }

        #region Properties

        [Category("Effects")]
        [Description("The lowest percentage of the usual toll.")]
        [DefaultValue(50)]
        public int MinimumPercent
        {
            get
            {
                return _MinimumPercent;
            }
            set
            {
                _MinimumPercent = value;
            }
        }

        [Category("Effects")]
        [Description("The highest percentage of the usual toll.")]
        [DefaultValue(250)]
        public int MaximumPercent
        {
            get
            {
                return _MaximumPercent;
            }
            set
            {
                _MaximumPercent = value;
            }
        }

        #endregion
    }
}
