using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, the rounds of the spells that help its user or its allies don't pass when one they affect is near the being that gives this, or near the user
    // itself. Added at the Spell Cast moment.
    public sealed class SpellKeepsDurationsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Durations";

        private int _Feet = 100;
        private int _LeastRounds = 3;

        public SpellKeepsDurationsEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsDurationsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
            _LeastRounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
            BW.Write(_LeastRounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            Params.SpellCastContext.LastingSpell.DurationKeeping = new SpellDurationKeeping(_Feet, _LeastRounds);
            return "Keeps durations";
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellKeepsDurationsEffect NewEffect = new SpellKeepsDurationsEffect(Params);
            NewEffect._Feet = _Feet;
            NewEffect._LeastRounds = _LeastRounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellKeepsDurationsEffect CopyEffect = (SpellKeepsDurationsEffect)Copy;
            _Feet = CopyEffect._Feet;
            _LeastRounds = CopyEffect._LeastRounds;
        }

        #region Properties

        [Category("Duration")]
        [Description("How near one the spell affects must be, in feet.")]
        [DefaultValue(100)]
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

        [Category("Duration")]
        [Description("Spells that last fewer rounds than this pass as usual.")]
        [DefaultValue(3)]
        public int LeastRounds
        {
            get
            {
                return _LeastRounds;
            }

            set
            {
                _LeastRounds = value;
            }
        }

        #endregion
    }
}
