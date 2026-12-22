using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ActionPanelOverworldEncounterFly : OverworldEncounterPanel
    {
        private Vector3 TargetSurface;
        private int HeightFeet;

        internal ActionPanelOverworldEncounterFly(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterFly", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            TargetSurface = Character.Position;
            HeightFeet = 0;
            Encounter.Fight.LastResult = "Choose a flight destination.";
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
                TargetSurface = GetHitPointForCharacter(Hit);
            }
            if (Owner.KeyPressed(Keys.PageUp) || ActiveInputManager.InputRButtonPressed())
            {
                HeightFeet += 5;
            }
            else if (Owner.KeyPressed(Keys.PageDown) || ActiveInputManager.InputLButtonPressed())
            {
                HeightFeet -= 5;
            }

            Vector3 Destination = TargetSurface + Vector3.UnitZ * PracticeMath.ToUnits(HeightFeet);
            PlaceCursorForCharacter(Destination);
            if (!PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()) && Encounter.UseFly(Character, Destination))
            {
                RemoveFromPanelList(this);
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
            TextHelper.DrawText(g, "Height offset " + HeightFeet + " ft.    Page Up / Page Down    Enter confirms", new Vector2(40, 76), Color.LightGray);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterFly(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
