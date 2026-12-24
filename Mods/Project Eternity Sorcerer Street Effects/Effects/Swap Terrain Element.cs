using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A land of one element becomes a land of the other one.
    /// </summary>
    public sealed class SwapTerrainElementEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Swap Terrain Element";

        private string _FirstTerrainType = TerrainSorcererStreet.WaterElement;
        private string _SecondTerrainType = TerrainSorcererStreet.AirElement;
        private int _MaximumLevel = 3;

        public SwapTerrainElementEffect()
            : this(null)
        {
        }

        public SwapTerrainElementEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FirstTerrainType = BR.ReadString();
            _SecondTerrainType = BR.ReadString();
            _MaximumLevel = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_FirstTerrainType);
            BW.Write(_SecondTerrainType);
            BW.Write(_MaximumLevel);
        }

        public override bool CanActivate()
        {
            TerrainSorcererStreet TargetTerritory = Params.GlobalSpellContext.Terrain;
            return TargetTerritory != null && TargetTerritory.LandLevel <= _MaximumLevel && GetSwappedTerrainType(TargetTerritory).Length > 0
                && !TargetTerritory.IsElementProtected(Params.Map.GetGlobalCreatureAbilities());
        }

        public override void MakeChoiceBeforeSpellAnimation()
        {
            Params.GlobalSpellContext.TerrainType = GetSwappedTerrainType(Params.GlobalSpellContext.Terrain);
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            ExpectedCreatureState.LandElement = GetSwappedTerrainType(ExpectedCreatureState.Territory);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            string NewTerrainType = GetSwappedTerrainType(LocalContext.ActiveTerrain);
            ActionPanelTerrainChange.ChangeTerrainElement(Params.Map, LocalContext.ActiveTerrain, NewTerrainType);
            return "Terrain element changed to " + NewTerrainType;
        }

        private string GetSwappedTerrainType(TerrainSorcererStreet TargetTerritory)
        {
            string CurrentTerrainType = Params.Map.TerrainHolder.ListTerrainType[TargetTerritory.TerrainTypeIndex];
            if (CurrentTerrainType == _FirstTerrainType)
            {
                return _SecondTerrainType;
            }

            if (CurrentTerrainType == _SecondTerrainType)
            {
                return _FirstTerrainType;
            }

            return string.Empty;
        }

        protected override BaseEffect DoCopy()
        {
            SwapTerrainElementEffect NewEffect = new SwapTerrainElementEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SwapTerrainElementEffect Source = (SwapTerrainElementEffect)Copy;
            _FirstTerrainType = Source._FirstTerrainType;
            _SecondTerrainType = Source._SecondTerrainType;
            _MaximumLevel = Source._MaximumLevel;
        }

        #region Properties

        [Category("Effects")]
        [Description("One of the two elements.")]
        [DefaultValue(TerrainSorcererStreet.WaterElement)]
        public string FirstTerrainType
        {
            get
            {
                return _FirstTerrainType;
            }
            set
            {
                _FirstTerrainType = value;
            }
        }

        [Category("Effects")]
        [Description("The other element.")]
        [DefaultValue(TerrainSorcererStreet.AirElement)]
        public string SecondTerrainType
        {
            get
            {
                return _SecondTerrainType;
            }
            set
            {
                _SecondTerrainType = value;
            }
        }

        [Category("Effects")]
        [Description("The highest level of a land that can be changed.")]
        [DefaultValue(3)]
        public int MaximumLevel
        {
            get
            {
                return _MaximumLevel;
            }
            set
            {
                _MaximumLevel = value;
            }
        }

        #endregion
    }
}
