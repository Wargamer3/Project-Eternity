using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell asks its user to name once its target is chosen (SpellNaming), added by the effects of the Spell Cast moment: an action of the target, creatures, or both.
    public sealed class SpellNamingRules
    {
        public enum NamedCreatures : byte { SpellUserOrAlly, Ally, Anyone, Enemy }

        public bool NamesAction;
        // A Strike and a Stride, which every creature takes, are among the actions offered.
        public bool OffersStrikeAndStride;
        // Casting a spell, whatever it is, is one of the actions offered.
        public bool OffersAnySpell;
        // How many creatures its user can name. 0 for a spell that names none.
        public int MaxCreatures;
        // Its user can name fewer than one, as allies it may have none of.
        public bool CanNameNoCreature;
        public NamedCreatures NamedCreature;
        // How far from its user they can be. 0 for any distance.
        public int CreatureRangeFeet;
        // Its user and its target must both see them.
        public bool SeenByBoth;
        // Its user is named besides those it chooses.
        public bool NamesSpellUser;

        public void Clear()
        {
            NamesAction = false;
            OffersStrikeAndStride = false;
            OffersAnySpell = false;
            MaxCreatures = 0;
            CanNameNoCreature = false;
            NamedCreature = NamedCreatures.SpellUserOrAlly;
            CreatureRangeFeet = 0;
            SeenByBoth = false;
            NamesSpellUser = false;
        }

        public bool IsRequested()
        {
            return NamesAction || MaxCreatures > 0 || NamesSpellUser;
        }

        // The actions its user can name for the target: those every creature takes, then the others it used in this fight.
        public List<NamedAction> GetActionChoices(PlayerCharacter Target)
        {
            List<NamedAction> ListChoice = new List<NamedAction>();
            if (OffersStrikeAndStride)
            {
                ListChoice.Add(NamedAction.CreateStrike());
                ListChoice.Add(NamedAction.CreateStride());
            }

            if (OffersAnySpell)
            {
                ListChoice.Add(NamedAction.CreateAnySpell());
            }

            foreach (UsedAction SeenAction in Target.Combat.ActionHistory.ListUsedAction)
            {
                NamedAction.Kinds SeenKind = SeenAction.Action.Kind;
                if (SeenKind == NamedAction.Kinds.OneSpell || SeenKind == NamedAction.Kinds.Other)
                {
                    ListChoice.Add(SeenAction.Action);
                }
            }

            return ListChoice;
        }

        // The creatures its user can name for the target, its user first.
        public List<PlayerCharacter> GetCreatureChoices(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target)
        {
            List<PlayerCharacter> ListChoice = new List<PlayerCharacter>();
            bool NamesItsUser = NamedCreature == NamedCreatures.SpellUserOrAlly || NamedCreature == NamedCreatures.Anyone;
            if (NamesItsUser && SpellUser != Target && CanBeSeen(Fight, SpellUser, SpellUser, Target))
            {
                ListChoice.Add(SpellUser);
            }

            foreach (PlayerCharacter Body in Fight.Bodies)
            {
                if (Body == SpellUser || Body == Target || Body.CurrentHP <= 0 || !HasNamedRelation(Fight, SpellUser, Body))
                {
                    continue;
                }

                bool IsNearEnough = CreatureRangeFeet == 0 || OverworldEncounter.IsWithinRange(SpellUser, Body, CreatureRangeFeet);
                if (IsNearEnough && CanBeSeen(Fight, Body, SpellUser, Target))
                {
                    ListChoice.Add(Body);
                }
            }

            return ListChoice;
        }

        private bool HasNamedRelation(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            switch (NamedCreature)
            {
                case NamedCreatures.Anyone:
                    return true;

                case NamedCreatures.Enemy:
                    return Fight.Relations.IsEnemy(SpellUser, Creature);

                default:
                    return Fight.Relations.IsAllied(SpellUser, Creature);
            }
        }

        private bool CanBeSeen(Skirmish Fight, PlayerCharacter Creature, PlayerCharacter SpellUser, PlayerCharacter Target)
        {
            if (!SeenByBoth)
            {
                return true;
            }

            return (Creature == SpellUser || Sees(Fight, SpellUser, Creature)) && Sees(Fight, Target, Creature);
        }

        private static bool Sees(Skirmish Fight, PlayerCharacter Watcher, PlayerCharacter Creature)
        {
            return EncounterSight.GetFlatCheckDifficulty(Fight, Watcher, Creature, true) < EncounterSight.HiddenDifficulty;
        }

        // The naming its user makes of what it chose.
        public SpellNaming CreateNaming(PlayerCharacter SpellUser, NamedAction ChosenAction, List<PlayerCharacter> ListChosenCreature)
        {
            SpellNaming Naming = new SpellNaming(ChosenAction, ListChosenCreature);
            if (NamesSpellUser)
            {
                Naming.ListCreature.Add(SpellUser);
            }

            return Naming;
        }
    }
}
