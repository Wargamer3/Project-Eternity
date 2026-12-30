using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The battle form a polymorph spell gives the creatures it affects, from the effects of its Spell Cast moment: its AC, its attacks and their modifier and damage bonus,
    // its Speeds, size and reach, the skill it sets, and the actions it prevents, such as casting spells or manipulate actions.
    public sealed class BattleForm
    {
        // AC = this + the creature's level, when the form sets the AC. A form that doesn't, such as a plant, keeps the creature's own.
        public int ArmorClassBase;
        public bool SetsArmorClass = true;
        public int AttackModifier;
        public int DamageBonus;
        // The attribute of the attacks, for the creature's own attack modifier when it is higher.
        public PlayerCharacter.CharacterStats AttackAttribute;
        public bool DoublesDamageDice;
        public bool HasSize;
        // The companion whose form it is merges with the creature: they don't fight side by side anymore.
        public bool MergesCompanion;
        public CharacterAncestry.CharacterSizes Size;
        // The reach of the attacks when theirs is shorter. 0 keeps theirs.
        public int ReachFeet;
        // The skill the form sets, such as Athletics, and its modifier unless the creature's own is higher. Empty for none.
        public string SkillProficiency;
        public int SkillModifier;
        public bool AllowsSpellcasting;
        // The item bonus of a potency rune counts for its attacks, which use the numbers of the creature.
        public bool AllowsPotency;
        // Capabilities with one of these traits cannot be used in the form, such as manipulate actions.
        public readonly List<string> ListBlockedTraitPath;
        public int LandSpeedFeet;
        public int FlySpeedFeet;
        public readonly List<SpellUnarmedAttack> ListAttack;
        // The other skills the form changes.
        public readonly List<BattleFormSkill> ListSkill;

        public BattleForm()
        {
            ListSkill = new List<BattleFormSkill>();
            SkillProficiency = string.Empty;
            ListBlockedTraitPath = new List<string>();
            ListAttack = new List<SpellUnarmedAttack>();
        }
    }
}
