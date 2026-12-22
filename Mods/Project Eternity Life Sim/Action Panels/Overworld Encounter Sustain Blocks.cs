using System;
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
    /// Moves the blocks of a spell as its user Sustains it: Up and Down go from block to block, the pointer and Page Up and Page Down say where the one chosen goes, and
    /// Enter moves it. Space Sustains the spell with the moves chosen, or none; the last move Sustains it at once. Escape takes back the last move, then declines.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSustainBlocks : OverworldEncounterPanel
    {
        private static readonly Color BlockColor = new Color(120, 200, 255, 200);
        private static readonly Color MovedColor = new Color(120, 255, 160, 200);

        private readonly ActiveSpell SustainedSpell;
        private readonly SustainOrder Order;
        private readonly List<BarrierSection> ListBlock;
        private Vector3 PointedPoint;
        private bool HasPointedPoint;
        private int HeightFeet;

        public ActionPanelOverworldEncounterSustainBlocks(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActiveSpell SustainedSpell, SustainOrder Order)
            : base("OverworldEncounterSustainBlocks", Owner, MapManager, Panels, Encounter, Character)
        {
            this.SustainedSpell = SustainedSpell;
            this.Order = Order;
            ListBlock = new List<BarrierSection>();
        }

        public override void OnSelect()
        {
            Order.ListBlockMove.Clear();
            HasPointedPoint = false;
            ChooseFirstBlock();
        }

        // The blocks still standing that this Sustain hasn't moved yet, the first one chosen.
        private void ChooseFirstBlock()
        {
            ListBlock.Clear();
            foreach (BarrierSection Block in SustainedSpell.ListBarrier[0].ListSection)
            {
                bool HasMoved = false;
                foreach (BlockMove ChosenMove in Order.ListBlockMove)
                {
                    HasMoved |= ChosenMove.Block == Block;
                }

                if (!Block.IsDestroyed && !HasMoved)
                {
                    ListBlock.Add(Block);
                }
            }

            ActionMenuCursor = 0;
            HeightFeet = 0;
            Encounter.Fight.LastResult = "Move up to " + SustainedSpell.SustainRules.MovedBlockCount + " blocks of " + SustainedSpell.CastSpell.Name + " "
                + SustainedSpell.SustainRules.BlockMoveFeet + " feet, " + Order.ListBlockMove.Count + " moved.";
        }

        public override void DoUpdate(GameTime Time)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            if (Owner.CancelPressed())
            {
                if (Order.ListBlockMove.Count == 0)
                {
                    RemoveFromPanelList(this);
                    Owner.EndKeys();
                    return;
                }

                Order.ListBlockMove.RemoveAt(Order.ListBlockMove.Count - 1);
                ChooseFirstBlock();
            }

            Owner.Session.WatchFight(Character);
            if (ReadPointerTarget(null, true, out ChunkSurfaceHit Hit))
            {
                HasPointedPoint = true;
                PointedPoint = ChunkOrigin.Rebase(GetHitPointForCharacter(Hit), CombatFrame.FrameOf(Character), SustainedSpell.ListBarrier[0].Frame);
            }

            if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                HeightFeet = 0;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListBlock.Count)
            {
                ActionMenuCursor++;
                HeightFeet = 0;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.PageUp) || ActiveInputManager.InputRButtonPressed())
            {
                HeightFeet += 5;
            }
            else if (Owner.KeyPressed(Keys.PageDown) || ActiveInputManager.InputLButtonPressed())
            {
                HeightFeet -= 5;
            }

            AddPreview();
            if (Owner.KeyPressed(Keys.Space))
            {
                SustainWithMoves();
            }
            else if (ListBlock.Count > 0 && HasPointedPoint && !PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                MoveChosenBlock();
            }

            Owner.EndKeys();
        }

        // Where the chosen block goes: toward the pointed place, no farther than it moves, as much higher or lower than it is now as asked.
        private Vector3 GetBlockDestination()
        {
            Vector3 Foot = ListBlock[ActionMenuCursor].GetBlockFoot();
            float RiseUnits = PracticeMath.ToUnits(HeightFeet);
            float MoveUnits = PracticeMath.ToUnits(SustainedSpell.SustainRules.BlockMoveFeet);
            float GroundUnits = MathF.Sqrt(Math.Max(0f, MoveUnits * MoveUnits - RiseUnits * RiseUnits));
            Vector3 Step = PointedPoint - Foot;
            Step.Z = 0f;
            if (Step.Length() > GroundUnits)
            {
                Step *= GroundUnits / Step.Length();
            }

            return Foot + Step + Vector3.UnitZ * RiseUnits;
        }

        private void MoveChosenBlock()
        {
            BlockMove ChosenMove = new BlockMove(ListBlock[ActionMenuCursor], GetBlockDestination());
            string MoveError = BlockBarrierRules.GetMoveError(Encounter.Fight, SustainedSpell, SustainedSpell.ListBarrier[0], ChosenMove, Order.ListBlockMove);
            if (MoveError.Length > 0)
            {
                Encounter.Fight.LastResult = "It can't move there: " + MoveError;
                return;
            }

            Order.ListBlockMove.Add(ChosenMove);
            ChooseFirstBlock();
            if (Order.ListBlockMove.Count == SustainedSpell.SustainRules.MovedBlockCount)
            {
                SustainWithMoves();
            }
        }

        private void SustainWithMoves()
        {
            if (!Encounter.SustainSpell(Character, SustainedSpell, Order))
            {
                return;
            }

            MapManager.sndConfirm.Play();
            RemoveFromPanelList(this);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        private void AddPreview()
        {
            Vector3 Shift = ChunkOrigin.Shift(SustainedSpell.ListBarrier[0].Frame);
            int SideFeet = SustainedSpell.ListBarrier[0].Form.SectionLengthFeet;
            foreach (BlockMove ChosenMove in Order.ListBlockMove)
            {
                BarrierPlacementCursor.AddBlock(MapManager, ChosenMove.Destination, SideFeet, Shift, MovedColor);
            }

            if (ListBlock.Count > 0)
            {
                BarrierPlacementCursor.AddBlock(MapManager, ListBlock[ActionMenuCursor].GetBlockFoot(), SideFeet, Shift, BlockColor);
                if (HasPointedPoint)
                {
                    BarrierPlacementCursor.AddBlock(MapManager, GetBlockDestination(), SideFeet, Shift, MovedColor);
                }
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Block " + (ActionMenuCursor + 1) + " of " + ListBlock.Count + "    height " + HeightFeet
                + " ft.    Up / Down choose    Page Up / Page Down raise and lower    Enter moves    Space Sustains", new Vector2(40, 76), Color.LightGray);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSustainBlocks(Owner, MapManager, ListActionMenuChoice, Encounter, Character, SustainedSpell, Order);
        }
    }
}
