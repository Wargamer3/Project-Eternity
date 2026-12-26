using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike is with a weapon the character is familiar with, at a level where its critical hits have their critical specialization effect.
    public sealed class StrikeWeaponFamiliarRequirement : LifeSimRequirement
    {
        public StrikeWeaponFamiliarRequirement()
            : this(null)
        {
        }

        public StrikeWeaponFamiliarRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Familiar", Params)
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
            LifeSimBattleContext BattleContext = Params.BattleContext;
            return BattleContext.Roll.Weapon != null && BattleContext.Self.Combat.HasFamiliarSpecialization(BattleContext.Roll.Weapon);
        }

        public override BaseSkillRequirement Copy()
        {
            return new StrikeWeaponFamiliarRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
