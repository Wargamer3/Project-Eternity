using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the spell a light that lasts with it: bright light shed around each creature it affects or over its zones, bright light dimmed there,
    // or magical darkness that keeps out the light of the world and the magical light of the spell's rank or lower.
    public sealed class SpellLightEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Light";

        private SpellLight.LightChanges _LightChange = SpellLight.LightChanges.ShedsBrightLight;
        private int _RadiusFeet = 20;
        private bool _ConcealsFromDarkvision = false;

        public SpellLightEffect()
            : base(Name, false)
        {
        }

        public SpellLightEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LightChange = (SpellLight.LightChanges)BR.ReadByte();
            _RadiusFeet = BR.ReadInt32();
            _ConcealsFromDarkvision = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_LightChange);
            BW.Write(_RadiusFeet);
            BW.Write(_ConcealsFromDarkvision);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.Light = new SpellLight(_LightChange, _RadiusFeet, _ConcealsFromDarkvision);
            if (_LightChange == SpellLight.LightChanges.ShedsBrightLight)
            {
                return "Light";
            }

            return "Darkness";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLightEffect NewEffect = new SpellLightEffect(Params);
            NewEffect._LightChange = _LightChange;
            NewEffect._RadiusFeet = _RadiusFeet;
            NewEffect._ConcealsFromDarkvision = _ConcealsFromDarkvision;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLightEffect CopyEffect = (SpellLightEffect)Copy;
            _LightChange = CopyEffect._LightChange;
            _RadiusFeet = CopyEffect._RadiusFeet;
            _ConcealsFromDarkvision = CopyEffect._ConcealsFromDarkvision;
        }

        #region Properties

        [Category("Light")]
        [Description("ShedsBrightLight: bright light in the area, dim light to twice its radius. DimsBrightLight: bright light in the area turns dim. MagicalDarkness: dark area that light doesn't enter or see out of. Darkness beats magical light of its rank or lower.")]
        [DefaultValue(SpellLight.LightChanges.ShedsBrightLight)]
        public SpellLight.LightChanges LightChange
        {
            get
            {
                return _LightChange;
            }
            set
            {
                _LightChange = value;
            }
        }

        [Category("Light")]
        [Description("Radius of the light around each creature the spell affects, in feet. 0 for the light of the spell's zones.")]
        [DefaultValue(20)]
        public int RadiusFeet
        {
            get
            {
                return _RadiusFeet;
            }
            set
            {
                _RadiusFeet = value;
            }
        }

        [Category("Light")]
        [Description("True when creatures with darkvision, but not greater darkvision, treat targets seen through the darkness as concealed.")]
        [DefaultValue(false)]
        public bool ConcealsFromDarkvision
        {
            get
            {
                return _ConcealsFromDarkvision;
            }
            set
            {
                _ConcealsFromDarkvision = value;
            }
        }

        #endregion
    }
}
