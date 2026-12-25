using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion that lives by the life of the spell user teleports to a free space beside it. Runs at the Spell Cast moment.
    public sealed class SpellBringsCompanionBesideEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Brings Companion Beside";

        public SpellBringsCompanionBesideEffect()
            : base(Name, false)
        {
        }

        public SpellBringsCompanionBesideEffect(LifeSimCharacterParams Params)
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
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.ListFollowUp.Add(new SpellCompanionReturnFollowUp());
            return "Brings the companion back";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBringsCompanionBesideEffect NewEffect = new SpellBringsCompanionBesideEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
