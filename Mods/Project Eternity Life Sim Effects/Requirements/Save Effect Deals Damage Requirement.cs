using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to a save, valid when the effect saved against deals damage.
    public sealed class SaveEffectDealsDamageRequirement : LifeSimRequirement
    {
        public SaveEffectDealsDamageRequirement()
            : this(null)
        {
        }

        public SaveEffectDealsDamageRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Effect Deals Damage", Params)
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
            return Params.SaveContext.Save.Effect.ListDamageType.Count > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            SaveEffectDealsDamageRequirement NewRequirement = new SaveEffectDealsDamageRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
