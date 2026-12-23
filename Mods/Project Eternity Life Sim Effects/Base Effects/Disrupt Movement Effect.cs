using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction Strike of the character stops the move of the opponent, or its action.
    public sealed class DisruptMovementEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Disrupt Movement";

        public DisruptMovementEffect()
            : base(Name, false)
        {
        }

        public DisruptMovementEffect(LifeSimCharacterParams Params)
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
            Params.WatcherReactionContext.InterruptsCreature = true;

            return "Move or action disrupted";
        }

        protected override BaseEffect DoCopy()
        {
            DisruptMovementEffect NewEffect = new DisruptMovementEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
