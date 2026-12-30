using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell moves its zone at the start of each of its turns, without an action, as far as Life Sim Spell Zone Move says.
    public sealed class SpellZoneMovesEachTurnEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Moves Each Turn";

        public SpellZoneMovesEachTurnEffect()
            : base(Name, false)
        {
        }

        public SpellZoneMovesEachTurnEffect(LifeSimCharacterParams Params)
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
            return Params.SpellCastContext.LastingSpell != null;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.SustainRules.MovesZoneEachTurn = true;
            return "Moves each turn";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellZoneMovesEachTurnEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
