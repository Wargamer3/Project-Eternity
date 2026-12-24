using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Would Take Damage moment, valid when the damage comes from a spell, or from a magical Strike.
    public sealed class IncomingDamageMagicalRequirement : LifeSimRequirement
    {
        public IncomingDamageMagicalRequirement()
            : this(null)
        {
        }

        public IncomingDamageMagicalRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Incoming Damage Magical", Params)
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
            switch (Params.DamageContext.Kind)
            {
                case LifeSimDamageContext.DamageKinds.Strike:
                    return Params.BattleContext.Roll.IsMagical;

                case LifeSimDamageContext.DamageKinds.Persistent:
                    return false;

                default:
                    return true;
            }
        }

        public override BaseSkillRequirement Copy()
        {
            IncomingDamageMagicalRequirement NewRequirement = new IncomingDamageMagicalRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
