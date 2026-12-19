using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A source of spells, such as a class's spellcasting or the focus spells of a feat: the tradition and the attribute its spells use, and how it readies its slot spells.
    // Every source uses the same rank, from the character's Spell Attack and Spell DC proficiencies.
    public sealed class SpellcastingSource
    {
        // How the slot spells of the source are readied: cast from a repertoire with any slot of a rank they are known at,
        // or prepared in each slot during the daily preparations, from the spell list of the tradition or from the spells the character knows, such as a spellbook.
        public enum Preparations : byte { Spontaneous, FromTraditionList, FromKnownSpells }

        public readonly string Tradition;
        public readonly PlayerCharacter.CharacterStats Attribute;
        public readonly Preparations Preparation;
        // Traits a spell of the tradition list must not have to be prepared, such as Uncommon and Rare.
        public readonly List<string> ListExcludedTraitPath;

        public SpellcastingSource(string Tradition, PlayerCharacter.CharacterStats Attribute, Preparations Preparation, List<string> ListExcludedTraitPath)
        {
            this.Tradition = Tradition;
            this.Attribute = Attribute;
            this.Preparation = Preparation;
            this.ListExcludedTraitPath = ListExcludedTraitPath;
        }
    }
}
