using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action has the rank of the spell its user cast right before, for the effects that follow, as energy left over from it. Runs first, at the Spell Cast moment.
    public sealed class SpellHasLastCastRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Has Last Cast Rank";

        public SpellHasLastCastRankEffect()
            : base(Name, false)
        {
        }

        public SpellHasLastCastRankEffect(LifeSimCharacterParams Params)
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
            CastRecord LastCast = SpellCastContext.LastingSpell.SourceCastableSpell.Opening.LastCastRecord;
            if (LastCast == null)
            {
                return "No spell cast";
            }

            SpellCastContext.CastRank = LastCast.CastRank;
            SpellCastContext.HeightenSteps = SpellCastContext.CastSpell.GetHeightenSteps(LastCast.CastRank);
            return "Rank " + LastCast.CastRank;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHasLastCastRankEffect NewEffect = new SpellHasLastCastRankEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
