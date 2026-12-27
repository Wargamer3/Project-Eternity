using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Another option for a daily choice, taken as an action (ChangeDailyChoiceEffect).
    public sealed class ActionPanelDailyChoiceOption : ActionPanelLifeSimPlayer
    {
        private readonly PlayerCharacter Character;
        private readonly CharacterCapability Capability;
        private readonly LevelUpChoice DailyChoice;
        private readonly LevelUpChoiceOption Option;

        public ActionPanelDailyChoiceOption(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, PlayerCharacter Character, CharacterCapability Capability,
            LevelUpChoice DailyChoice, LevelUpChoiceOption Option)
            : base("DailyChoiceOption", Owner, MapManager, Panels, true)
        {
            this.Character = Character;
            this.Capability = Capability;
            this.DailyChoice = DailyChoice;
            this.Option = Option;
        }

        public override void OnSelect()
        {
            ChangeDailyChoiceEffect.ChooseOption(Character, Capability, DailyChoice, Option);
            if (Character.Combat.CombatEncounter == null)
            {
                CloseMenus();
                return;
            }

            RemoveFromPanelList(this);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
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
            return new ActionPanelDailyChoiceOption(Owner, MapManager, ListActionMenuChoice, Character, Capability, DailyChoice, Option);
        }

        public override string ToString()
        {
            return DailyChoice.Name + ": " + Option.Label;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
