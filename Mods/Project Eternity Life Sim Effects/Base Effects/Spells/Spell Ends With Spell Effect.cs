using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell lasts only as long as another spell or action its user cast, as what a creature does with its rage. Added at the Spell Cast moment.
    public sealed class SpellEndsWithSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends With Spell";

        private string _SpellPath = "";

        public SpellEndsWithSpellEffect()
            : base(Name, false)
        {
        }

        public SpellEndsWithSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.EndsWithSpellPath = _SpellPath;
            return "Ends with another spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsWithSpellEffect NewEffect = new SpellEndsWithSpellEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEndsWithSpellEffect CopyEffect = (SpellEndsWithSpellEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
        }

        #region Properties

        [Category("Duration")]
        [Description("Path of the spell or action under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }
            set
            {
                _SpellPath = value;
            }
        }

        #endregion
    }
}
