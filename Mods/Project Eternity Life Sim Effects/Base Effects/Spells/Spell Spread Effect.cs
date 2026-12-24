using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell also catches enemies around its target, as those a creature is swung into: they are affected like the target, with a save of their own when an effect of the
    // Spell Creature Reached moment gives them one. Runs at the Spell Cast moment.
    public sealed class SpellSpreadEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Spread";

        private int _SecondTargetFeet = 0;
        private int _UserFeet = 0;

        public SpellSpreadEffect()
            : base(Name, false)
        {
        }

        public SpellSpreadEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SecondTargetFeet = BR.ReadInt32();
            _UserFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SecondTargetFeet);
            BW.Write(_UserFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Spread.Extend(_SecondTargetFeet, _UserFeet);
            return "Catches other enemies";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSpreadEffect NewEffect = new SpellSpreadEffect(Params);
            NewEffect._SecondTargetFeet = _SecondTargetFeet;
            NewEffect._UserFeet = _UserFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSpreadEffect CopyEffect = (SpellSpreadEffect)Copy;
            _SecondTargetFeet = CopyEffect._SecondTargetFeet;
            _UserFeet = CopyEffect._UserFeet;
        }

        #region Properties

        [Category("Targets")]
        [Description("How far from the target its user can choose a second enemy, in feet. 0 for no second one.")]
        [DefaultValue(0)]
        public int SecondTargetFeet
        {
            get
            {
                return _SecondTargetFeet;
            }
            set
            {
                _SecondTargetFeet = value;
            }
        }

        [Category("Targets")]
        [Description("Every other enemy this close to its user is caught too, in feet. 0 for none.")]
        [DefaultValue(0)]
        public int UserFeet
        {
            get
            {
                return _UserFeet;
            }
            set
            {
                _UserFeet = value;
            }
        }

        #endregion
    }
}
