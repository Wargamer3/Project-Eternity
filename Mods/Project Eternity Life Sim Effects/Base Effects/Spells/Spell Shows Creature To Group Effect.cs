using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user sees the creatures the spell affects clearly, whatever the light and what conceals them, and so do those another lasting spell binds with it, as
    // people who share their sight. Added at the Spell Cast moment.
    public sealed class SpellShowsCreatureToGroupEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shows Creature To Group";

        private string _GroupSpellPath = "";

        public SpellShowsCreatureToGroupEffect()
            : base(Name, false)
        {
        }

        public SpellShowsCreatureToGroupEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _GroupSpellPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GroupSpellPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.ShowsCreature = true;
            LastingSpell.ShownSharingPath = string.Empty;
            LastingSpell.ShownGroupSpellPath = _GroupSpellPath;
            return "Shows the creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellShowsCreatureToGroupEffect NewEffect = new SpellShowsCreatureToGroupEffect(Params);
            NewEffect._GroupSpellPath = _GroupSpellPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellShowsCreatureToGroupEffect CopyEffect = (SpellShowsCreatureToGroupEffect)Copy;
            _GroupSpellPath = CopyEffect._GroupSpellPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The path of the other spell, under Life Sim/Spells.")]
        [DefaultValue("")]
        public string GroupSpellPath
        {
            get
            {
                return _GroupSpellPath;
            }

            set
            {
                _GroupSpellPath = value;
            }
        }

        #endregion
    }
}
