using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the action looks from the place of the spell that grants the action (Spell Viewpoint), or with its own eyes again.
    public sealed class SpellSwitchesViewpointEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Switches Viewpoint";

        public SpellSwitchesViewpointEffect()
            : base(Name, false)
        {
        }

        public SpellSwitchesViewpointEffect(LifeSimCharacterParams Params)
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
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.SwitchesViewpoint = true;
            return "Switches eyes";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellSwitchesViewpointEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
