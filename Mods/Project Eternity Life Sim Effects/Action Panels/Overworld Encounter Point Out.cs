using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One creature Point Out can show to the allies. Selecting the line points it out.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterPointOut : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly PlayerCharacter PointedCreature;
        private readonly int ActionCost;

        public ActionPanelOverworldEncounterPointOut(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, PlayerCharacter PointedCreature, int ActionCost)
            : base("OverworldEncounterPointOut", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.PointedCreature = PointedCreature;
            this.ActionCost = ActionCost;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            EncounterPointOut.Use(Encounter, Character, Capability, ActionCost, PointedCreature);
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
            return new ActionPanelOverworldEncounterPointOut(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, PointedCreature, ActionCost);
        }

        public override string ToString()
        {
            return PointedCreature.Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
