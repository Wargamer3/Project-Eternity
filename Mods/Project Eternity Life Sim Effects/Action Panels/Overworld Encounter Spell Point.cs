using System.Collections.Generic;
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
    /// ground as the player points; Enter casts the spell there. A spell that places several areas gets them one by one: Enter places the pointed one, and the last one
    /// casts the spell; Space casts it with fewer, and Escape takes the last one back.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellPoint : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell SpellToCast;
        // The actions the spell is cast with, and the actions its user pays, fewer for a cast made quicker.
        private readonly int ActionsSpent;
        private readonly int ActionCost;
        private bool HasPoint;
        // The points of the areas already placed, in the frame of the spell user's chunk, and how many the spell places with them.
        private readonly List<Vector3> ListPlacedPoint;
        private int AreaCount;

        public ActionPanelOverworldEncounterSpellPoint(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, CastableSpell SpellToCast, int ActionsSpent, int ActionCost)
            : base("OverworldEncounterSpellPoint", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ActionCost = ActionCost;
            ListPlacedPoint = new List<Vector3>();
        }

        public override void OnSelect()
        {
            HasPoint = false;
            ListPlacedPoint.Clear();
            AskNextPoint();
        }

        private void AskNextPoint()
        {
            AreaCount = SpellToCast.GetAreaCount(ActionsSpent, ListPlacedPoint);
            if (AreaCount > 1)
            {
                Encounter.Fight.ShowPrompt("Place area " + (ListPlacedPoint.Count + 1) + " of " + AreaCount + " of " + SpellToCast.CastSpell.Name + ".");
            }
            else
            {
                Encounter.Fight.ShowPrompt("Choose the point to cast " + SpellToCast.CastSpell.Name + " at.");
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            bool TakesBack = Owner.CancelPressed();
            if (!IsCurrent() || (TakesBack && ListPlacedPoint.Count == 0))
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            if (TakesBack)
            {
                ListPlacedPoint.RemoveAt(ListPlacedPoint.Count - 1);
                AskNextPoint();
            }

            Owner.Session.WatchFight(Character);
            if (PointCursor())
            {
                HasPoint = true;
            }

            List<Vector3> ListPoint = new List<Vector3>(ListPlacedPoint);
            if (HasPoint)
            {
                ListPoint.Add(SpellToCast.GetAlignedPoint(ActionsSpent, ListPlacedPoint, GetCursorGroundForCharacter()));
            }

            if (ListPoint.Count > 0)
            {
                EncounterSpellZoneOutlines.AddAimed(SpellToCast.CreateAimedAt(ListPoint).GetAimedArea(ActionsSpent), MapManager);
            }

            if (ListPlacedPoint.Count > 0 && Owner.KeyPressed(Keys.Space))
            {
                CastAimed(SpellToCast.CreateAimedAt(ListPlacedPoint));
            }
            else if (HasPoint && !PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                PlaceArea(ListPoint);
            }

            Owner.EndKeys();
        }

        // Places the area at the last of the points, and casts the spell once it was the last one.
        private void PlaceArea(List<Vector3> ListPoint)
        {
            CastableSpell AimedSpell = SpellToCast.CreateAimedAt(ListPoint);
            string AimError = AimedSpell.GetAimError(ActionsSpent);
            if (AimError.Length > 0)
            {
                Encounter.Fight.ShowPrompt(AimError);
                return;
            }

            ListPlacedPoint.Add(ListPoint[ListPoint.Count - 1]);
            AreaCount = SpellToCast.GetAreaCount(ActionsSpent, ListPlacedPoint);
            if (ListPlacedPoint.Count >= AreaCount)
            {
                CastAimed(AimedSpell);
            }
            else
            {
                MapManager.sndConfirm.Play();
                AskNextPoint();
            }
        }

        private void CastAimed(CastableSpell AimedSpell)
        {
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability,
                new CastSpellManeuver(AimedSpell, ActionsSpent), ActionCost));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            string KeyHelp = "Point at the ground. Enter casts; Escape returns.";
            if (AreaCount > 1)
            {
                KeyHelp = "Point at the ground. Enter places an area; Space casts with those placed; Escape takes back.";
            }

            TextHelper.DrawText(g, KeyHelp, new Vector2(40, 76), Color.LightGray);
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
