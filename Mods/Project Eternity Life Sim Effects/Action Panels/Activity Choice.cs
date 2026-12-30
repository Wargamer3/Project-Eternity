using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the things the character can spend some time on, as a subject to ask around about.
    public sealed class ActionPanelActivityChoice : ActionPanelLifeSimPlayer
    {
        private readonly PlayerCharacter Character;
        private readonly TimedActivity Activity;
        private readonly string Label;

        public ActionPanelActivityChoice(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, PlayerCharacter Character, TimedActivity Activity,
            string Label)
            : base("ActivityChoice", Owner, MapManager, Panels, true)
        {
            this.Character = Character;
            this.Activity = Activity;
            this.Label = Label;
        }

        public override void OnSelect()
        {
            Character.TimedActivity.Begin(Activity);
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
            return new ActionPanelActivityChoice(Owner, MapManager, ListActionMenuChoice, Character, Activity, Label);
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
