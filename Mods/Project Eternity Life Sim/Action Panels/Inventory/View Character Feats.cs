using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelViewCharacterFeats : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ViewCharacterFeats";

        private readonly PlayerCharacter ActiveCharacter;

        public ActionPanelViewCharacterFeats(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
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
                AddToPanelListAndSelect(new ActionPanelViewCharacterProficiencies(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacterSpells(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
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
            return new ActionPanelViewCharacterFeats(Owner, ActiveCharacter, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelViewCharacter.DrawHeader(g, ActiveCharacter);
            ActionPanelViewCharacter.DrawLeftPart(g, ActiveCharacter);

            int MenuWidth = 600;
            int MenuX = 200;
            int MenuY = 30;
            List<string> ListClassFeatures = new List<string>();
            List<string> ListAncestryFeats = new List<string>();
            List<string> ListGeneralFeats = new List<string>();
            if (ActiveCharacter.Class != null)
            {
                AddTraits(ListClassFeatures, ActiveCharacter.Class.ListTraits);
            }

            if (ActiveCharacter.Ancestry != null)
            {
                AddTraits(ListAncestryFeats, ActiveCharacter.Ancestry.ListTraits);
            }

            if (ActiveCharacter.Heritage != null)
            {
                AddTraits(ListAncestryFeats, ActiveCharacter.Heritage.ListTraits);
            }

            AddTraits(ListGeneralFeats, ActiveCharacter.Combat.ListCombatTrait);
            AddFeats(ListGeneralFeats, ActiveCharacter.ListFeat);
            if (ActiveCharacter.Background != null)
            {
                AddTraits(ListGeneralFeats, ActiveCharacter.Background.ListTraits);
            }

            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Class Features", ListClassFeatures);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Ancestry Feats", ListAncestryFeats);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Skill Feats", new List<string>());
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "General Feats", ListGeneralFeats);
            ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Bonus Feats", new List<string>());
        }

        static void AddFeats(List<string> Lines, List<Feat> ListFeat)
        {
            foreach (Feat OwnedFeat in ListFeat)
            {
                if (!Lines.Contains(OwnedFeat.Name))
                {
                    Lines.Add(OwnedFeat.Name);
                }
            }
        }

        static void AddTraits(List<string> Lines, List<Trait> Traits)
        {
            if (Traits == null)
            {
                return;
            }

            for (int T = 0; T < Traits.Count; T++)
            {
                Trait Feature = Traits[T];
                if (Feature != null && Feature.Name != null && Feature.Name.Length > 0 && !Lines.Contains(Feature.Name))
                {
                    Lines.Add(Feature.Name);
                }
            }
        }
    }
}
