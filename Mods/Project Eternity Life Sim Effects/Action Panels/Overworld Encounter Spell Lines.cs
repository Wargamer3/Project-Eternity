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
    /// Draws the lines of a spell one at a time, as a constellation: up and down choose the anchor the next line starts at, the spell user or the end of a line already
    /// drawn, and the player points at the creature or the object it ends at, or goes through the creatures in reach with left and right. Enter draws the line, and the
    /// last one casts the spell; Space casts it with fewer lines, and Escape takes the last one back.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellLines : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell SpellToCast;
        private readonly int ActionsSpent;
        private readonly int ActionCost;
        private SpellAnchorLines Lines;
        private int LineCount;
        private List<SpellAnchor> ListStartAnchor;
        // Where the next line ends. Null while nothing is pointed.
        private SpellAnchor EndAnchor;
        // The creature under the pointer, when the pointer moved last. Null for none.
        private PlayerCharacter PointedCreature;

        public ActionPanelOverworldEncounterSpellLines(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, CastableSpell SpellToCast, int ActionsSpent, int ActionCost)
            : base("OverworldEncounterSpellLines", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ActionCost = ActionCost;
            ListStartAnchor = new List<SpellAnchor>();
        }

        public override void OnSelect()
        {
            Lines = new SpellAnchorLines(Character, SpellToCast.GetAnchorLineFeet(ActionsSpent));
            LineCount = SpellToCast.GetAnchorLineCount(ActionsSpent);
            AskNextLine();
        }

        // The next line starts at the end of the last one.
        private void AskNextLine()
        {
            ListStartAnchor = Lines.GetAnchors();
            ActionMenuCursor = ListStartAnchor.Count - 1;
            EndAnchor = null;
            Encounter.Fight.ShowPrompt("Draw line " + (Lines.ListLine.Count + 1) + " of " + LineCount + " of " + SpellToCast.CastSpell.Name + ", up to " + Lines.LineFeet + " feet long.");
        }

        public override void DoUpdate(GameTime gameTime)
        {
            bool TakesBack = Owner.CancelPressed();
            if (!IsCurrent() || (TakesBack && Lines.ListLine.Count == 0))
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            if (TakesBack)
            {
                Lines.ListLine.RemoveAt(Lines.ListLine.Count - 1);
                AskNextLine();
            }

            Owner.Session.WatchFight(Character);
            PointAtEnd();
            if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListStartAnchor.Count)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputLeftPressed())
            {
                ChooseNextCreature(-1);
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                ChooseNextCreature(1);
            }

            SpellAnchorLines PointedLines = GetPointedLines();
            if (PointedLines.ListLine.Count > 0)
            {
                EncounterSpellZoneOutlines.AddAimed(PointedLines.GetArea(CombatFrame.FrameOf(Character)), MapManager);
            }

            if (Lines.ListLine.Count > 0 && Owner.KeyPressed(Keys.Space))
            {
                CastAlong(SpellToCast.CreateAimedAlong(Lines));
            }
            else if (EndAnchor != null && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                DrawPointedLine(PointedLines);
            }

            Owner.EndKeys();
        }

        // The creature under the pointer, or the solid object it points at.
        private void PointAtEnd()
        {
            PointedCreature = null;
            if (!ReadPointerTarget(null, true, out ChunkSurfaceHit Hit))
            {
                return;
            }

            EndAnchor = null;
            if (PointedCreature != null)
            {
                if (GetEndCreatures().Contains(PointedCreature))
                {
                    EndAnchor = new SpellAnchor(PointedCreature);
                }
            }
            else if (Hit.Solid)
            {
                EndAnchor = new SpellAnchor(CombatFrame.FrameOf(Character), GetHitPointForCharacter(Hit));
            }
        }

        protected override bool PickPointerTarget(Ray Ray, float Distance, int? ConstructionFloor, bool Solids, out ChunkSurfaceHit Hit)
        {
            if (MapCursor.TryPickPerson(MapManager.UpdatedMaps, Ray, Distance, out PointedCreature, out Hit))
            {
                return true;
            }

            PointedCreature = null;
            return base.PickPointerTarget(Ray, Distance, ConstructionFloor, Solids, out Hit);
        }

        // The creatures a line can end at: those of the fight the spell user can target.
        private List<PlayerCharacter> GetEndCreatures()
        {
            List<PlayerCharacter> ListEndCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant != Character && Combatant.CurrentHP > 0 && EncounterAwareness.CanTarget(Encounter.Fight, Character, Combatant))
                {
                    ListEndCreature.Add(Combatant);
                }
            }

            return ListEndCreature;
        }

        // Goes to the next creature a line from the chosen anchor can end at.
        private void ChooseNextCreature(int Step)
        {
            List<PlayerCharacter> ListReachedCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter EndCreature in GetEndCreatures())
            {
                if (Lines.GetLineError(new SpellAnchorLine(ListStartAnchor[ActionMenuCursor], new SpellAnchor(EndCreature))).Length == 0)
                {
                    ListReachedCreature.Add(EndCreature);
                }
            }

            if (ListReachedCreature.Count == 0)
            {
                return;
            }

            int NextIndex = 0;
            if (EndAnchor != null && ListReachedCreature.Contains(EndAnchor.Creature))
            {
                NextIndex = (ListReachedCreature.IndexOf(EndAnchor.Creature) + Step + ListReachedCreature.Count) % ListReachedCreature.Count;
            }

            EndAnchor = new SpellAnchor(ListReachedCreature[NextIndex]);
            MapManager.sndSelection.Play();
        }

        // The lines drawn, and the one that would be.
        private SpellAnchorLines GetPointedLines()
        {
            SpellAnchorLines PointedLines = new SpellAnchorLines(Lines);
            if (EndAnchor != null)
            {
                PointedLines.ListLine.Add(new SpellAnchorLine(ListStartAnchor[ActionMenuCursor], EndAnchor));
            }

            return PointedLines;
        }

        private void DrawPointedLine(SpellAnchorLines PointedLines)
        {
            string LineError = Lines.GetLineError(PointedLines.ListLine[PointedLines.ListLine.Count - 1]);
            if (LineError.Length == 0)
            {
                LineError = SpellToCast.CreateAimedAlong(PointedLines).GetAimError(ActionsSpent);
            }

            if (LineError.Length > 0)
            {
                Encounter.Fight.ShowPrompt(LineError);
                return;
            }

            Lines = PointedLines;
            if (Lines.ListLine.Count >= LineCount)
            {
                CastAlong(SpellToCast.CreateAimedAlong(Lines));
                return;
            }

            AskNextLine();
            MapManager.sndConfirm.Play();
        }

        private void CastAlong(CastableSpell AimedSpell)
        {
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability,
                new CastSpellManeuver(AimedSpell, ActionsSpent), ActionCost));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Point at a creature or an object. Enter draws the line; Space casts with those drawn; Escape takes back.", new Vector2(40, 76), Color.LightGray);
            for (int A = 0; A < ListStartAnchor.Count; A++)
            {
                Color TextColor = Color.LightGray;
                string Line = "From " + ListStartAnchor[A].GetName();
                if (A == ActionMenuCursor)
                {
                    TextColor = Color.Yellow;
                    if (EndAnchor != null)
                    {
                        Line += " to " + EndAnchor.GetName();
                    }
                }

                TextHelper.DrawText(g, Line, new Vector2(40, 104 + A * 24), TextColor);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellLines(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
        }
    }
}
