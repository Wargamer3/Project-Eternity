using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells of the character: those it knows from each source, the staff its daily preparations prepare, and for a prepared caster the slot it puts into the staff,
    // the spell prepared in each slot today and the one its next daily preparations prepare. Choosing a slot opens the spells it can hold;
    // choosing the staff or the slot for the staff goes to the next option.
    public class ActionPanelViewCharacterSpells : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ViewCharacterSpells";

        private readonly PlayerCharacter ActiveCharacter;
        private readonly List<PreparedSpellSlot> ListPreparedSlot;
        private readonly List<Item> ListStaff;

        public ActionPanelViewCharacterSpells(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
            ListPreparedSlot = new List<PreparedSpellSlot>();
            ListStaff = new List<Item>();
        }

        public override void OnSelect()
        {
            ListPreparedSlot.Clear();
            ListPreparedSlot.AddRange(ActiveCharacter.Combat.PreparedSlots.GetSlots());
            ListStaff.Clear();
            ListStaff.AddRange(ActiveCharacter.Inventory.GetStaves());
            if (ActionMenuCursor >= GetLineCount())
            {
                ActionMenuCursor = 0;
            }
        }

        // The lines the cursor goes over: the staff, the slot for the staff, then the prepared slots.
        private int GetStaffLineCount()
        {
            if (ListStaff.Count == 0)
            {
                return 0;
            }

            if (ActiveCharacter.Combat.PreparedSlots.PreparesSlotSpells())
            {
                return 2;
            }

            return 1;
        }

        private int GetLineCount()
        {
            return GetStaffLineCount() + ListPreparedSlot.Count;
        }

        // The staff after the one chosen, or the first one.
        private void ChooseNextStaff()
        {
            int ChosenIndex = -1;
            for (int S = 0; S < ListStaff.Count; S++)
            {
                if (ListStaff[S].IsChosenForPreparation)
                {
                    ChosenIndex = S;
                }
            }

            ActiveCharacter.Inventory.ChooseStaffForPreparation(ListStaff[(ChosenIndex + 1) % ListStaff.Count]);
        }

        // The slot rank put into the staff goes up to the highest rank of the character's slots, then back to none.
        private void ChooseNextStaffChargeRank()
        {
            PreparedSpells PreparedSlots = ActiveCharacter.Combat.PreparedSlots;
            PreparedSlots.StaffChargeRank++;
            if (PreparedSlots.StaffChargeRank > ActiveCharacter.Combat.GetHighestDailySpellSlotRank())
            {
                PreparedSlots.StaffChargeRank = 0;
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                if (ActionMenuCursor == 0 && GetStaffLineCount() > 0)
                {
                    ChooseNextStaff();
                }
                else if (ActionMenuCursor == 1 && GetStaffLineCount() > 1)
                {
                    ChooseNextStaffChargeRank();
                }
                else if (ActionMenuCursor < GetLineCount())
                {
                    AddToPanelListAndSelect(new ActionPanelPrepareSpellChoice(Owner, ActiveCharacter, ListPreparedSlot[ActionMenuCursor - GetStaffLineCount()], MapManager, ListActionMenuChoice));
                }
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < GetLineCount())
            {
                ActionMenuCursor++;
            }
            else if (ActiveInputManager.InputLeftPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacterFeats(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacterBiography(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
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
            return new ActionPanelViewCharacterSpells(Owner, ActiveCharacter, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelViewCharacter.DrawHeader(g, ActiveCharacter);
            ActionPanelViewCharacter.DrawLeftPart(g, ActiveCharacter);

            int MenuWidth = 600;
            int MenuX = 200;
            int MenuY = 30;
            List<string> ListKnownLine = new List<string>();
            foreach (KnownSpell OwnedSpell in ActiveCharacter.Spells.GetSpells())
            {
                ListKnownLine.Add(GetKnownSpellLine(OwnedSpell));
            }

            if (ActiveCharacter.Combat.Focus.Capacity > 0)
            {
                ListKnownLine.Add("Focus " + ActiveCharacter.Combat.Focus.Points + "/" + ActiveCharacter.Combat.Focus.Capacity);
            }

            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Known Spells", ListKnownLine);
            if (GetStaffLineCount() > 0)
            {
                List<string> ListStaffLine = new List<string>();
                string StaffName = "-";
                foreach (Item CarriedStaff in ListStaff)
                {
                    if (CarriedStaff.IsChosenForPreparation)
                    {
                        StaffName = CarriedStaff.GetDisplayName();
                    }
                }

                ListStaffLine.Add(GetCursorMark(0) + "Staff to prepare: " + StaffName);
                if (GetStaffLineCount() > 1)
                {
                    string SlotText = "none";
                    if (ActiveCharacter.Combat.PreparedSlots.StaffChargeRank > 0)
                    {
                        SlotText = LifeSimCharacterParams.Rules.GetSpellRankText(ActiveCharacter.Combat.PreparedSlots.StaffChargeRank);
                    }

                    ListStaffLine.Add(GetCursorMark(1) + "Slot put into the staff: " + SlotText);
                }

                MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Staff (next daily preparations)", ListStaffLine);
            }

            if (ListPreparedSlot.Count == 0)
            {
                return;
            }

            List<string> ListSlotLine = new List<string>();
            for (int S = 0; S < ListPreparedSlot.Count; S++)
            {
                ListSlotLine.Add(GetCursorMark(S + GetStaffLineCount()) + GetSlotLine(ListPreparedSlot[S]));
            }

            ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Prepared Spells", ListSlotLine);
        }

        private string GetCursorMark(int Line)
        {
            if (Line == ActionMenuCursor)
            {
                return "> ";
            }

            return string.Empty;
        }

        private static string GetKnownSpellLine(KnownSpell OwnedSpell)
        {
            string Line = OwnedSpell.LearnedSpell.Name;
            if (OwnedSpell.ListKnownRank.Count > 0)
            {
                Line += " (" + LifeSimCharacterParams.Rules.SpellRankName + " " + string.Join(", ", OwnedSpell.ListKnownRank) + ")";
            }

            if (OwnedSpell.IsSignature)
            {
                Line += " signature";
            }

            if (OwnedSpell.InnateRules != null)
            {
                Line += " (" + OwnedSpell.InnateRules.PoolName + ", " + LifeSimCharacterParams.Rules.SpellRankName + " " + OwnedSpell.InnateRank + ")";
            }

            if (OwnedSpell.SourceName.Length > 0)
            {
                Line += " - " + OwnedSpell.SourceName;
            }

            return Line;
        }

        private static string GetSlotLine(PreparedSpellSlot ActiveSlot)
        {
            string Line = LifeSimCharacterParams.Rules.CantripName + ": ";
            if (ActiveSlot.Rank > 0)
            {
                Line = LifeSimCharacterParams.Rules.GetSpellRankText(ActiveSlot.Rank) + ": ";
            }

            Line += GetSpellName(ActiveSlot.SpellPath);
            if (ActiveSlot.IsSpent)
            {
                Line += " (spent)";
            }

            if (ActiveSlot.PlannedSpellPath != ActiveSlot.SpellPath)
            {
                Line += ", next: " + GetSpellName(ActiveSlot.PlannedSpellPath);
            }

            return Line;
        }

        internal static string GetSpellName(string SpellPath)
        {
            if (SpellPath.Length == 0)
            {
                return "-";
            }

            Spell NamedSpell = LifeSimCharacterParams.SpellCatalog.GetSpell(SpellPath);
            if (NamedSpell == null)
            {
                return SpellPath;
            }

            return NamedSpell.Name;
        }
    }
}
