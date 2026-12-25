using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the Strike that delivers the spell, or the spell, brings the creature down, the spell goes on to another foe near it, with the same degree or a save of its own.
    // Runs at the Shapes Spell moment.
    public sealed class SpellStrikeChainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Chain";

        private int _Feet = 10;

        public SpellStrikeChainEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeChainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.StrikeDelivery.ChainFeet = _Feet;
            return "Goes on to another creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeChainEffect NewEffect = new SpellStrikeChainEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeChainEffect CopyEffect = (SpellStrikeChainEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Delivery")]
        [Description("How far from the fallen creature the other one can be.")]
        [DefaultValue(10)]
        public int Feet
        {
            get
            {
                return _Feet;
            }

            set
            {
                _Feet = value;
            }
        }

        #endregion
    }
}
