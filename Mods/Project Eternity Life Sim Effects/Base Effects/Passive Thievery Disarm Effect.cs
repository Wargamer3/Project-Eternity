using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can Disarm with Thievery instead of Athletics, which leaves the creature open to its next attack. It uses the better of the two. Runs at the Refresh
    // Passive Bonuses moment.
    public sealed class PassiveThieveryDisarmEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Thievery Disarm";

        public PassiveThieveryDisarmEffect()
            : base(Name, false)
        {
        }

        public PassiveThieveryDisarmEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.DisarmsWithThievery = true;
            return "Disarms with Thievery";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveThieveryDisarmEffect NewEffect = new PassiveThieveryDisarmEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
