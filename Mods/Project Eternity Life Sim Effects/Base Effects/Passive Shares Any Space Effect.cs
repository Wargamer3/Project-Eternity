using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character goes through any creature and can stop in its space, as a swarm. Added at the Refresh Passive Bonuses moment.
    public sealed class PassiveSharesAnySpaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Shares Any Space";

        public PassiveSharesAnySpaceEffect()
            : base(Name, false)
        {
        }

        public PassiveSharesAnySpaceEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.SpaceSharing.AllowAnySpace();
            return "Shares any space";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveSharesAnySpaceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
