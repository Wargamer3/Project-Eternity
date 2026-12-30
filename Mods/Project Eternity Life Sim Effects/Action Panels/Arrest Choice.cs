using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the answers to the guard who stops the character.
    public sealed class ActionPanelArrestChoice : ActionPanelLifeSimPlayer
    {
        private readonly ArrestQuestion Question;
        private readonly ArrestAnswers ArrestAnswer;
        private readonly string Label;

        public ActionPanelArrestChoice(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, ArrestQuestion Question, ArrestAnswers ArrestAnswer, string Label)
            : base("ArrestChoice", Owner, MapManager, Panels, true)
        {
            this.Question = Question;
            this.ArrestAnswer = ArrestAnswer;
            this.Label = Label;
        }

        public override void OnSelect()
        {
            Question.Answer(ArrestAnswer);
            CloseMenus();
        }

        protected override void OnCancelPanel()
        {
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
            return new ActionPanelArrestChoice(Owner, MapManager, ListActionMenuChoice, Question, ArrestAnswer, Label);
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
