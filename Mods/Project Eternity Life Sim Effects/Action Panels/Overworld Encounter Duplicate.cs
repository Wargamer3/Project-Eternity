using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells one that duplicates others can stand in for, by rank. They are read behind the game, and listed once they all are.
    public sealed class ActionPanelOverworldEncounterDuplicate : OverworldEncounterMenu
    {
        private readonly SpellCastMenu CastMenu;
        private readonly CastableSpell DuplicatingSpell;
        private bool AreRanksListed;

        public ActionPanelOverworldEncounterDuplicate(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            SpellCastMenu CastMenu, CastableSpell DuplicatingSpell)
            : base("OverworldEncounterDuplicate", Owner, MapManager, Panels, Encounter, Character)
        {
            this.CastMenu = CastMenu;
            this.DuplicatingSpell = DuplicatingSpell;
        }

        public override void OnSelect()
        {
            LifeSimCharacterParams.SpellCatalog.Prepare();
            ListRanks();
        }

        private void ListRanks()
        {
            if (!LifeSimCharacterParams.SpellCatalog.IsRead())
            {
                return;
            }

            AreRanksListed = true;
            ClearChoices();
            SpellDuplication Duplication = DuplicatingSpell.GetDuplication();
            for (int R = Duplication.GetHighestRank(); R > 0; R--)
            {
                List<ActionPanel> ListSpellLine = new List<ActionPanel>();
                foreach (Spell OfferedSpell in Duplication.GetSpells(DuplicatingSpell, R))
                {
                    ListSpellLine.Add(new ActionPanelOverworldEncounterDuplicateSpell(Owner, MapManager, ListActionMenuChoice, Encounter, Character, CastMenu, DuplicatingSpell, OfferedSpell));
                }

                if (ListSpellLine.Count > 0)
                {
                    AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterChoiceGroup(Owner, MapManager, ListActionMenuChoice, Encounter, Character, "Rank " + R, ListSpellLine));
                }
            }

            KeepCursorReadable();
        }

        // The list leaves before the chosen panel is selected, as a list of choices does.
        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
                if (ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().OnSelect();
                }
            }
            else if (!AreRanksListed)
            {
                ListRanks();
            }
            else
            {
                NavigateThroughShownChoices();
                if (IsShownChoiceConfirmed())
                {
                    ActionPanel SelectedChoice = ListNextChoice[ActionMenuCursor];
                    RemoveFromPanelList(this);
                    AddToPanelListAndSelect(SelectedChoice);
                    MapManager.sndConfirm.Play();
                }
            }

            Owner.EndKeys();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterDuplicate(Owner, MapManager, ListActionMenuChoice, Encounter, Character, CastMenu, DuplicatingSpell);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Prompt = DuplicatingSpell.CastSpell.Name + "    Choose a rank";
            if (!AreRanksListed)
            {
                Prompt = LifeSimCharacterParams.SpellCatalog.GetReadingText();
            }

            TextHelper.DrawText(g, Prompt, new Vector2(40, 48), Color.LightGray);
            DrawShownChoices(g);
        }
    }
}
