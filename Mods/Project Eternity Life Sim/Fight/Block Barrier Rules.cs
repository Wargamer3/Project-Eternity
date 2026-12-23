using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The blocks of a spell, as cubes of stone that float where its user moves them: where one can stand, how it moves with the creatures standing on it, and how it
    // crumbles once it is out of the spell's range.
    public static class BlockBarrierRules
    {
        // Why the block can't move there, empty when it can: too far, out of the spell's range, or not in open space. The blocks the same Sustain moves before it
        // already stand where they go.
        public static string GetMoveError(Skirmish Fight, ActiveSpell BlockSpell, SpellBarrier BlockBarrier, BlockMove Move, List<BlockMove> ListEarlierMove)
        {
            if (Move.Block.IsDestroyed)
            {
                return "that block is destroyed.";
            }

            Vector3 Offset = Move.Destination - Move.Block.GetBlockFoot();
            if (Offset.Length() > PracticeMath.ToUnits(BlockSpell.SustainRules.BlockMoveFeet + .5f))
            {
                return "it moves up to " + BlockSpell.SustainRules.BlockMoveFeet + " feet.";
            }

            if (IsOutOfRange(BlockSpell, BlockBarrier, Move.Destination))
            {
                return "it would be out of the spell's range.";
            }

            BarrierSection MovedBlock = Move.Block.CreateMoved(Offset);
            List<BarrierSection> ListOtherBlock = new List<BarrierSection>(BlockBarrier.ListSection);
            foreach (BlockMove EarlierMove in ListEarlierMove)
            {
                if (EarlierMove.Block == Move.Block)
                {
                    return "each block moves once.";
                }

                ListOtherBlock.Remove(EarlierMove.Block);
                ListOtherBlock.Add(EarlierMove.Block.CreateMoved(EarlierMove.Destination - EarlierMove.Block.GetBlockFoot()));
            }

            foreach (BarrierSection OtherBlock in ListOtherBlock)
            {
                if (OtherBlock != Move.Block && !OtherBlock.IsDestroyed && AreOverlapping(OtherBlock, MovedBlock))
                {
                    return "another block stands there.";
                }
            }

            return BarrierPlacementRules.GetOpenSpaceError(Fight, BlockBarrier.Frame, MovedBlock, GetRiders(Fight, BlockBarrier, Move.Block));
        }

        // Moves the block, and the creatures standing on it with it.
        public static void MoveBlock(Skirmish Fight, SpellBarrier BlockBarrier, BlockMove Move)
        {
            Vector3 Offset = Move.Destination - Move.Block.GetBlockFoot();
            List<PlayerCharacter> ListRider = GetRiders(Fight, BlockBarrier, Move.Block);
            BlockBarrier.ReplaceSection(Move.Block, Move.Block.CreateMoved(Offset));
            foreach (PlayerCharacter Rider in ListRider)
            {
                Rider.Movement.PlaceAt(Rider.Position + Offset);
                Rider.Combat.Fall.Reset(Rider, Rider.Position.Z);
            }
        }

        // The living creatures standing on top of the block.
        public static List<PlayerCharacter> GetRiders(Skirmish Fight, SpellBarrier BlockBarrier, BarrierSection Block)
        {
            List<PlayerCharacter> ListRider = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                Vector3 FootPoint = CombatFrame.PositionIn(Combatant, BlockBarrier.Frame);
                bool IsOnTop = Math.Abs(FootPoint.Z - Block.Start.Z) <= PracticeMath.ToUnits(1f);
                if (!Combatant.Combat.Dead && IsOnTop && Block.GetGroundDistance(FootPoint) <= 0f)
                {
                    ListRider.Add(Combatant);
                }
            }

            return ListRider;
        }

        // The movable blocks of every spell of the fight farther from its user than the spell's range crumble, and a spell without a block left ends. Blocks that stay where
        // they were raised don't depend on their user anymore.
        public static void CrumbleFarBlocks(Skirmish Fight)
        {
            foreach (SpellBarrier BlockBarrier in Fight.GetSpellBarriers())
            {
                ActiveSpell BlockSpell = BlockBarrier.SourceSpell;
                if (BlockBarrier.Form.Shape != SpellBarrierForm.Shapes.Blocks || BlockSpell.SustainRules.BlockMoveFeet == 0)
                {
                    continue;
                }

                bool HasBlockLeft = false;
                foreach (BarrierSection Block in BlockBarrier.ListSection)
                {
                    if (!Block.IsDestroyed && IsOutOfRange(BlockSpell, BlockBarrier, Block.GetBlockFoot()))
                    {
                        Block.IsDestroyed = true;
                        Block.HitPoints = 0;
                        Fight.Report(new CombatLogLine().AddText("A block of ").AddAction(BlockSpell.CastSpell.Name).AddText(" crumbles, out of range."));
                    }

                    HasBlockLeft |= !Block.IsDestroyed;
                }

                if (!HasBlockLeft)
                {
                    BlockSpell.SpellUser.ActiveSpells.EndSpell(BlockSpell);
                }
            }
        }

        private static bool IsOutOfRange(ActiveSpell BlockSpell, SpellBarrier BlockBarrier, Vector3 Foot)
        {
            Vector3 SpellUserPosition = CombatFrame.PositionIn(BlockSpell.SpellUser, BlockBarrier.Frame);
            return Vector3.Distance(Foot, SpellUserPosition) > PracticeMath.ToUnits(BlockSpell.RangeFeet + 5f);
        }

        public static bool AreOverlapping(BarrierSection First, BarrierSection Second)
        {
            Vector3 Gap = First.GetBlockFoot() - Second.GetBlockFoot();
            float SideUnits = First.SpanUnits - 1f;
            return Math.Abs(Gap.X) < SideUnits && Math.Abs(Gap.Y) < SideUnits && Math.Abs(Gap.Z) < First.ThicknessUnits - 1f;
        }
    }
}
