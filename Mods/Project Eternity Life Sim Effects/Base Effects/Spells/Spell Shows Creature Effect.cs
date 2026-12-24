using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, its user sees each creature it affects clearly, whatever the light, the invisibility and what conceals it. It can still hide behind cover. Runs
    // at the Spell Cast moment.
    public sealed class SpellShowsCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shows Creature";

        private string _SharingSpellPath = "";

        public SpellShowsCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellShowsCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SharingSpellPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SharingSpellPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ShowsCreature = true;
            Params.SpellCastContext.LastingSpell.ShownSharingPath = _SharingSpellPath;
            return "Shows the creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellShowsCreatureEffect NewEffect = new SpellShowsCreatureEffect(Params);
            NewEffect._SharingSpellPath = _SharingSpellPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellShowsCreatureEffect CopyEffect = (SpellShowsCreatureEffect)Copy;
            _SharingSpellPath = CopyEffect._SharingSpellPath;
        }

        #region Properties

        [Category("Sight")]
        [Description("A spell or an action by its path under Life Sim/Spells: those its user shares it with see the creature too, as those that hunt the same prey. Empty for its user alone.")]
        [DefaultValue("")]
        public string SharingSpellPath
        {
            get
            {
                return _SharingSpellPath;
            }
            set
            {
                _SharingSpellPath = value;
            }
        }

        #endregion
    }
}
