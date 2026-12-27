using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage dice of the enemies of the character, and of what belongs to nobody, all show 1 against it. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveTakesLeastDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Takes Least Damage";

        public PassiveTakesLeastDamageEffect()
            : base(Name, false)
        {
        }

        public PassiveTakesLeastDamageEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.TakesLeastDamage = true;
            return "Least damage";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveTakesLeastDamageEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
