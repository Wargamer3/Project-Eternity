using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeTerrainElementEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Change Terrain Element";

        private static readonly string[] ArrayTerrainElement;

        private ElementalAffinity _Element;

        public ChangeTerrainElementEffect()
            : base(Name, false)
        {
            _Element = ElementalAffinity.Neutral;
        }

        public ChangeTerrainElementEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _Element = ElementalAffinity.Neutral;
        }

        static ChangeTerrainElementEffect()
        {
            ArrayTerrainElement = new string[]
            {
                TerrainSorcererStreet.NeutralElement, TerrainSorcererStreet.FireElement, TerrainSorcererStreet.WaterElement,
                TerrainSorcererStreet.EarthElement, TerrainSorcererStreet.AirElement
            };
        }


        protected override void Load(BinaryReader BR)
        {
            _Element = (ElementalAffinity)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Element);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            ExpectedCreatureState.LandElement = ArrayTerrainElement[Convert.ToInt32(_Element)];
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.Map.ChangeTerrainElement(LocalContext.ActiveTerrain, ArrayTerrainElement[Convert.ToInt32(_Element)]);
            return "Terrain element changed to " + Element;
        }

        protected override BaseEffect DoCopy()
        {
            ChangeTerrainElementEffect NewEffect = new ChangeTerrainElementEffect(Params);

            NewEffect._Element = _Element;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeTerrainElementEffect NewEffect = (ChangeTerrainElementEffect)Copy;

            _Element = NewEffect._Element;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public ElementalAffinity Element
        {
            get
            {
                return _Element;
            }
            set
            {
                _Element = value;
            }
        }

        #endregion
    }
}
