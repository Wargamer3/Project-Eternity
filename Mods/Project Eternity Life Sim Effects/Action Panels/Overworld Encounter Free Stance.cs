using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One stance the character can enter for free. Selecting the line enters it without a Focus Point and starts the time before the capability can be used again.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterFreeStance : OverworldEncounterPanel
    {
        private readonly CharacterCapability PayingCapability;
        private readonly CharacterCapability StanceCapability;
        private readonly string CooldownKey;
        private readonly int CooldownMinutes;

        public ActionPanelOverworldEncounterFreeStance(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability PayingCapability, CharacterCapability StanceCapability, string CooldownKey, int CooldownMinutes)
            : base("OverworldEncounterFreeStance", Owner, MapManager, Panels, Encounter, Character)
        {
            this.PayingCapability = PayingCapability;
            this.StanceCapability = StanceCapability;
            this.CooldownKey = CooldownKey;
            this.CooldownMinutes = CooldownMinutes;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            FreeFocusStanceEffect.EnterFreeStance(Encounter, Character, PayingCapability, StanceCapability, CooldownKey, CooldownMinutes);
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
            return new ActionPanelOverworldEncounterFreeStance(Owner, MapManager, ListActionMenuChoice, Encounter, Character, PayingCapability, StanceCapability, CooldownKey,
                CooldownMinutes);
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
