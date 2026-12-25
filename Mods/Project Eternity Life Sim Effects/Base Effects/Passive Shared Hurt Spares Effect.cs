using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When one effect hurts both the character and the companion that lives by its life, they take the lesser of the two amounts instead of the greater: it costs the reaction
    // they share.
    public sealed class PassiveSharedHurtSparesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Shared Hurt Spares";

        public PassiveSharedHurtSparesEffect()
            : base(Name, false)
        {
        }

        public PassiveSharedHurtSparesEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Vitality.SparesWorst = true;
            return "The lesser hurt counts";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSharedHurtSparesEffect NewEffect = new PassiveSharedHurtSparesEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
