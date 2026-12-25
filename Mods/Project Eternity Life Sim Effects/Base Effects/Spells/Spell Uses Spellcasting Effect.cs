using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action is as hard to resist and hits as well as a spell of its user: it has its spell DC and its spell attack modifier. Runs first, at the Spell Cast moment.
    public sealed class SpellUsesSpellcastingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Uses Spellcasting";

        private string _SourceName = "";

        public SpellUsesSpellcastingEffect()
            : base(Name, false)
        {
        }

        public SpellUsesSpellcastingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SourceName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SourceName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            CharacterCombat Combat = SpellCastContext.LastingSpell.SpellUser.Combat;
            string UsedSourceName = _SourceName;
            if (UsedSourceName.Length == 0)
            {
                UsedSourceName = Combat.SlotSpellcastingSourceName;
            }

            if (!Combat.HasSpellcastingSource(UsedSourceName))
            {
                return "No spellcasting";
            }

            SpellCastContext.LastingSpell.DifficultySourceName = UsedSourceName;
            SpellCastContext.DifficultyClass = Combat.SpellDifficultyClass(UsedSourceName);
            SpellCastContext.AttackBonus = Combat.SpellAttackModifier(UsedSourceName);
            return "DC " + SpellCastContext.DifficultyClass;
        }

        protected override BaseEffect DoCopy()
        {
            SpellUsesSpellcastingEffect NewEffect = new SpellUsesSpellcastingEffect(Params);
            NewEffect._SourceName = _SourceName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUsesSpellcastingEffect CopyEffect = (SpellUsesSpellcastingEffect)Copy;
            _SourceName = CopyEffect._SourceName;
        }

        #region Properties

        [Category("Spellcasting")]
        [Description("The name of the spellcasting, such as Sorcerer Spellcasting. Empty for the one its spell slots come from.")]
        [DefaultValue("")]
        public string SourceName
        {
            get
            {
                return _SourceName;
            }

            set
            {
                _SourceName = value;
            }
        }

        #endregion
    }
}
