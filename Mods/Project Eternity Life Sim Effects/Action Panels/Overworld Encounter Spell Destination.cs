using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Chooses the space a spell teleports to: a point of the field within range that the spell user sees and no creature occupies.
    /// Confirming it goes on to cast the spell, through its target when it has one.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellDestination : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell SpellToCast;
        private readonly int ActionCost;
        private readonly int RangeFeet;
        private Vector3 Destination;
        private bool HasPickedDestination;

        public ActionPanelOverworldEncounterSpellDestination(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, CastableSpell SpellToCast, int ActionCost)
            : base("OverworldEncounterSpellDestination", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionCost = ActionCost;
            RangeFeet = SpellToCast.GetTeleportRangeFeet();
        }

        public override void OnSelect()
        {
            Destination = Character.Position;
            HasPickedDestination = false;
            Encounter.Fight.LastResult = "Choose where " + SpellToCast.CastSpell.Name + " teleports, within " + RangeFeet + " feet.";
        }

        public override void DoUpdate(GameTime Time)
        {
            if (!IsCurrent() || Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (ReadPointerTarget(null, true, out ChunkSurfaceHit Hit))
            {
                HasPickedDestination = true;
                Destination = GetHitPointForCharacter(Hit);
            }

            PlaceCursorForCharacter(Destination);
            if (HasPickedDestination && !PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                if (Encounter.Fight.Spells.CanTeleportTo(Character, Character, Destination, RangeFeet))
                {
                    RemoveFromPanelList(this);
                    AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability,
                        new CastSpellManeuver(SpellToCast.CreateWithDestination(Destination), ActionCost), ActionCost));
                }
                else
                {
                    Encounter.Fight.LastResult = "Choose an unoccupied space you can see within " + RangeFeet + " feet.";
                }
            }

            Owner.EndKeys();
        }

        protected override bool PickPointerTarget(Ray Ray, float Distance, int? ConstructionFloor, bool Solids, out ChunkSurfaceHit Hit)
        {
            return TraversalSurfaces.Pick(MapManager.UpdatedMaps, Ray, Distance, false, out Hit);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Enter confirms", new Vector2(40, 76), Color.LightGray);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellDestination(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, SpellToCast, ActionCost);
        }
    }
}
