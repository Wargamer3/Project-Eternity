using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One creature the character can recall something about, with the skill it uses. Selecting the line lists the questions about it.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterKnowledgeTarget : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly RecallKnowledgeRules Rules;
        private readonly PlayerCharacter StudiedCreature;
        private readonly string Label;

        public ActionPanelOverworldEncounterKnowledgeTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, RecallKnowledgeRules Rules, PlayerCharacter StudiedCreature)
            : base("OverworldEncounterKnowledgeTarget", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.Rules = Rules;
            this.StudiedCreature = StudiedCreature;
            Label = CreateLabel();
        }

        private string CreateLabel()
        {
            string CreatureName = Encounter.GetTurnName(StudiedCreature);
            FreeActionOffer Offer = Character.Combat.GetFreeActionOffer(Capability, StudiedCreature);
            if (Offer == null)
            {
                return CreatureName + "    " + Rules.GetEasiestCheck(Character, StudiedCreature, 0).SkillPath;
            }

            if (Offer.ContinuesLastAction)
            {
                return CreatureName + "    one more question";
            }

            return CreatureName + "    " + Rules.GetEasiestCheck(Character, StudiedCreature, Offer.ItemBonus).SkillPath + "    free";
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            List<ActionPanel> ListQuestionChoice = new List<ActionPanel>();
            foreach (EncounterKnowledge.Questions OpenQuestion in EncounterRecallKnowledge.GetQuestions(Encounter.Fight, Character, StudiedCreature))
            {
                ListQuestionChoice.Add(new ActionPanelOverworldEncounterKnowledgeQuestion(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Rules,
                    StudiedCreature, OpenQuestion));
            }

            AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Owner, MapManager, ListActionMenuChoice, Encounter, Character,
                Capability.Name + "    " + Label, ListQuestionChoice));
        }

        public override void DoUpdate(GameTime gameTime)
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
            return new ActionPanelOverworldEncounterKnowledgeTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Rules, StudiedCreature);
        }

        public override string ToString()
        {
            return Label;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
