using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character can have among its shortcuts in a fight, and the order they go in for a player who never chose.
    public sealed class ShortcutChoices
    {
        private const string AttackTraitName = "Attack";
        private const string MentalTraitName = "Mental";
        // The actions every creature has that make sense without a turn: those against a foe, except the ones a dodge or a blow already does.
        private static readonly HashSet<string> SetLeftOutEffectName = new HashSet<string> { "Encounter Escape", "Encounter Barrier Strike" };

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Character;

        public ShortcutChoices(OverworldEncounter Encounter, PlayerCharacter Character)
        {
            this.Encounter = Encounter;
            this.Character = Character;
        }

        // What can be put in a slot: what is the character's own, then what it carries, as a potion, and the actions against a foe every creature has.
        public List<CharacterCapability> GetOfferedCapabilities()
        {
            List<CharacterCapability> ListOfferedCapability = new List<CharacterCapability>(Character.GetEncounterCapabilities());
            foreach (CharacterCapability KnownCapability in Encounter.GetCapabilitiesInEncounter(Character))
            {
                bool IsOffered = KnownCapability.SourceItem != null || IsSharedShortcut(KnownCapability);
                if (IsOffered && !Contains(ListOfferedCapability, KnownCapability))
                {
                    ListOfferedCapability.Add(KnownCapability);
                }
            }

            return ListOfferedCapability;
        }

        private static bool Contains(List<CharacterCapability> ListCapability, CharacterCapability KnownCapability)
        {
            foreach (CharacterCapability ListedCapability in ListCapability)
            {
                if (ActionShortcuts.GetKey(ListedCapability) == ActionShortcuts.GetKey(KnownCapability))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSharedShortcut(CharacterCapability SharedCapability)
        {
            foreach (ActionEffect SharedEffect in SharedCapability.ListActionEffect)
            {
                if (SetLeftOutEffectName.Contains(SharedEffect.EffectTypeName))
                {
                    return false;
                }
            }

            return SaveEffect.HasTraitName(SharedCapability.ListTraitsRelativePath, AttackTraitName) || SaveEffect.HasTraitName(SharedCapability.ListTraitsRelativePath, MentalTraitName);
        }

        // What hurts a foe comes first, then what helps an ally, then the rest, the spells of the highest ranks before the others.
        public List<CharacterCapability> GetDefaultOrder(List<CharacterCapability> ListOfferedCapability)
        {
            List<CharacterCapability> ListHarmful = new List<CharacterCapability>();
            List<CharacterCapability> ListHelpful = new List<CharacterCapability>();
            List<CharacterCapability> ListOther = new List<CharacterCapability>();
            foreach (CharacterCapability OfferedCapability in ListOfferedCapability)
            {
                if (IsHarmful(OfferedCapability))
                {
                    ListHarmful.Add(OfferedCapability);
                }
                else if (ActionAim.GetHelpedAlly(Encounter, Character, OfferedCapability) != null)
                {
                    ListHelpful.Add(OfferedCapability);
                }
                else
                {
                    int Place = 0;
                    while (Place < ListOther.Count && GetSpellRank(ListOther[Place]) >= GetSpellRank(OfferedCapability))
                    {
                        Place++;
                    }

                    ListOther.Insert(Place, OfferedCapability);
                }
            }

            ListHarmful.AddRange(ListHelpful);
            ListHarmful.AddRange(ListOther);
            return ListHarmful;
        }

        private int GetSpellRank(CharacterCapability OfferedCapability)
        {
            Spell OfferedSpell = ActionAim.GetSpell(Character, OfferedCapability);
            if (OfferedSpell == null)
            {
                return 0;
            }

            return OfferedSpell.Rank;
        }

        // A spell that hurts or that its target defends against, however far the foes are now, or what would hurt the nearest one.
        private bool IsHarmful(CharacterCapability OfferedCapability)
        {
            if (ActionAim.IsHarmfulSpell(Character, OfferedCapability) || ActionAim.IsDamagingSpell(Character, OfferedCapability))
            {
                return true;
            }

            PlayerCharacter NearestFoe = Encounter.Fight.NearestHostile(Character);
            return NearestFoe != null && ActionAim.GetWorth(Character, OfferedCapability, NearestFoe) > ActionAim.AimedWorth;
        }
    }
}
