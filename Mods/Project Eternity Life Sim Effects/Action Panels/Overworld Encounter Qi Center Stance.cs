using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One stance Qi Center can cast. Selecting the line enters the stance without a Focus Point and starts the minute before Qi Center can be used again.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterQiCenterStance : OverworldEncounterPanel
    {
        private readonly CharacterCapability QiCenterCapability;
        private readonly CharacterCapability StanceCapability;
        private readonly string CooldownKey;

        public ActionPanelOverworldEncounterQiCenterStance(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability QiCenterCapability, CharacterCapability StanceCapability, string CooldownKey)
            : base("OverworldEncounterQiCenterStance", Owner, MapManager, Panels, Encounter, Character)
        {
            this.QiCenterCapability = QiCenterCapability;
            this.StanceCapability = StanceCapability;
            this.CooldownKey = CooldownKey;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            QiCenterEffect.EnterQiCenterStance(Encounter, Character, QiCenterCapability, StanceCapability, CooldownKey);
            if (ListActionMenuChoice.HasMainPanel)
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
            return new ActionPanelOverworldEncounterQiCenterStance(Owner, MapManager, ListActionMenuChoice, Encounter, Character, QiCenterCapability, StanceCapability, CooldownKey);
        }

        public override string ToString()
        {
            return StanceCapability.Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
