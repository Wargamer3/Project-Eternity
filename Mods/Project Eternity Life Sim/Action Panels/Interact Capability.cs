using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A capability the interacting character can activate on the target it points at.
    /// </summary>
    public class ActionPanelInteractCapability : ActionPanelLifeSimPlayer
    {
        private readonly InteractTarget Target;
        private readonly CharacterCapability Capability;

        public ActionPanelInteractCapability(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, InteractTarget Target, CharacterCapability Capability)
            : base(Capability.Name, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Target = Target;
            this.Capability = Capability;
        }

        public override void OnSelect()
        {
            Target.PrepareCapabilityActivation(Capability);
            Capability.ActivateFromMenu();
            RemoveAllSubActionPanels();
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
            return new ActionPanelInteractCapability(Owner, MapManager, ListActionMenuChoice, Target, Capability);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
