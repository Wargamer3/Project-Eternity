using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes the user of the spell glow for its duration.
    public sealed class SpellGlowEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Glow";

        private float _Red = 0f;
        private float _Green = 0f;
        private float _Blue = 0f;

        public SpellGlowEffect()
            : base(Name, false)
        {
        }

        public SpellGlowEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Red = BR.ReadSingle();
            _Green = BR.ReadSingle();
            _Blue = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Red);
            BW.Write(_Green);
            BW.Write(_Blue);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.GlowColor += new Vector3(_Red, _Green, _Blue);
            return "Glow";
        }

        protected override BaseEffect DoCopy()
        {
            SpellGlowEffect NewEffect = new SpellGlowEffect(Params);
            NewEffect._Red = _Red;
            NewEffect._Green = _Green;
            NewEffect._Blue = _Blue;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGlowEffect CopyEffect = (SpellGlowEffect)Copy;
            _Red = CopyEffect._Red;
            _Green = CopyEffect._Green;
            _Blue = CopyEffect._Blue;
        }

        #region Properties

        [Category("Glow")]
        [Description("Red light added to the user, from 0 to 1.")]
        [DefaultValue(0f)]
        public float Red
        {
            get
            {
                return _Red;
            }
            set
            {
                _Red = value;
            }
        }

        [Category("Glow")]
        [Description("Green light added to the user, from 0 to 1.")]
        [DefaultValue(0f)]
        public float Green
        {
            get
            {
                return _Green;
            }
            set
            {
                _Green = value;
            }
        }

        [Category("Glow")]
        [Description("Blue light added to the user, from 0 to 1.")]
        [DefaultValue(0f)]
        public float Blue
        {
            get
            {
                return _Blue;
            }
            set
            {
                _Blue = value;
            }
        }

        #endregion
    }
}
