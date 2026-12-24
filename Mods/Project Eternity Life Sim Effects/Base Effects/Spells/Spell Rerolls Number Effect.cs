using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, when a roll of the creature it affects fails with this number on its d20, the creature uses its reaction to roll again, a fortune that ends the
    // spell for it.
    public sealed class SpellRerollsNumberEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Rerolls Number";

        private int _Number = 7;
        private string _Rolls = "Attack,Skill,Save";
        private bool _RepeatFails = true;

        public SpellRerollsNumberEffect()
            : base(Name, false)
        {
        }

        public SpellRerollsNumberEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Number = BR.ReadInt32();
            _Rolls = BR.ReadString();
            _RepeatFails = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Number);
            BW.Write(_Rolls);
            BW.Write(_RepeatFails);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.RerolledNumber = _Number;
            LastingSpell.RerolledRolls = _Rolls;
            LastingSpell.RerollRepeatFails = _RepeatFails;
            return "Rolls again on a " + _Number;
        }

        protected override BaseEffect DoCopy()
        {
            SpellRerollsNumberEffect NewEffect = new SpellRerollsNumberEffect(Params);
            NewEffect._Number = _Number;
            NewEffect._Rolls = _Rolls;
            NewEffect._RepeatFails = _RepeatFails;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRerollsNumberEffect CopyEffect = (SpellRerollsNumberEffect)Copy;
            _Number = CopyEffect._Number;
            _Rolls = CopyEffect._Rolls;
            _RepeatFails = CopyEffect._RepeatFails;
        }

        #region Properties

        [Category("Roll")]
        [Description("The number the d20 must show.")]
        [DefaultValue(7)]
        public int Number
        {
            get
            {
                return _Number;
            }
            set
            {
                _Number = value;
            }
        }

        [Category("Roll")]
        [Description("The rolls it counts for, separated by commas: Attack, Perception, a save or Save for all of them, a skill or Skill for all of them.")]
        [DefaultValue("Attack,Skill,Save")]
        public string Rolls
        {
            get
            {
                return _Rolls;
            }
            set
            {
                _Rolls = value;
            }
        }

        [Category("Roll")]
        [Description("True when the same number again is a critical failure, whatever its total.")]
        [DefaultValue(true)]
        public bool RepeatFails
        {
            get
            {
                return _RepeatFails;
            }
            set
            {
                _RepeatFails = value;
            }
        }

        #endregion
    }
}
