using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ResidentInspector
    {
        internal enum Pages { Roster, Sheet, Inventory, Skills, Feats, Actions, Biography }

        internal readonly struct Entry
        {
            internal readonly string Text;
            internal readonly bool Heading;
            internal readonly InventoryRowAction Gear;
            internal readonly CharacterCapability Capability;

            internal Entry(string Text, bool Heading = false, InventoryRowAction Gear = null, CharacterCapability Capability = null)
            {
                this.Text = Text;
                this.Heading = Heading;
                this.Gear = Gear;
                this.Capability = Capability;
            }

            internal bool IsButton()
            {
                return Gear != null || Capability != null;
            }
        }

        internal readonly List<Entry> ListRows;
        readonly List<ItemInfo> ListCarried;
        readonly List<CharacterCapability> ListCapabilities;
        // The world editor lists gear to give beside its inspector; the dungeon tools have no such list.
        readonly bool OffersGearCatalog;
        PlayerCharacter Subject;
        internal Pages Page;
        internal int First;
        internal int Visible;

        internal ResidentInspector(bool OffersGearCatalog)
        {
            this.OffersGearCatalog = OffersGearCatalog;
            ListRows = new List<Entry>();
            ListCarried = new List<ItemInfo>();
            ListCapabilities = new List<CharacterCapability>();
        }

        internal void Show(PlayerCharacter Character, Pages Page)
        {
            this.Page = Page;
            Subject = Character;
            First = 0;
            ListRows.Clear();
            ListCapabilities.Clear();
            if (Page == Pages.Actions)
            {
                ActionPanelViewCharacterActions.CopyMenuActions(Character, ListCapabilities);
            }
        }

        internal void Read(PlayerCharacter Character, long Funds, int Width)
        {
            if (Subject != Character)
            {
                Show(Character, Page);
            }
            ListRows.Clear();
            switch (Page)
            {
                case Pages.Sheet:
                    Sheet(Character);
                    break;

                case Pages.Inventory:
                    Inventory(Character, Funds);
                    break;

                case Pages.Skills:
                    Skills(Character);
                    break;

                case Pages.Feats:
                    if (Character.Class != null)
                    {
                        Traits("Class features", Character.Class.ListTraits);
                    }
                    if (Character.Ancestry != null)
                    {
                        Traits("Ancestry", Character.Ancestry.ListTraits);
                    }
                    if (Character.Heritage != null)
                    {
                        Traits("Heritage", Character.Heritage.ListTraits);
                    }
                    if (Character.Background != null)
                    {
                        Traits("Background", Character.Background.ListTraits);
                    }
                    Traits("Combat traits", Character.Combat.ListCombatTrait);
                    Feats(Character.ListFeat);
                    break;

                case Pages.Actions:
                    if (Character.Combat.ListWeapon != null)
                    {
                        foreach (Weapon Held in Character.Combat.ListWeapon)
                        {
                            if (Held != null)
                            {
                                Line(ActionPanelViewCharacterActions.WeaponLine(Held));
                            }
                        }
                    }
                    if (Character.Combat.Focus.Capacity > 0)
                    {
                        Line("Focus  " + Character.Combat.Focus.Points + "/" + Character.Combat.Focus.Capacity);
                    }
                    foreach (CharacterCapability Capability in ListCapabilities)
                    {
                        ListRows.Add(new Entry(Capability.Name, false, null, Capability));
                    }
                    break;

                case Pages.Biography:
                    Line("Age  " + Character.Age + "     Sex  " + Character.CharacterSex);
                    if (Character.Ancestry != null)
                    {
                        Line("Size  " + Character.CreatureSize.GetSize());
                    }
                    string Story = Character.Description;
                    if (string.IsNullOrWhiteSpace(Story) && Character.Background != null)
                    {
                        Story = Character.Background.Description;
                    }
                    if (!string.IsNullOrWhiteSpace(Story))
                    {
                        Title("Backstory");
                        Paragraph(Story, Width);
                    }
                    break;
            }
            if (ListRows.Count == 0)
            {
                Line("None");
            }
        }

        internal bool RowOpensGearCatalog(int Index)
        {
            return Index >= 0 && Index < ListRows.Count && ListRows[Index].Gear != null && ListRows[Index].Gear.Action == InventoryRowAction.Actions.BrowseGear;
        }

        // Applies the row's button and returns what happened, empty when it says nothing.
        internal string Use(PlayerCharacter Character, int Index)
        {
            if (Character == null || Subject != Character || Index < 0 || Index >= ListRows.Count)
            {
                return "";
            }
            Entry Row = ListRows[Index];
            if (Row.Gear != null)
            {
                return Row.Gear.Apply(Character);
            }
            if (Row.Capability != null)
            {
                ActionPanelViewCharacterActions.UseMenuAction(Character, Row.Capability);
            }
            return "";
        }

        void Sheet(PlayerCharacter Character)
        {
            Line("HP  " + Character.CurrentHP + " / " + Character.MaxHP + "     Temp  " + Character.BonusHP);
            Line("Armor class  " + (Character.Combat.GetArmorClass() - Character.Combat.StatusPenalty("AC")));
            Title("Attribute modifiers");
            AttributeNames ShownNames = LifeSimCharacterParams.Rules.AttributeNames;
            Line(ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.STR) + "  " + Character.STR + "      " + ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.DEX) + "  "
                + Character.DEX + "      " + ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.CON) + "  " + Character.CON);
            Line(ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.INT) + "  " + Character.INT + "      " + ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.WIS) + "  "
                + Character.WIS + "      " + ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.CHA) + "  " + Character.CHA);
            Title("Perception and saves");
            Line("Perception  " + (Character.Combat.Perception - Character.Combat.StatusPenalty("Perception")));
            Save("Fortitude", Character.Combat.Fortitude, Character);
            Save("Reflex", Character.Combat.Reflex, Character);
            Save("Will", Character.Combat.Will, Character);
            Line("Land speed  " + Character.Combat.GetSpeedFeet() + " ft");
            Title("Profile");
            if (Character.Class != null)
            {
                Line("Class  " + Character.Class.Name);
            }
            if (Character.Ancestry != null)
            {
                Line("Ancestry  " + Character.Ancestry.Name);
                foreach (Language Spoken in Character.Ancestry.ListLanguage)
                {
                    Line("Language  " + Spoken.Name);
                }
            }
            if (Character.Heritage != null)
            {
                Line("Heritage  " + Character.Heritage.Name);
            }
            if (Character.Background != null)
            {
                Line("Background  " + Character.Background.Name);
            }
            if (Character.Deity != null)
            {
                Line("Deity  " + Character.Deity.Name);
            }
        }

        void Save(string Name, int Value, PlayerCharacter Character)
        {
            Line(Name + "  " + (Value - Math.Max(Character.Combat.StatusPenalty(Name), Character.Combat.StatusPenalty("Save"))));
        }

        void Inventory(PlayerCharacter Character, long Funds)
        {
            CharacterInventory Gear = Character.Inventory;
            Line("Carried coins  " + Gear.GetCarriedCoins());
            Button("Add " + InventoryRowAction.CoinStep + " coins", InventoryRowAction.Actions.AddCoins, null, null);
            Button("Remove " + InventoryRowAction.CoinStep + " coins", InventoryRowAction.Actions.RemoveCoins, null, null);
            Line("Household funds  " + Funds);
            Line("Bulk  " + Gear.GetCarriedBulk() + " / " + Gear.GetMaximumBulk());
            Line("Unencumbered up to  " + Gear.GetEncumbranceLimit());
            if (Gear.IsEncumbered())
            {
                Line("Encumbered (Clumsy 1)");
            }
            if (OffersGearCatalog)
            {
                Button("Give gear from the list...", InventoryRowAction.Actions.BrowseGear, null, null);
            }

            Title("Weapons");
            int Start = ListRows.Count;
            foreach (Weapon CarriedWeapon in GetCarriedWeapons(Character))
            {
                if (CarriedWeapon == Character.Combat.Weapon)
                {
                    Line(CarriedWeapon.Name + "  (main hand)");
                }
                else
                {
                    string Place = "  (carried)";
                    if (CarriedWeapon == Character.Combat.OtherWeapon)
                    {
                        Place = "  (other hand)";
                    }
                    Line(CarriedWeapon.Name + Place);
                    Button("   Wield in main hand", InventoryRowAction.Actions.WieldWeapon, null, CarriedWeapon);
                }
                Button("   Remove " + CarriedWeapon.Name, InventoryRowAction.Actions.RemoveWeapon, null, CarriedWeapon);
            }
            if (ListRows.Count == Start)
            {
                Line("None");
            }

            Title("Armor and shield");
            Start = ListRows.Count;
            if (Character.Combat.WornArmor != null)
            {
                Line(Character.Combat.WornArmor.Name + "  (worn)");
                Button("   Remove " + Character.Combat.WornArmor.Name, InventoryRowAction.Actions.RemoveArmor, null, null);
            }
            if (Character.Combat.HasShield)
            {
                string ShieldName = "Shield";
                if (Character.Combat.HeldShield != null)
                {
                    ShieldName = Character.Combat.HeldShield.Name;
                }
                Line(ShieldName + "  (held)");
                Button("   Remove " + ShieldName, InventoryRowAction.Actions.RemoveShield, null, null);
            }
            if (ListRows.Count == Start)
            {
                Line("None");
            }

            Title("Items");
            Start = ListRows.Count;
            Gear.CopyCarried(ListCarried);
            foreach (ItemInfo Stack in ListCarried)
            {
                Item Owned = Stack.OwnedItem;
                string Name = Owned.GetDisplayName() + " x" + Stack.QuantityOwned;
                bool Wearable = !string.IsNullOrEmpty(Owned.GetWearSlot());
                if (Gear.IsWorn(Owned))
                {
                    Name += "  (one worn)";
                }
                Line(Name);
                if (Wearable && Gear.IsWorn(Owned))
                {
                    Button("   Take off", InventoryRowAction.Actions.ToggleWorn, Owned, null);
                }
                else if (Wearable)
                {
                    Button("   Wear", InventoryRowAction.Actions.ToggleWorn, Owned, null);
                }
                Button("   Add one", InventoryRowAction.Actions.AddOne, Owned, null);
                Button("   Remove one", InventoryRowAction.Actions.RemoveOne, Owned, null);
                if (Stack.QuantityOwned > 1)
                {
                    Button("   Remove all", InventoryRowAction.Actions.RemoveItem, Owned, null);
                }
            }
            if (ListRows.Count == Start)
            {
                Line("None");
            }
        }

        // The carried weapons, with those in hand even when the carried list misses them, as the character save writes them.
        static List<Weapon> GetCarriedWeapons(PlayerCharacter Character)
        {
            List<Weapon> ListCarriedWeapon = new List<Weapon>();
            if (Character.Combat.ListWeapon != null)
            {
                foreach (Weapon CarriedWeapon in Character.Combat.ListWeapon)
                {
                    if (CarriedWeapon != null && !ListCarriedWeapon.Contains(CarriedWeapon))
                    {
                        ListCarriedWeapon.Add(CarriedWeapon);
                    }
                }
            }
            if (Character.Combat.Weapon != null && !ListCarriedWeapon.Contains(Character.Combat.Weapon))
            {
                ListCarriedWeapon.Add(Character.Combat.Weapon);
            }
            if (Character.Combat.OtherWeapon != null && !ListCarriedWeapon.Contains(Character.Combat.OtherWeapon))
            {
                ListCarriedWeapon.Add(Character.Combat.OtherWeapon);
            }

            return ListCarriedWeapon;
        }

        void Skills(PlayerCharacter Character)
        {
            if (Character.DicProficiencyLevelByName != null)
            {
                foreach (KeyValuePair<string, ProficiencyLink> Pair in Character.DicProficiencyLevelByName)
                {
                    string Name = Pair.Key;
                    ProficiencyLink Link = Pair.Value;
                    if (Link != null)
                    {
                        Name += "   " + Link.ProficiencyRank;
                        if (Link.LinkedProficiency != null)
                        {
                            Name += "   " + Link.GetValue(Character);
                        }
                    }
                    Line(Name);
                }
            }
            if (Character.DicSkillByName == null)
            {
                return;
            }
            foreach (KeyValuePair<string, CharacterSkill> Pair in Character.DicSkillByName)
            {
                if (Pair.Value != null && (Character.DicProficiencyLevelByName == null || !Character.DicProficiencyLevelByName.ContainsKey(Pair.Key)))
                {
                    Line(Pair.Value.Name + "   " + Pair.Value.Level);
                }
            }
        }

        void Feats(List<Feat> ListFeat)
        {
            if (ListFeat.Count == 0)
            {
                return;
            }

            Title("Feats");
            foreach (Feat OwnedFeat in ListFeat)
            {
                Line(OwnedFeat.Name + "   " + OwnedFeat.Level);
            }
        }

        void Traits(string Heading, List<Trait> ListTraits)
        {
            if (ListTraits == null || ListTraits.Count == 0)
            {
                return;
            }
            Title(Heading);
            foreach (Trait Feature in ListTraits)
            {
                if (Feature != null)
                {
                    Line(Feature.Name);
                }
            }
        }

        void Paragraph(string Text, int Width)
        {
            foreach (string Block in Text.Replace("\r", "").Split('\n'))
            {
                string LineText = "";
                foreach (string Word in Block.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    string Next = (LineText + " " + Word).TrimStart();
                    if (LineText.Length > 0 && TextHelper.fntShadowFont.MeasureString(Next).X * .92f > Width)
                    {
                        Line(LineText);
                        Next = Word;
                    }
                    LineText = Next;
                }
                Line(LineText);
            }
        }

        void Line(string Text)
        {
            ListRows.Add(new Entry(Text));
        }

        void Title(string Text)
        {
            ListRows.Add(new Entry(Text, true));
        }

        void Button(string Text, InventoryRowAction.Actions Action, Item TargetItem, Weapon TargetWeapon)
        {
            ListRows.Add(new Entry(Text, false, new InventoryRowAction(Action, TargetItem, TargetWeapon)));
        }
    }
}

