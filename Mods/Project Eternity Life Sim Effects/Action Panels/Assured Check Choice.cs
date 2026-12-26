using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One skill the character can use without rolling. Selecting the line says so for its next check with it.
    /// </summary>
    public sealed class ActionPanelAssuredCheck : ActionPanelLifeSimPlayer
    {
        private readonly PlayerCharacter Character;
        private readonly string SkillPath;

        public ActionPanelAssuredCheck(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, PlayerCharacter Character, string SkillPath)
            : base("AssuredCheck", Owner, MapManager, Panels, true)
        {
            this.Character = Character;
            this.SkillPath = SkillPath;
        }

        public override void OnSelect()
        {
            AssuredCheckEffect.ChooseSkill(Character, SkillPath);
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
            return new ActionPanelAssuredCheck(Owner, MapManager, ListActionMenuChoice, Character, SkillPath);
        }

        public override string ToString()
        {
            return SkillPath + "    " + (AssuredChecks.TakenNatural + Character.Combat.AssuredChecks.GetBonus(SkillPath));
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
