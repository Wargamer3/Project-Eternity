using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When two creatures the spell affects save against the same effect, and one critically fails while the other succeeds, both fail instead. Added at the Spell Cast
    // moment.
    public sealed class SpellSharesFailedSavesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shares Failed Saves";

        public SpellSharesFailedSavesEffect()
            : base(Name, false)
        {
        }

        public SpellSharesFailedSavesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.SharesFailedSaves = true;
            return "Shares failed saves";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellSharesFailedSavesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
