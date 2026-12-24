using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell lasts a number of rounds rolled as it starts, as 1d4 rounds, instead of its own duration. Runs at the Spell Cast moment.
    public sealed class SpellRolledDurationEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Rolled Duration";

        private int _DiceCount = 1;
        private int _DiceFaces = 4;

        public SpellRolledDurationEffect()
            : base(Name, false)
        {
        }

        public SpellRolledDurationEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.DurationDiceCount = _DiceCount;
            LastingSpell.DurationDiceFaces = _DiceFaces;
            return _DiceCount + "d" + _DiceFaces + " rounds";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRolledDurationEffect NewEffect = new SpellRolledDurationEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRolledDurationEffect CopyEffect = (SpellRolledDurationEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Duration")]
        [Description("How many dice are rolled.")]
        [DefaultValue(1)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }
            set
            {
                _DiceCount = value;
            }
        }

        [Category("Duration")]
        [Description("The number of faces of each die.")]
        [DefaultValue(4)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }
            set
            {
                _DiceFaces = value;
            }
        }

        #endregion
    }
}
