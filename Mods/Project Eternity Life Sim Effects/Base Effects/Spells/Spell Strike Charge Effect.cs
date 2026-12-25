using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Before the Strike that delivers the spell, its user Strides next to its target along the line the spell would fill, as far as that line goes, through its enemies and
    // without reactions. Runs at the Shapes Spell moment, before Life Sim Spell Delivered By Strike takes the line away.
    public sealed class SpellStrikeChargeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Charge";

        public SpellStrikeChargeEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeChargeEffect(LifeSimCharacterParams Params)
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
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            GrantedMoveRules ChargeRules = new GrantedMoveRules();
            ChargeRules.AllowedMoves = GrantedMoveRules.Moves.Stride;
            ChargeRules.IsStraight = true;
            ChargeRules.ComesBeforeEffects = true;
            ChargeRules.IsNeeded = true;
            ChargeRules.Distance = GrantedMoveRules.Distances.Feet;
            ChargeRules.DistanceFeet = SpellCastContext.AreaFeet;
            ChargeRules.ProvokesReactions = false;
            ChargeRules.Crossing = GrantedMoveRules.Crossings.EveryCreature;
            ChargeRules.Ending = GrantedMoveRules.Endings.NextToTarget;
            SpellCastContext.RangeFeet = SpellCastContext.AreaFeet;
            SpellCastContext.ListGrantedMove.Add(ChargeRules);
            return "Charges along the line";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeChargeEffect NewEffect = new SpellStrikeChargeEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
