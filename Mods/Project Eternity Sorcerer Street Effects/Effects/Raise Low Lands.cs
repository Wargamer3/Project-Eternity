using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The lands of the spell user that have the right level gain one, or the card goes back to the book when there are not enough of them.
    /// </summary>
    public sealed class RaiseLowLandsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Raise Low Lands";

        private int _MinimumCount = 6;
        private int _LandLevel = 2;

        public RaiseLowLandsEffect()
            : this(null)
        {
        }

        public RaiseLowLandsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumCount = BR.ReadInt32();
            _LandLevel = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumCount);
            BW.Write(_LandLevel);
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


            List<TerrainSorcererStreet> ListLowLand = GetLowLands(SpellContext.SpellUser);
            if (ListLowLand.Count >= _MinimumCount)
            {
                long LandValueChange = 0;
                foreach (TerrainSorcererStreet LowLand in ListLowLand)
                {
                    int ChainLevel = Params.Map.GetTerrainChainLevel(LowLand);
                    LandValueChange += LowLand.CalculateValue(ChainLevel, LowLand.LandLevel + 1) - LowLand.CalculateValue(ChainLevel);
                }

                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(LandValueChange);
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            List<TerrainSorcererStreet> ListLowLand = GetLowLands(LocalContext.SpellContext.SpellUser);
            if (ListLowLand.Count < _MinimumCount)
            {
                RecycleToBookEffect.ReturnSpellToBook(Params, LocalContext.SpellContext);
                return "Recycle to Book";
            }

            foreach (TerrainSorcererStreet LowLand in ListLowLand)
            {
                if (!LowLand.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).LandLevelLock)
                {
                    LowLand.LandLevel++;
                }
            }

            Params.Map.RefreshLandBorders();
            Params.Map.UpdateTotalMagic();
            return "Land level +1";
        }

        private List<TerrainSorcererStreet> GetLowLands(Player SpellUser)
        {
            List<TerrainSorcererStreet> ListLowLand = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet OwnedTerritory in SpellUser.ListSummonedCreature)
            {
                if (OwnedTerritory.LandLevel == _LandLevel)
                {
                    ListLowLand.Add(OwnedTerritory);
                }
            }

            return ListLowLand;
        }

        protected override BaseEffect DoCopy()
        {
            RaiseLowLandsEffect NewEffect = new RaiseLowLandsEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RaiseLowLandsEffect Source = (RaiseLowLandsEffect)Copy;
            _MinimumCount = Source._MinimumCount;
            _LandLevel = Source._LandLevel;
        }

        #region Properties

        [Category("Effects")]
        [Description("The number of lands the spell user must own.")]
        [DefaultValue(6)]
        public int MinimumCount
        {
            get
            {
                return _MinimumCount;
            }
            set
            {
                _MinimumCount = value;
            }
        }

        [Category("Effects")]
        [Description("The level of the lands to raise.")]
        [DefaultValue(2)]
        public int LandLevel
        {
            get
            {
                return _LandLevel;
            }
            set
            {
                _LandLevel = value;
            }
        }

        #endregion
    }
}
