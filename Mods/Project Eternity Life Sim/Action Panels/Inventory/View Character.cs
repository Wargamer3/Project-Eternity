using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelViewCharacter : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ViewCharacter";

        private readonly PlayerCharacter ActiveCharacter;
        // The spells that last on the character, then those it cast on others. The cursor goes over them.
        private readonly List<ActiveSpell> ListShownSpell;

        public ActionPanelViewCharacter(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
            ListShownSpell = new List<ActiveSpell>();
        }

        public override void OnSelect()
        {
            RefreshShownSpells();
        }

        private void RefreshShownSpells()
        {
            ListShownSpell.Clear();
            ListShownSpell.AddRange(ActiveCharacter.ActiveSpells.GetAffectingSpells());
            foreach (ActiveSpell OwnSpell in ActiveCharacter.ActiveSpells.GetCastSpells())
            {
                if (!ListShownSpell.Contains(OwnSpell))
                {
                    ListShownSpell.Add(OwnSpell);
                }
            }

            ActionMenuCursor = Math.Max(0, Math.Min(ActionMenuCursor, ListShownSpell.Count - 1));
        }

        // The user of a spell can end it from here outside a fight. In a fight, Dismiss takes an action of its own.
        private bool CanDismiss(ActiveSpell ShownSpell)
        {
            return ActiveCharacter.Combat.CombatEncounter == null && ActiveCharacter.ActiveSpells.GetDismissibleSpells().Contains(ShownSpell);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            RefreshShownSpells();
            if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                if (ListShownSpell.Count > 0 && CanDismiss(ListShownSpell[ActionMenuCursor]))
                {
                    ActiveCharacter.Logs.AddLog(ActiveCharacter.Name + " dismissed " + ListShownSpell[ActionMenuCursor].CastSpell.Name + ".");
                    ActiveCharacter.ActiveSpells.EndSpell(ListShownSpell[ActionMenuCursor]);
                    RefreshShownSpells();
                }
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListShownSpell.Count)
            {
                ActionMenuCursor++;
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacterActions(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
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
            return new ActionPanelViewCharacter(Owner, ActiveCharacter, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            DrawHeader(g, ActiveCharacter);
            DrawLeftPart(g, ActiveCharacter);

            int MenuWidth = 600;
            int MenuHeight = 150;
            int MenuX = 200;
            int MenuY = 0;
            int TextX = 200;
            int TextY = 0;
            DrawHeader(g, ActiveCharacter);

            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY + 30), MenuWidth, MenuHeight, Color.White);
            MenuY = 40;
            // Characters drawn only as a 3D model, such as the town's villagers, have no portrait.
            if (ActiveCharacter.SpriteMap != null)
            {
                g.Draw(ActiveCharacter.SpriteMap, new Rectangle(MenuX + 10, MenuY, 55, 125), Color.White);
            }
            MenuX += 100;
            TextX = MenuX;
            TextY = MenuY;
            foreach (Trait ActiveTrait in ActiveCharacter.Ancestry.ListTraits)
            {
                TextHelper.DrawText(g, ActiveTrait.Name, new Vector2(TextX, TextY), Color.White);
                TextY += (int)TextHelper.fntShadowFont.MeasureString(ActiveTrait.Name).X;
            }

            TextX = MenuX;
            TextY += 30;
            string Name2;

            if (ActiveCharacter.Ancestry != null)
            {
                Name2 = ActiveCharacter.Ancestry.Name;
            }
            else
            {
                Name2 = "";
            }

            TextHelper.DrawText(g, "Ancestry: " + (Name2), new Vector2(TextX, TextY), Color.White);
            TextX += 250;
            string Name3;

            if (ActiveCharacter.Heritage != null)
            {
                Name3 = ActiveCharacter.Heritage.Name;
            }
            else
            {
                Name3 = "";
            }

            TextHelper.DrawText(g, "Heritage: " + (Name3), new Vector2(TextX, TextY), Color.White);
            TextX = MenuX;
            TextY += 30;
            string Name4;

            if (ActiveCharacter.Background != null)
            {
                Name4 = ActiveCharacter.Background.Name;
            }
            else
            {
                Name4 = "";
            }

            TextHelper.DrawText(g, "Background: " + (Name4), new Vector2(TextX, TextY), Color.White);
            TextX += 250;
            string Name5;

            if (ActiveCharacter.Class != null)
            {
                Name5 = ActiveCharacter.Class.Name;
            }
            else
            {
                Name5 = "";
            }

            TextHelper.DrawText(g, "Class: " + (Name5), new Vector2(TextX, TextY), Color.White);
            TextX = MenuX;
            TextY += 30;
            string Name6;

            if (ActiveCharacter.Deity != null)
            {
                Name6 = ActiveCharacter.Deity.Name;
            }
            else
            {
                Name6 = "";
            }

            TextHelper.DrawText(g, "Deity: " + (Name6), new Vector2(TextX, TextY), Color.White);

            MenuX = 200;
            MenuY = 180;
            MenuWidth = 600;
            MenuHeight = 40;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, MenuHeight, Color.White);
            MenuX += 10;
            MenuY += 10;
            TextX = MenuX;
            TextY = MenuY;
            TextHelper.DrawText(g, "Sex: " + ActiveCharacter.CharacterSex, new Vector2(TextX, TextY), Color.White);
            TextX += 250;
            TextHelper.DrawText(g, "Age: " + ActiveCharacter.Age, new Vector2(TextX, TextY), Color.White);

            MenuX = 200;
            MenuY = 220;
            MenuWidth = 600;
            MenuHeight = 70;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, MenuHeight, Color.White);
            MenuX += 10;
            MenuY += 10;
            TextX = MenuX;
            TextY = MenuY;
            TextHelper.DrawText(g, "Languages", new Vector2(TextX, TextY), Color.White);
            TextY += 30;
            foreach (Language ActiveLanguage in ActiveCharacter.Ancestry.ListLanguage)
            {
                TextHelper.DrawText(g, ActiveLanguage.Name, new Vector2(TextX, TextY), Color.White);
                TextY += (int)TextHelper.fntShadowFont.MeasureString(ActiveLanguage.Name).X;
            }

            MenuX = 200;
            MenuY = 290;
            MenuWidth = 600;
            MenuHeight = 70;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, MenuHeight, Color.White);
            MenuX += 10;
            MenuY += 10;
            TextX = MenuX;
            TextY = MenuY;
            TextHelper.DrawText(g, "Speeds", new Vector2(TextX, TextY), Color.White);
            TextY += 30;
            string ToString2;

            if (ActiveCharacter.Ancestry != null)
            {
                ToString2 = ActiveCharacter.Ancestry.Speed.ToString();
            }
            else
            {
                ToString2 = "";
            }

            TextHelper.DrawText(g, "Land: " + (ToString2), new Vector2(TextX, TextY), Color.White);

            MenuX = 200;
            MenuY = 360;
            MenuWidth = 600;
            MenuHeight = 70;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, MenuHeight, Color.White);
            MenuX += 10;
            MenuY += 10;
            TextX = MenuX;
            TextY = MenuY;
            AttributeNames ShownNames = LifeSimCharacterParams.Rules.AttributeNames;
            TextHelper.DrawText(g, "Attribute Modifiers", new Vector2(TextX, TextY), Color.White);
            TextY += 30;
            TextHelper.DrawText(g, ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.STR) + ": " + ActiveCharacter.STR, new Vector2(TextX, TextY), Color.White);
            TextX += 100;
            TextHelper.DrawText(g, ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.DEX) + ": " + ActiveCharacter.DEX, new Vector2(TextX, TextY), Color.White);
            TextX += 100;
            TextHelper.DrawText(g, ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.CON) + ": " + ActiveCharacter.CON, new Vector2(TextX, TextY), Color.White);
            TextX += 100;
            TextHelper.DrawText(g, ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.INT) + ": " + ActiveCharacter.INT, new Vector2(TextX, TextY), Color.White);
            TextX += 100;
            TextHelper.DrawText(g, ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.WIS) + ": " + ActiveCharacter.WIS, new Vector2(TextX, TextY), Color.White);
            TextX += 100;
            TextHelper.DrawText(g, ShownNames.GetAbbreviation(PlayerCharacter.CharacterStats.CHA) + ": " + ActiveCharacter.CHA, new Vector2(TextX, TextY), Color.White);
            DrawLines(g, 200, 430, MenuWidth, "Active Spells", GetActiveSpellLines());
        }

        // What the character spends time on now, then a line for each spell.
        private List<string> GetActiveSpellLines()
        {
            List<string> ListLine = new List<string>();
            string Progress = ActiveCharacter.TimedActivity.GetProgress();
            if (Progress.Length > 0)
            {
                ListLine.Add(Progress);
            }

            for (int S = 0; S < ListShownSpell.Count; S++)
            {
                ActiveSpell ShownSpell = ListShownSpell[S];
                string Line = ShownSpell.CastSpell.Name;
                if (ShownSpell.Choice.Length > 0)
                {
                    Line += ": " + ShownSpell.Choice;
                }

                Line += " (" + LifeSimCharacterParams.Rules.GetSpellRankText(ShownSpell.CastRank) + ")";
                if (ShownSpell.SpellUser != ActiveCharacter)
                {
                    Line += " from " + ShownSpell.SpellUser.Name;
                }
                else if (!ShownSpell.ListAffected.Contains(ActiveCharacter) && ShownSpell.ListAffected.Count > 0)
                {
                    Line += " on " + GetNames(ShownSpell.ListAffected);
                }

                Line += ", " + ShownSpell.GetTimeLeftText();
                if (S == ActionMenuCursor)
                {
                    Line = "> " + Line;
                    if (CanDismiss(ShownSpell))
                    {
                        Line += "  [Confirm: Dismiss]";
                    }
                }

                ListLine.Add(Line);
            }

            return ListLine;
        }

        private static string GetNames(List<PlayerCharacter> ListCreature)
        {
            List<string> ListName = new List<string>();
            foreach (PlayerCharacter NamedCreature in ListCreature)
            {
                ListName.Add(NamedCreature.Name);
            }

            return string.Join(", ", ListName);
        }

        public static void DrawPreview(CustomSpriteBatch g, PlayerCharacter ActiveCharacter)
        {
            int MenuWidth = 200;
            int MenuHeight = 200;
            int MenuX = Constants.Width - MenuWidth;
            int MenuY = 0;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, 30, Color.White);
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY + 30), MenuWidth, MenuHeight, Color.White);
            TextHelper.DrawTextMiddleAligned(g, ActiveCharacter.Name, new Vector2(MenuX + MenuWidth / 2, MenuY + 5), Color.White);
            int TextX = MenuX + 10;
            int TextY = MenuY;
            TextY += 40;
            TextHelper.DrawText(g, "HP: 10", new Vector2(TextX, TextY), Color.White);
            TextX += 100;
            TextHelper.DrawText(g, "Level: 10", new Vector2(TextX, TextY), Color.White);
            TextX = MenuX + 10;
            TextY += 30;
            TextHelper.DrawText(g, "STR: 10", new Vector2(TextX, TextY), Color.White);
            TextX += 100;
            TextHelper.DrawText(g, "DEX: 10", new Vector2(TextX, TextY), Color.White);
            TextX = MenuX + 10;
            TextY += 30;
            TextHelper.DrawText(g, "CON: 10", new Vector2(TextX, TextY), Color.White);
            TextX += 100;
            TextHelper.DrawText(g, "INT: 10", new Vector2(TextX, TextY), Color.White);
            TextX = MenuX + 10;
            TextY += 30;
            TextHelper.DrawText(g, "WIS: 10", new Vector2(TextX, TextY), Color.White);
            TextX += 100;
            TextHelper.DrawText(g, "CHA: 10", new Vector2(TextX, TextY), Color.White);
        }

        public static void DrawHeader(CustomSpriteBatch g, PlayerCharacter ActiveCharacter)
        {
            int MenuWidth = 600;
            int MenuHeight = 150;
            int MenuX = 200;
            int MenuY = 0;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, 30, Color.White);
            TextHelper.DrawText(g, ActiveCharacter.Name, new Vector2(MenuX + 10, MenuY + 5), Color.White);
            TextHelper.DrawText(g, "Level: " + ActiveCharacter.Level, new Vector2(MenuX + 200, MenuY + 5), Color.White);
        }

        public static void DrawLeftPart(CustomSpriteBatch g, PlayerCharacter ActiveCharacter)
        {
            int MenuWidth = 200;
            int MenuHeight = 100;
            int MenuX = 0;
            int MenuY = 0;
            int TextX = MenuX + 5;
            int TextY = MenuY + 5;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, MenuHeight, Color.White);
            TextHelper.DrawText(g, "Hit Points", new Vector2(TextX, TextY), Color.White);
            TextY = MenuY + 30;
            TextX = 30;
            TextHelper.DrawTextMiddleAligned(g, "Temp", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, "HP", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, ActiveCharacter.BonusHP.ToString(), new Vector2(TextX, TextY), Color.White);
            TextY = MenuY + 30;
            TextX = 90;
            TextHelper.DrawTextMiddleAligned(g, "Current", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, "HP", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, ActiveCharacter.CurrentHP.ToString(), new Vector2(TextX, TextY), Color.White);
            TextY = MenuY + 30;
            TextX = 160;
            TextHelper.DrawTextMiddleAligned(g, "Max", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, "HP", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, ActiveCharacter.MaxHP.ToString(), new Vector2(TextX, TextY), Color.White);

            MenuY += 100;
            TextX = MenuX + 5;
            TextY = MenuY + 5;
            MenuHeight = 100;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, MenuHeight, Color.White);
            TextHelper.DrawText(g, "Armor Class", new Vector2(TextX, TextY), Color.White);
            TextY = MenuY + 30;
            TextX = 30;
            int ArmorClass = ActiveCharacter.Combat.GetArmorClass() - ActiveCharacter.Combat.StatusPenalty("AC");
            TextHelper.DrawTextMiddleAligned(g, ArmorClass.ToString(), new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, "AC", new Vector2(TextX, TextY), Color.White);
            TextY = MenuY + 30;
            TextX = 90;
            TextHelper.DrawTextMiddleAligned(g, "0", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, "Shield", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, "HP", new Vector2(TextX, TextY), Color.White);
            TextY = MenuY + 30;
            TextX = 160;
            TextHelper.DrawTextMiddleAligned(g, "0", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, "Shield", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            TextHelper.DrawTextMiddleAligned(g, "Max HP", new Vector2(TextX, TextY), Color.White);

            MenuY += 100;
            TextX = MenuX + 5;
            TextY = MenuY + 5;
            MenuHeight = 60;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, MenuHeight, Color.White);
            TextHelper.DrawText(g, "Perception", new Vector2(TextX, TextY), Color.White);
            TextY = MenuY + 30;
            TextX = 30;
            ProficiencyLink FoundPerception;
            ActiveCharacter.DicProficiencyLevelByName.TryGetValue("Perception", out FoundPerception);
            string PerceptionValueText;

            if (FoundPerception != null)
            {
                PerceptionValueText = FoundPerception.GetValue().ToString();
            }
            else
            {
                PerceptionValueText = "0";
            }

            TextHelper.DrawText(g, PerceptionValueText, new Vector2(TextX, TextY), Color.White);
            TextX = MenuWidth - 10;
            string PerceptionRankText;

            if (FoundPerception != null)
            {
                PerceptionRankText = FoundPerception.ProficiencyRank.ToString();
            }
            else
            {
                PerceptionRankText = "-";
            }

            TextHelper.DrawTextRightAligned(g, PerceptionRankText, new Vector2(TextX, TextY), Color.White);

            MenuY += 60;
            TextX = MenuX + 5;
            TextY = MenuY + 5;
            MenuHeight = 60;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, MenuHeight, Color.White);
            TextHelper.DrawText(g, "Initiative", new Vector2(TextX, TextY), Color.White);
            TextY = MenuY + 30;
            TextX = 30;
            TextHelper.DrawText(g, ActiveCharacter.Combat.GetInitiative("Perception").ToString(), new Vector2(TextX, TextY), Color.White);
            TextX = MenuWidth - 10;
            TextHelper.DrawTextRightAligned(g, "Perception", new Vector2(TextX, TextY), Color.White);

            MenuY += 60;
            TextX = MenuX + 5;
            TextY = MenuY + 5;
            MenuHeight = 180;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, MenuHeight, Color.White);
            TextHelper.DrawText(g, "Saves", new Vector2(TextX, TextY), Color.White);
            TextY = MenuY + 30;
            TextX = 30;
            TextHelper.DrawText(g, "Fortitude", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            ProficiencyLink FoundFortitude;
            ActiveCharacter.DicProficiencyLevelByName.TryGetValue("Fortitude", out FoundFortitude);
            string FortitudeValueText;

            if (FoundFortitude != null)
            {
                FortitudeValueText = FoundFortitude.GetValue().ToString();
            }
            else
            {
                FortitudeValueText = "0";
            }

            TextHelper.DrawText(g, FortitudeValueText, new Vector2(TextX, TextY), Color.White);
            TextX = MenuWidth - 10;
            string FortitudeRankText;

            if (FoundFortitude != null)
            {
                FortitudeRankText = FoundFortitude.ProficiencyRank.ToString();
            }
            else
            {
                FortitudeRankText = "-";
            }

            TextHelper.DrawTextRightAligned(g, FortitudeRankText, new Vector2(TextX, TextY), Color.White);
            TextX = 30;
            TextY += 30;
            TextHelper.DrawText(g, "Reflex", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            ProficiencyLink FoundReflex;
            ActiveCharacter.DicProficiencyLevelByName.TryGetValue("Reflex", out FoundReflex);
            string ReflexValueText;

            if (FoundReflex != null)
            {
                int ReflexPenalty = System.Math.Max(ActiveCharacter.Combat.StatusPenalty("Reflex"), ActiveCharacter.Combat.StatusPenalty("Save"));
                ReflexValueText = (FoundReflex.GetValue() - ReflexPenalty).ToString();
            }
            else
            {
                ReflexValueText = "0";
            }

            TextHelper.DrawText(g, ReflexValueText, new Vector2(TextX, TextY), Color.White);
            TextX = MenuWidth - 10;
            string ReflexRankText;

            if (FoundReflex != null)
            {
                ReflexRankText = FoundReflex.ProficiencyRank.ToString();
            }
            else
            {
                ReflexRankText = "-";
            }

            TextHelper.DrawTextRightAligned(g, ReflexRankText, new Vector2(TextX, TextY), Color.White);
            TextX = 30;
            TextY += 30;
            TextHelper.DrawText(g, "Will", new Vector2(TextX, TextY), Color.White);
            TextY += 20;
            ProficiencyLink FoundWill;
            ActiveCharacter.DicProficiencyLevelByName.TryGetValue("Will", out FoundWill);
            string WillValueText;

            if (FoundWill != null)
            {
                WillValueText = FoundWill.GetValue().ToString();
            }
            else
            {
                WillValueText = "0";
            }

            TextHelper.DrawText(g, WillValueText, new Vector2(TextX, TextY), Color.White);
            TextX = MenuWidth - 10;
            string WillRankText;

            if (FoundWill != null)
            {
                WillRankText = FoundWill.ProficiencyRank.ToString();
            }
            else
            {
                WillRankText = "-";
            }

            TextHelper.DrawTextRightAligned(g, WillRankText, new Vector2(TextX, TextY), Color.White);
        }

        public static int DrawLines(CustomSpriteBatch g, int MenuX, int MenuY, int MenuWidth, string Title, List<string> Lines)
        {
            int LineCount = 1;
            if (Lines != null && Lines.Count > 0)
            {
                LineCount = Lines.Count;
            }

            int MenuHeight = 40 + LineCount * 30;
            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, MenuHeight, Color.White);
            int TextX = MenuX + 10;
            int TextY = MenuY + 10;
            TextHelper.DrawText(g, Title, new Vector2(TextX, TextY), Color.White);
            TextY += 30;
            if (Lines == null || Lines.Count == 0)
            {
                TextHelper.DrawText(g, "-", new Vector2(TextX, TextY), Color.White);
            }
            else
            {
                for (int L = 0; L < Lines.Count; L++)
                {
                    TextHelper.DrawText(g, Lines[L], new Vector2(TextX, TextY), Color.White);
                    TextY += 30;
                }
            }

            return MenuY + MenuHeight;
        }
    }
}
