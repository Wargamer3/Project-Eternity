using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// An effect creatures attempt a saving throw against, as the reactions to the save read it: the creature it comes from, its name and traits, the conditions it can
    /// give, whether it has both a critical success and a critical failure outcome, whether it damages an area, the creatures it targets, and its incapacitation.
    /// A spell's effect also carries the spell (TriggeringSpell) and its outcome rules. Each creature it reaches saves in turn, and the reactions used against it
    /// hold for all of them (SaveReactions).
    /// </summary>
    public sealed class SaveEffect
    {
        // The creature the effect comes from. Null for an effect without one.
        public readonly PlayerCharacter Source;
        public readonly string EffectName;
        public readonly IReadOnlyList<string> ListTraitPath;
        // The names of the conditions the effect gives at some degree, as Frightened or Enfeebled.
        public readonly List<string> ListConditionName;
        public readonly bool HasAllDegrees;
        public readonly bool DamagesArea;
        // The save is a basic save, which divides the effect's damage by its degree.
        public bool HasBasicSave;
        // The affliction the save keeps away, or that the creature has already. Empty for an effect without one.
        public string AfflictionPath;
        // The circumstance bonus it gives to the saves against it, as a charm on a creature that is being threatened.
        public int CircumstanceBonus;
        // The types of the damage the effect deals, as Fire. Empty for an effect without damage.
        public readonly List<string> ListDamageType;
        // The creatures the effect targets, as every creature in its area.
        public readonly List<PlayerCharacter> ListTarget;
        // The highest level the effect's incapacitation holds, 0 for none: twice the rank of a spell, or the level of an item. A creature above it uses the outcome
        // one degree better.
        public readonly int IncapacitationLevel;
        // The spell, for an effect that is one. Null otherwise.
        public readonly TriggeringSpell Spell;
        // The rules of the spell's outcome, which read the creature's traits, as a worse save for the undead. Null for an effect that isn't a spell.
        public readonly SpellOutcomeRules Outcome;
        // The effect can be applied to a creature other than the one that saved, as a fireball taken by a champion in an ally's place: the game applies it
        // to each creature its save names (DefensiveSave.GetAffectedCreature and GetSharingCreatures).
        public readonly bool IsTransferable;
        // The reactions to the effect's damage, which a reaction to the save adds to, as a barrier that reduces it. Null for an effect without damage.
        public readonly DamageReactions DamageReactions;
        public readonly SaveReactions Reactions;

        public SaveEffect(PlayerCharacter Source, string EffectName, IReadOnlyList<string> ListTraitPath, List<string> ListConditionName, bool HasAllDegrees, bool DamagesArea,
            List<PlayerCharacter> ListTarget, int IncapacitationLevel, TriggeringSpell Spell, SpellOutcomeRules Outcome, bool IsTransferable, DamageReactions DamageReactions)
        {
            this.Source = Source;
            this.EffectName = EffectName;
            this.ListTraitPath = ListTraitPath;
            this.ListConditionName = ListConditionName;
            this.HasAllDegrees = HasAllDegrees;
            this.DamagesArea = DamagesArea;
            this.ListTarget = ListTarget;
            this.IncapacitationLevel = IncapacitationLevel;
            this.Spell = Spell;
            this.Outcome = Outcome;
            this.IsTransferable = IsTransferable;
            this.DamageReactions = DamageReactions;
            ListDamageType = new List<string>();
            AfflictionPath = string.Empty;
            Reactions = new SaveReactions();
        }

        // An effect of a creature that targets one creature and isn't a spell, as a roar or a stunning blow, applied by its own code to the creature that saved.
        public SaveEffect(PlayerCharacter Source, string EffectName, IReadOnlyList<string> ListTraitPath, List<string> ListConditionName, bool HasAllDegrees, PlayerCharacter Target)
            : this(Source, EffectName, ListTraitPath, ListConditionName, HasAllDegrees, false, CreateList(Target), 0, null, null, false, null)
        {
        }

        private static List<PlayerCharacter> CreateList(PlayerCharacter Target)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            return ListTarget;
        }

        // True when the effect has the trait, compared by name, as Poison for Pathfinder 2e/Traits/Poison [2ab6edf238] or for an affliction of that kind.
        public bool HasTrait(string TraitPath)
        {
            return HasTraitName(ListTraitPath, TraitPath);
        }

        public static bool HasTraitName(IReadOnlyList<string> ListTraitPath, string TraitPath)
        {
            string TraitName = GetTraitName(TraitPath);
            foreach (string EffectTraitPath in ListTraitPath)
            {
                if (string.Equals(GetTraitName(EffectTraitPath), TraitName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // The name of a trait from its path: what follows the last folder, without the key in brackets that tells same-named traits apart.
        public static string GetTraitName(string TraitPath)
        {
            string TraitName = TraitPath.Substring(TraitPath.LastIndexOf('/') + 1).Trim();
            int KeyIndex = TraitName.IndexOf(" [");
            if (KeyIndex >= 0)
            {
                TraitName = TraitName.Substring(0, KeyIndex);
            }

            return TraitName;
        }

        // The degree once the effect's own rules changed it for the creature: the degrees the spell adds or takes for every creature, as one cast with a single action,
        // one worse for a creature with a trait the spell is worse against, then one better
        // when its incapacitation doesn't hold a creature of its level, counted with the levels reactions add, and at least the success a spell keeps for it.
        public StrikeDegree AdjustDegree(PlayerCharacter Creature, StrikeDegree Degree, int IncapacitationLevels)
        {
            if (Outcome != null)
            {
                Degree = Outcome.ChangeSaveDegree(Creature, Degree);
            }

            if (IncapacitationLevel > 0 && Creature.Level + IncapacitationLevels > IncapacitationLevel)
            {
                Degree = PracticeMath.Improve(Degree);
            }

            if (Outcome != null)
            {
                Degree = Outcome.KeepSaveSuccess(Creature, Degree);
            }

            return Degree;
        }
    }
}
