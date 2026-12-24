using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds the spells of the character's deity to a named list, such as the spell list of Cleric Spellcasting, so a cleric prepares them like the divine spells.
    public class UnlockableDeitySpells : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Deity Spells";

        private string _SpellListName = "";

        public UnlockableDeitySpells()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            foreach (DevoteeSpell GrantedSpell in Params.Owner.Deity.DevoteeBenefits.ListSpell)
            {
                Params.Owner.Combat.AddSpellToSpellList(_SpellListName, GrantedSpell.RelativePath);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SpellListName);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableDeitySpells { _SpellListName = _SpellListName };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableDeitySpells { _SpellListName = BR.ReadString() };
        }

        #region Properties

        [Category("Deity Spells")]
        [Description("Name of the list the spells are added to: a source of spells, such as Cleric Spellcasting, to add them to its spell list, or a list that Spell Slots unlockables are kept for.")]
        [DefaultValue("")]
        public string SpellListName
        {
            get
            {
                return _SpellListName;
            }

            set
            {
                _SpellListName = value;
            }
        }

        #endregion
    }
}
