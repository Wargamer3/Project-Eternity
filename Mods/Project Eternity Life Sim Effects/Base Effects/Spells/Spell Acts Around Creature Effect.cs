using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a later moment of the spell does to a creature, with a save, it does to every creature near it as well, as a mine it steps on or a ring of water that falls on
    // it. Goes with a zone, a turn or a Sustain moment.
    public sealed class SpellActsAroundCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Acts Around Creature";

        private int _Feet = 5;

        public SpellActsAroundCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellActsAroundCreatureEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.AroundCreatureFeet = _Feet;
            return "Acts " + _Feet + " feet around the creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActsAroundCreatureEffect NewEffect = new SpellActsAroundCreatureEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActsAroundCreatureEffect CopyEffect = (SpellActsAroundCreatureEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Area")]
        [Description("How far around the creature, in feet.")]
        [DefaultValue(5)]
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
