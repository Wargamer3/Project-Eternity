using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends at the end of its user's turn unless a creature has a mark of it (Spell Marks Creature), as a ward that lasts while its user keeps striking the foe.
    public sealed class SpellEndsWithoutMarkEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends Without Mark";

        private string _MarkName = "Struck";

        public SpellEndsWithoutMarkEffect()
            : base(Name, false)
        {
        }

        public SpellEndsWithoutMarkEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MarkName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MarkName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.KeepingMark = _MarkName;
            return "Ends without its mark";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsWithoutMarkEffect NewEffect = new SpellEndsWithoutMarkEffect(Params);
            NewEffect._MarkName = _MarkName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEndsWithoutMarkEffect CopyEffect = (SpellEndsWithoutMarkEffect)Copy;
            _MarkName = CopyEffect._MarkName;
        }

        #region Properties

        [Category("Mark")]
        [Description("The name of the mark that keeps the spell.")]
        [DefaultValue("Struck")]
        public string MarkName
        {
            get
            {
                return _MarkName;
            }
            set
            {
                _MarkName = value;
            }
        }

        #endregion
    }
}
