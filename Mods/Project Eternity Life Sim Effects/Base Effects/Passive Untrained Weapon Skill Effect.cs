using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character adds its level to its attacks with a weapon it isn't trained in.
    public sealed class PassiveUntrainedWeaponSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Untrained Weapon Skill";

        public PassiveUntrainedWeaponSkillEffect()
            : base(Name, false)
        {
        }

        public PassiveUntrainedWeaponSkillEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.AddsLevelWhenUntrained = true;
            return "Knows a bit of every weapon";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveUntrainedWeaponSkillEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
