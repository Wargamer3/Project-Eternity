using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last move the spell gives can also be made under the ground, in a straight line, at the burrow Speed of the creature: under what stands on the way, but not
    // through rock, water nor the floor of a building. It comes out at the end. Runs at the Spell Cast moment, after the move, which can allow nothing else.
    public sealed class SpellMoveCanBurrowEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Move Can Burrow";

        public SpellMoveCanBurrowEffect()
            : base(Name, false)
        {
        }

        public SpellMoveCanBurrowEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<GrantedMoveRules> ListGrantedMove = Params.SpellCastContext.ListGrantedMove;
            if (ListGrantedMove.Count == 0)
            {
                return "No move";
            }

            GrantedMoveRules LastMoveRules = ListGrantedMove[ListGrantedMove.Count - 1];
            LastMoveRules.AllowedMoves |= GrantedMoveRules.Moves.Burrow;
            return "Burrows";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellMoveCanBurrowEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
