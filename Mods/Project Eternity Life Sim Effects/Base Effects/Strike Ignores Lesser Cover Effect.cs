using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lesser cover of the target gives it nothing against the Strike. Runs at the Before Strike Roll moment.
    public sealed class StrikeIgnoresLesserCoverEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Ignores Lesser Cover";

        public StrikeIgnoresLesserCoverEffect()
            : base(Name, false)
        {
        }

        public StrikeIgnoresLesserCoverEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.IgnoresLesserCover = true;
            return "Ignores lesser cover";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeIgnoresLesserCoverEffect NewEffect = new StrikeIgnoresLesserCoverEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
