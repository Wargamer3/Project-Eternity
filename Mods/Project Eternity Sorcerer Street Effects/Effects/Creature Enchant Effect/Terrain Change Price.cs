using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Sets the price of the terrain change territory command on the territory.
    /// </summary>
    public sealed class TerrainChangePriceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Terrain Change Price";

        private int _Price;

        public TerrainChangePriceEffect()
            : this(null)
        {
        }

        public TerrainChangePriceEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Price = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Price);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).TerrainChangePrice = _Price;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            TerrainChangePriceEffect NewEffect = new TerrainChangePriceEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TerrainChangePriceEffect Source = (TerrainChangePriceEffect)Copy;
            _Price = Source._Price;
        }

        #region Properties

        [Category("Effects")]
        [Description("The price of the terrain change on the territory of the creature.")]
        [DefaultValue(0)]
        public int Price
        {
            get
            {
                return _Price;
            }
            set
            {
                _Price = value;
            }
        }

        #endregion
    }
}
