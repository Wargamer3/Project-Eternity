using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Outside a fight, a spell with an emanation reaches its user and the allies in it, instead of needing a fight.
    public sealed class SpellGathersAlliesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Gathers Allies";

        public SpellGathersAlliesEffect()
            : base(Name, false)
        {
        }

        public SpellGathersAlliesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.GathersAllies = true;
            return "Gathers allies";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellGathersAlliesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
