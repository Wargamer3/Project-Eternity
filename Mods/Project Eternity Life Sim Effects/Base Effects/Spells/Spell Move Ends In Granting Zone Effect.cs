using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last move of the action must end in the zone of the spell that grants the action.
    public sealed class SpellMoveEndsInGrantingZoneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Move Ends In Granting Zone";

        public SpellMoveEndsInGrantingZoneEffect()
            : base(Name, false)
        {
        }

        public SpellMoveEndsInGrantingZoneEffect(LifeSimCharacterParams Params)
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
            LastMoveRules.EndsInGrantingZone = true;
            return "Ends in the zone";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellMoveEndsInGrantingZoneEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
