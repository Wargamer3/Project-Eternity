using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Aims the area of a spell at a point of the ground instead of a creature: the middle of a burst or a cube, or where a cone or a line points. The area shows on the
    /// ground as the player points; Enter casts the spell there.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellPoint : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell SpellToCast;
        // The actions the spell is cast with, and the actions its user pays, fewer for a cast made quicker.
        private readonly int ActionsSpent;
        private readonly int ActionCost;
        private bool HasPoint;

        public ActionPanelOverworldEncounterSpellPoint(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, CastableSpell SpellToCast, int ActionsSpent, int ActionCost)
            : base("OverworldEncounterSpellPoint", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ActionCost = ActionCost;
        }

        public override void OnSelect()
        {
            HasPoint = false;
            Encounter.Fight.LastResult = "Choose the point to cast " + SpellToCast.CastSpell.Name + " at.";
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (PointCursor())
            {
                HasPoint = true;
            }

            if (HasPoint)
            {
                CastableSpell AimedSpell = SpellToCast.CreateAimedAt(GetCursorGroundForCharacter());
                EncounterSpellZoneOutlines.AddAimed(AimedSpell.GetAimedArea(ActionsSpent), MapManager);
                if (!PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
                {
                    CastAimed(AimedSpell);
                }
            }

            Owner.EndKeys();
        }

        private void CastAimed(CastableSpell AimedSpell)
        {
            string AimError = AimedSpell.GetAimError(ActionsSpent);
            if (AimError.Length > 0)
            {
                Encounter.Fight.LastResult = AimError;
                return;
            }

            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability,
                new CastSpellManeuver(AimedSpell, ActionsSpent), ActionCost));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Point at the ground. Enter casts; Escape returns.", new Vector2(40, 76), Color.LightGray);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellPoint(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
        }
    }
}
