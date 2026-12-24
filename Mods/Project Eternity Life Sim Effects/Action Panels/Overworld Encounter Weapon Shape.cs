using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One shape a weapon can take. Selecting the line changes the only weapon that can take it, or asks which one does.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterWeaponShape : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly EncounterWeaponAction ActionRules;
        private readonly string ShapePath;

        public ActionPanelOverworldEncounterWeaponShape(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, EncounterWeaponAction ActionRules, string ShapePath)
            : base("OverworldEncounterWeaponShape", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.ActionRules = ActionRules;
            this.ShapePath = ShapePath;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            EncounterWeaponMenu.Open(Character.SharedMapContex, Capability, ActionRules);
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
            return new ActionPanelOverworldEncounterWeaponShape(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, ActionRules, ShapePath);
        }

        // The name of the file, without the number of its reference.
        public override string ToString()
        {
            if (ShapePath.Length == 0)
            {
                return "Own shape";
            }

            string ShapeName = ShapePath.Substring(ShapePath.LastIndexOf('/') + 1);
            int ReferenceStart = ShapeName.IndexOf(" [");
            if (ReferenceStart > 0)
            {
                ShapeName = ShapeName.Substring(0, ReferenceStart);
            }

            return ShapeName;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
