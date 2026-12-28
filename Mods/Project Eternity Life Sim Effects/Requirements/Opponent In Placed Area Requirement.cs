using System.IO;
using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the creature the spell reaches stands in that one of the areas of the cast, in the order its user placed them, as the square that freezes and the one that
    // burns. A
    // creature in two of them counts in the first. Goes with the Spell Creature Reached moment.
    public sealed class OpponentInPlacedAreaRequirement : LifeSimRequirement
    {
        private int _Number = 1;

        public OpponentInPlacedAreaRequirement()
            : this(null)
        {
        }

        public OpponentInPlacedAreaRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent In Placed Area", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Number = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Number);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            SpellDamageArea CastArea = LastingSpell.CastArea;
            if (LastingSpell.ListZone.Count > 0 && LastingSpell.ListZone[0].IsPlaced())
            {
                CastArea = LastingSpell.ListZone[0].GetPlacedArea();
            }

            // Before the area is placed, as while the AI weighs the cast, the creature is the one it would be aimed at.
            if (CastArea == null)
            {
                return _Number == 1;
            }

            List<SpellDamageArea> ListPlacedArea = CastArea.GetPieces();
            Vector3 Position = CombatFrame.PositionIn(Params.BattleContext.Opponent, CastArea.Frame);
            return _Number <= ListPlacedArea.Count && CastArea.GetPieceAt(Position) == ListPlacedArea[_Number - 1];
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentInPlacedAreaRequirement NewRequirement = new OpponentInPlacedAreaRequirement(Params);
            NewRequirement._Number = _Number;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentInPlacedAreaRequirement CopyRequirement = (OpponentInPlacedAreaRequirement)Copy;
            _Number = CopyRequirement._Number;
        }

        #region Properties

        [Category("Area")]
        [Description("The number of the area, from 1.")]
        [DefaultValue(1)]
        public int Number
        {
            get
            {
                return _Number;
            }

            set
            {
                _Number = value;
            }
        }

        #endregion
    }
}
