using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeTerrainTypeEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Change Terrain Type";

        private string _TerrainType = TerrainSorcererStreet.MultiElement;

        public ChangeTerrainTypeEffect()
            : base(Name, false)
        {
        }

        public ChangeTerrainTypeEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            TerrainType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(TerrainType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            ExpectedCreatureState.LandElement = TerrainType;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            ActionPanelTerrainChange.ChangeTerrainElement(Params.Map, LocalContext.ActiveTerrain, TerrainType);
            return "Terrain changed to " + TerrainType;
        }

        protected override BaseEffect DoCopy()
        {
            return new ChangeTerrainTypeEffect(Params) { TerrainType = TerrainType };
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TerrainType = ((ChangeTerrainTypeEffect)Copy).TerrainType;
        }

        #region Properties

        [Category("Effect")]
        [Description("The type to assign to the selected terrain.")]
        [DefaultValue(TerrainSorcererStreet.MultiElement)]
        public string TerrainType
        {
            get
            {
                return _TerrainType;
            }
            set
            {
                _TerrainType = value;
            }
        }

        #endregion
    }
}
