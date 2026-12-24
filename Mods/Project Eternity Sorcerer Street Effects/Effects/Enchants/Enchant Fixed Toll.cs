using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Every territory of the player has the same toll.
    /// </summary>
    public sealed class EnchantFixedTollEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Fixed Toll";
        private const int AITollLandCount = 10;

        private int _Toll = 200;
        private int _Turns = 3;

        public EnchantFixedTollEffect()
            : this(null)
        {
        }

        public EnchantFixedTollEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Toll = BR.ReadInt32();
            _Turns = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Toll);
            BW.Write(_Turns);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            long TollChange = 0;
            foreach (TerrainSorcererStreet OwnedTerritory in SpellContext.Target.ListSummonedCreature)
            {
                TollChange += _Toll - ActionPanelPayTollPhase.ApplyTollModifiers(OwnedTerritory.DefendingCreature, OwnedTerritory.CurrentToll);
            }

            TollChange = TollChange * _Turns / AITollLandCount;
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, TollChange));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetFixedTollEffect FixedToll = new SetFixedTollEffect(Params);
            FixedToll.Toll = _Toll;
            FixedToll.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            FixedToll.Lifetime[0].LifetimeTypeValue = _Turns;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, FixedToll, IconHolder.Icons.sprPlayerToll);
            return _Toll + " Toll";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantFixedTollEffect NewEffect = new EnchantFixedTollEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantFixedTollEffect Source = (EnchantFixedTollEffect)Copy;
            _Toll = Source._Toll;
            _Turns = Source._Turns;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The toll of every territory of the player.")]
        [DefaultValue(200)]
        public int Toll
        {
            get
            {
                return _Toll;
            }
            set
            {
                _Toll = value;
            }
        }

        [Category("Enchant")]
        [Description("The number of rounds the enchantment lasts.")]
        [DefaultValue(3)]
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
