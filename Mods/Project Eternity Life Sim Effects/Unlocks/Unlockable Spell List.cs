using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds spells to a named list: one that spell slots can be kept for, such as the curriculum of an arcane school or the heal spell of a healing font,
    // or the spell list of the source of spells the list is named after.
    public class UnlockableSpellList : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Spell List";

        private string _SpellListName = "";
        private string _SpellPaths = "";

        public UnlockableSpellList()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            foreach (string SpellPath in _SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.Owner.Combat.AddSpellToSpellList(_SpellListName, SpellPath);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SpellListName);
            BW.Write(_SpellPaths);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSpellList { _SpellListName = _SpellListName, _SpellPaths = _SpellPaths };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableSpellList { _SpellListName = BR.ReadString(), _SpellPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Spell List")]
        [Description("Name of the list, such as Curriculum. Spell Slots unlockables with this name hold only its spells. The name of a source, such as Cleric Spellcasting, adds the spells to its spell list.")]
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

        [Category("Spell List")]
        [Description("Paths of the spells relative to Life Sim/Spells, without the file extension, separated by |.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }

            set
            {
                _SpellPaths = value;
            }
        }

        #endregion
    }
}
