using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReturnToGoldEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Return To Gold";

        private int _GoldPercent = 100;

        public ReturnToGoldEffect()
            : base(Name, false)
        {
        }

        public ReturnToGoldEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _GoldPercent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GoldPercent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            AIExpectedCreatureState ExpectedCreatureState = Preview.ExpectedCreatureState;
            if (Preview.SpellContext == null || ExpectedCreatureState == null)
            {
                return false;
            }

            long TerritoryGold = GetReturnedGold(ExpectedCreatureState.Territory);
            if (ExpectedCreatureState.Owner.TeamIndex != Preview.SpellContext.SpellUser.TeamIndex)
            {
                TerritoryGold = -TerritoryGold;
            }

            Preview.ResourceEstimates.AddBoardGoldEstimate(TerritoryGold);
            ExpectedCreatureState.HP = 0;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            TerrainSorcererStreet ReleasedTerritory = LocalContext.ActiveTerrain;
            Player TerritoryOwner = ReleasedTerritory.PlayerOwner;
            int ReturnedGold = GetReturnedGold(ReleasedTerritory);
            Params.Map.RemoveSummonedCreature(ReleasedTerritory);
            ReleasedTerritory.LandLevel = 1;
            TerritoryOwner.Gold += ReturnedGold;
            Params.Map.UpdateTotalMagic();
            return "Return To Gold";
        }

        private int GetReturnedGold(TerrainSorcererStreet Territory)
        {
            return Convert.ToInt32(Convert.ToInt64(Territory.CurrentValue) * _GoldPercent / 100);
        }

        protected override BaseEffect DoCopy()
        {
            ReturnToGoldEffect NewEffect = new ReturnToGoldEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReturnToGoldEffect Source = (ReturnToGoldEffect)Copy;
            _GoldPercent = Source._GoldPercent;
        }

        #region Properties

        [Category("Effects")]
        [Description("The percentage of the land value the owner receives.")]
        [DefaultValue(100)]
        public int GoldPercent
        {
            get
            {
                return _GoldPercent;
            }
            set
            {
                _GoldPercent = value;
            }
        }

        #endregion
    }
}
