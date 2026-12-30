using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user attempts a counteract check against the strongest spell that helps the target. On a success, the spell isn't ended: it helps the spell user too, for
    // half the time it had left. Added at the Spell Cast moment.
    public sealed class SpellStealsEffectEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Steals Effect";

        public SpellStealsEffectEffect()
            : base(Name, false)
        {
        }

        public SpellStealsEffectEffect(LifeSimCharacterParams Params)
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
            SpellCastContext.ListFollowUp.Add(new SpellTheftFollowUp());
            return "Steals an effect";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellStealsEffectEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
