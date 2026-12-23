using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At a moment the creatures of the fight are asked about, what the skill of the lasting spell gives goes to the creature that answers instead of the one that brought the
    // moment about.
    public sealed class SpellActsOnReactorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Acts On Reactor";

        public SpellActsOnReactorEffect()
            : base(Name, false)
        {
        }

        public SpellActsOnReactorEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ActsOnReactor = true;
            return "Acts on the reactor";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellActsOnReactorEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
