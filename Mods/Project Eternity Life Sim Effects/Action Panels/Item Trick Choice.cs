using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One item the character can try to trick. Selecting the line makes the attempt, in a fight or out of one.
    /// </summary>
    public sealed class ActionPanelItemTrick : ActionPanelLifeSimPlayer
    {
        private readonly CharacterCapability Capability;
        private readonly ItemTrick Trick;

        public ActionPanelItemTrick(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, CharacterCapability Capability, ItemTrick Trick)
            : base("ItemTrick", Owner, MapManager, Panels, true)
        {
            this.Capability = Capability;
            this.Trick = Trick;
        }

        public override void OnSelect()
        {
            OverworldEncounter Encounter = Trick.User.Combat.CombatEncounter;
            if (Encounter == null)
            {
                Trick.Attempt(RandomHelper.Next(20) + 1);
                CloseMenus();
                return;
            }

            RemoveFromPanelList(this);
            Encounter.UseManeuver(Trick.User, Capability, new ItemTrickManeuver(Trick), null, Encounter.GetActionCost(Trick.User, Capability));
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
            return new ActionPanelItemTrick(Owner, MapManager, ListActionMenuChoice, Capability, Trick);
        }

        public override string ToString()
        {
            return Trick.FooledItem.GetDisplayName() + "    " + Trick.SkillPath + " against DC " + Trick.DifficultyClass;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
