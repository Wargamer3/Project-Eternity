using System;
using System.IO;
using System.ComponentModel;
using System.Globalization;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//User gains 50% of tolls collected by other Players until user reaches the castle.
    public sealed class EnchantDreamTerrainEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Dream Terrain";

        private int _Percent = 50;
        private string _LifetimeType = CastleTerrain.CastleReachedLifetimeType;
        private int _LifetimeValue = 1;

        public EnchantDreamTerrainEffect()
            : base(Name, false)
        {
        }

        public EnchantDreamTerrainEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Percent = BR.ReadInt32();
            _LifetimeType = BR.ReadString();
            _LifetimeValue = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Percent);
            BW.Write(_LifetimeType);
            BW.Write(_LifetimeValue);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            long TollIncome = 0;
            foreach (Player OtherPlayer in Params.Map.ListPlayer)
            {
                if (OtherPlayer.Inventory != null && OtherPlayer != SpellContext.Target)
                {
                    TollIncome += SpellBoardValue.GetTollExposure(Params.Map, OtherPlayer) * _Percent / 100;
                }
            }
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, TollIncome));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            TollGainShareEffect NewStealEffect = new TollGainShareEffect(Params);
            NewStealEffect.SignOperator = Core.Operators.SignOperators.Equal;
            NewStealEffect.Value = _Percent.ToString(CultureInfo.InvariantCulture);
            NewStealEffect.Lifetime[0].LifetimeType = _LifetimeType;
            NewStealEffect.Lifetime[0].LifetimeTypeValue = _LifetimeValue;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, NewStealEffect, IconHolder.Icons.sprPlayerDreamTerrain);
            return "Dream Terrain";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantDreamTerrainEffect NewEffect = new EnchantDreamTerrainEffect(Params);
            NewEffect._Percent = _Percent;
            NewEffect._LifetimeType = _LifetimeType;
            NewEffect._LifetimeValue = _LifetimeValue;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantDreamTerrainEffect SourceEffect = (EnchantDreamTerrainEffect)Copy;
            _Percent = SourceEffect._Percent;
            _LifetimeType = SourceEffect._LifetimeType;
            _LifetimeValue = SourceEffect._LifetimeValue;
        }

        #region Properties

        [Category("Enchant")]
        [Description("Percentage of the tolls collected by other players that the user also gains.")]
        [DefaultValue(50)]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        [Category("Enchant")]
        [Description("When the toll share ends: Turns, or Sorcerer Street Castle Reached.")]
        [DefaultValue(CastleTerrain.CastleReachedLifetimeType)]
        public string LifetimeType
        {
            get
            {
                return _LifetimeType;
            }
            set
            {
                _LifetimeType = value;
            }
        }

        [Category("Enchant")]
        [Description("Number of turns, or of castle visits, before the toll share ends.")]
        [DefaultValue(1)]
        public int LifetimeValue
        {
            get
            {
                return _LifetimeValue;
            }
            set
            {
                _LifetimeValue = value;
            }
        }

        #endregion
    }
}
