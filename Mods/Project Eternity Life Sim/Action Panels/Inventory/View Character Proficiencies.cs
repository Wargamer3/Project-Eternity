using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelViewCharacterProficiencies : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ViewCharacterProficiencies";

        private readonly PlayerCharacter ActiveCharacter;

        public ActionPanelViewCharacterProficiencies(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveInputManager.InputLeftPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacterInventory(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacterFeats(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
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
            return new ActionPanelViewCharacterProficiencies(Owner, ActiveCharacter, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelViewCharacter.DrawHeader(g, ActiveCharacter);
            ActionPanelViewCharacter.DrawLeftPart(g, ActiveCharacter);

            int MenuWidth = 600;
            int MenuX = 200;
            int MenuY = 30;
            List<string> ListCore = new List<string>();
            List<string> ListLore = new List<string>();
            List<string> ListAttacks = new List<string>();
            List<string> ListDefenses = new List<string>();
            List<string> ListClassDCs = new List<string>();
            if (ActiveCharacter.DicProficiencyLevelByName != null)
            {
                foreach (KeyValuePair<string, ProficiencyLink> ProficiencyEntry in ActiveCharacter.DicProficiencyLevelByName)
                {
                    if (ShownOnLeft(ProficiencyEntry.Key))
                    {
                        continue;
                    }

                    string Line = ProficiencyLine(ProficiencyEntry.Key, ProficiencyEntry.Value);
                    string Group = GroupFor(ProficiencyEntry.Key);
                    if (Group == "Core" && ActiveCharacter.Class != null && ProficiencyEntry.Key == ActiveCharacter.Class.Name)
                    {
                        Group = "DC";
                    }

                    if (Group == "Lore")
                    {
                        ListLore.Add(Line);
                    }
                    else if (Group == "Attack")
                    {
                        ListAttacks.Add(Line);
                    }
                    else if (Group == "Defense")
                    {
                        ListDefenses.Add(Line);
                    }
                    else if (Group == "DC")
                    {
                        ListClassDCs.Add(Line);
                    }
                    else
                    {
                        ListCore.Add(Line);
                    }
                }
            }

            if (ActiveCharacter.DicSkillByName != null)
            {
                foreach (KeyValuePair<string, CharacterSkill> SkillEntry in ActiveCharacter.DicSkillByName)
                {
                    if (SkillEntry.Value != null && !AlreadyListed(SkillEntry.Key))
                    {
                        ListCore.Add(SkillEntry.Value.Name + "  " + SkillEntry.Value.Level.ToString());
                    }
                }
            }

            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Core Skills", ListCore);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Lore", ListLore);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Attacks", ListAttacks);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Defenses", ListDefenses);
            ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Class DCs", ListClassDCs);
        }

        bool AlreadyListed(string Name)
        {
            if (ActiveCharacter.DicProficiencyLevelByName == null || Name == null)
            {
                return false;
            }

            return ActiveCharacter.DicProficiencyLevelByName.ContainsKey(Name);
        }

        static bool ShownOnLeft(string Name)
        {
            return Name == "Perception" || Name == "Fortitude" || Name == "Reflex" || Name == "Will";
        }

        static string GroupFor(string Name)
        {
            if (Name == null)
            {
                return "Core";
            }

            if (Name.IndexOf("Lore") >= 0)
            {
                return "Lore";
            }

            if (Name.IndexOf("DC") >= 0)
            {
                return "DC";
            }

            if (Name.IndexOf("Armor") >= 0 || Name.IndexOf("Defense") >= 0 || Name == "Unarmored")
            {
                return "Defense";
            }

            if (Name.IndexOf("Weapon") >= 0 || Name.IndexOf("Unarmed") >= 0 || Name.IndexOf("Attack") >= 0)
            {
                return "Attack";
            }

            return "Core";
        }

        private string ProficiencyLine(string Name, ProficiencyLink Link)
        {
            string Line = Name;
            if (Link == null)
            {
                return Line;
            }

            Line += "  " + Link.ProficiencyRank.ToString();
            if (Link.LinkedProficiency != null)
            {
                int Value = Link.GetValue(ActiveCharacter);
                if (Value >= 0)
                {
                    Line += "  +" + Value.ToString();
                }
                else
                {
                    Line += "  " + Value.ToString();
                }
            }

            return Line;
        }
    }
}
