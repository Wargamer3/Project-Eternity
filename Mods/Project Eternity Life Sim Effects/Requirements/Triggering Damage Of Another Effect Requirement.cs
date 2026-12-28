using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the damage comes from something else than the spell that answers it, which would otherwise answer its own damage without end.
    public sealed class TriggeringDamageOfAnotherEffectRequirement : LifeSimRequirement
    {
        public TriggeringDamageOfAnotherEffectRequirement()
            : this(null)
        {
        }

        public TriggeringDamageOfAnotherEffectRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Damage Of Another Effect", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.DamageContext.EffectName != Params.SpellCastContext.LastingSpell.CastSpell.Name;
        }

        public override BaseSkillRequirement Copy()
        {
            return new TriggeringDamageOfAnotherEffectRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
