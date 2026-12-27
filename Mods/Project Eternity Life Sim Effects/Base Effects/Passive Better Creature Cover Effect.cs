using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The cover that creatures give the character is one degree better: standard instead of lesser, greater instead of standard.
    public sealed class PassiveBetterCreatureCoverEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Better Creature Cover";

        public PassiveBetterCreatureCoverEffect()
            : base(Name, false)
        {
        }

        public PassiveBetterCreatureCoverEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.ImprovesCreatureCover = true;
            return "Better cover from creatures";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveBetterCreatureCoverEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
