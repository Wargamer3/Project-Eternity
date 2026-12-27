using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last move the spell gives goes in a straight line through walls and rocks, as if they weren't there, but not through creatures nor the barriers of spells. Runs
    // at the Spell Cast moment, after the move.
    public sealed class SpellMovePassesSolidsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Move Passes Solids";

        public SpellMovePassesSolidsEffect()
            : base(Name, false)
        {
        }

        public SpellMovePassesSolidsEffect(LifeSimCharacterParams Params)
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
            LastMoveRules.AllowedMoves = GrantedMoveRules.Moves.Passage;
            return "Goes through solids";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellMovePassesSolidsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
