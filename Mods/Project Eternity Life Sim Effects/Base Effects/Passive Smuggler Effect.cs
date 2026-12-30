using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The guards have a harder time to find what the character hides.
    public sealed class PassiveSmugglerEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Smuggler";

        public PassiveSmugglerEffect()
            : base(Name, false)
        {
        }

        public PassiveSmugglerEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.TheftTraining.IsSmuggler = true;
            return "Smuggler";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSmugglerEffect NewEffect = new PassiveSmugglerEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
