using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells a prepared slot can hold. The chosen spell is prepared in the slot by the next daily preparations.
    public class ActionPanelPrepareSpellChoice : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "PrepareSpellChoice";
        // The spells shown at once around the cursor.
        private const int VisibleLineCount = 16;

        private readonly PlayerCharacter ActiveCharacter;
        private readonly PreparedSpellSlot ChosenSlot;
        private readonly List<Spell> ListPreparableSpell;
        private bool AreSpellsListed;

        public ActionPanelPrepareSpellChoice(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, PreparedSpellSlot ChosenSlot, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
            this.ChosenSlot = ChosenSlot;
            ListPreparableSpell = new List<Spell>();
        }

        public override void OnSelect()
        {
            AreSpellsListed = false;
            LifeSimCharacterParams.SpellCatalog.Prepare();
            ListSpells();
        }

        // The spells of a whole tradition are among every spell, still being read right after the world opens.
        private void ListSpells()
        {
            if (ActiveCharacter.Combat.PreparedSlots.PreparesWholeTradition() && !LifeSimCharacterParams.SpellCatalog.IsRead())
            {
                return;
            }

            AreSpellsListed = true;
            ListPreparableSpell.Clear();
            ListPreparableSpell.AddRange(ActiveCharacter.Combat.PreparedSlots.GetPreparableSpells(ChosenSlot));
            ActionMenuCursor = 0;
            for (int S = 0; S < ListPreparableSpell.Count; S++)
            {
                if (ListPreparableSpell[S].RelativePath == ChosenSlot.PlannedSpellPath)
                {
                    ActionMenuCursor = S;
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!AreSpellsListed)
            {
                ListSpells();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                if (ActionMenuCursor < ListPreparableSpell.Count)
                {
                    ActiveCharacter.Combat.PreparedSlots.PlanSpell(ChosenSlot, ListPreparableSpell[ActionMenuCursor].RelativePath);
                    RemoveFromPanelList(this);
                }
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListPreparableSpell.Count)
            {
                ActionMenuCursor++;
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPrepareSpellChoice(Owner, ActiveCharacter, ChosenSlot, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelViewCharacter.DrawHeader(g, ActiveCharacter);
            ActionPanelViewCharacter.DrawLeftPart(g, ActiveCharacter);

            string Title = "Prepare a cantrip";
            if (ChosenSlot.Rank > 0)
            {
                Title = "Prepare a spell of " + LifeSimCharacterParams.Rules.GetSpellRankText(ChosenSlot.Rank) + " or lower";
            }

            if (!AreSpellsListed)
            {
                List<string> ListReadingLine = new List<string>();
                ListReadingLine.Add(LifeSimCharacterParams.SpellCatalog.GetReadingText());
                ActionPanelViewCharacter.DrawLines(g, 200, 30, 600, Title, ListReadingLine);
                return;
            }

            int FirstLine = ActionMenuCursor - VisibleLineCount / 2;
            if (FirstLine + VisibleLineCount > ListPreparableSpell.Count)
            {
                FirstLine = ListPreparableSpell.Count - VisibleLineCount;
            }

            if (FirstLine < 0)
            {
                FirstLine = 0;
            }

            List<string> ListSpellLine = new List<string>();
            for (int S = FirstLine; S < ListPreparableSpell.Count && S < FirstLine + VisibleLineCount; S++)
            {
                string Line = ListPreparableSpell[S].Name;
                if (ChosenSlot.Rank > 0)
                {
                    Line += " (" + LifeSimCharacterParams.Rules.GetSpellRankText(ListPreparableSpell[S].Rank) + ")";
                }

                if (!ListPreparableSpell[S].HasSkills())
                {
                    Line += " - no effect yet";
                }

                if (S == ActionMenuCursor)
                {
                    Line = "> " + Line;
                }

                ListSpellLine.Add(Line);
            }

            ActionPanelViewCharacter.DrawLines(g, 200, 30, 600, Title + " (" + (ActionMenuCursor + 1) + "/" + ListPreparableSpell.Count + ")", ListSpellLine);
        }
    }
}
