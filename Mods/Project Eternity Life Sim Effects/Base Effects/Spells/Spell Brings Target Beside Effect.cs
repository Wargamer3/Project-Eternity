using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reaches appears in a free space beside the spell user, from wherever it is. Runs at the Spell Cast moment.
    public sealed class SpellBringsTargetBesideEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Brings Target Beside";

        public SpellBringsTargetBesideEffect()
            : base(Name, false)
        {
        }

        public SpellBringsTargetBesideEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellTargetReturnFollowUp());
            return "Brings its target";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellBringsTargetBesideEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
