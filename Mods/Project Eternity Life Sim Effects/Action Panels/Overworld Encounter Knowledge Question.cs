using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One question about a creature. Selecting the line asks it, and a critical success lists the questions left for the second one it gives.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterKnowledgeQuestion : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly RecallKnowledgeRules Rules;
        private readonly PlayerCharacter StudiedCreature;
        private readonly EncounterKnowledge.Questions Question;

        public ActionPanelOverworldEncounterKnowledgeQuestion(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, RecallKnowledgeRules Rules, PlayerCharacter StudiedCreature, EncounterKnowledge.Questions Question)
            : base("OverworldEncounterKnowledgeQuestion", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.Rules = Rules;
            this.StudiedCreature = StudiedCreature;
            this.Question = Question;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            bool IsAsked = EncounterRecallKnowledge.Use(Encounter, Character, Capability, Rules, StudiedCreature, Question, RandomHelper.Next(20) + 1);
            if (IsAsked && Character.Combat.GetFreeActionOffer(Capability, StudiedCreature) != null)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterKnowledgeTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Rules,
                    StudiedCreature));
            }
            else if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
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
            return new ActionPanelOverworldEncounterKnowledgeQuestion(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Rules, StudiedCreature, Question);
        }

        public override string ToString()
        {
            return CreatureFacts.GetQuestionText(Question);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
