using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can Feint a creature within the range increment of a weapon it holds to throw. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveThrownFeintEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Thrown Feint";

        public PassiveThrownFeintEffect()
            : base(Name, false)
        {
        }

        public PassiveThrownFeintEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.FeintsWithThrownWeapons = true;
            return "Feints with thrown weapons";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveThrownFeintEffect NewEffect = new PassiveThrownFeintEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
