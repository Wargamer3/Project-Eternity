using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the action pays with its own life: it loses Hit Points equal to its level. Runs at the Spell Cast moment.
    public sealed class SpellUserLosesLevelHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Loses Level Hit Points";

        public SpellUserLosesLevelHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellUserLosesLevelHitPointsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellUserHitPointLossFollowUp());
            return "Costs Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUserLosesLevelHitPointsEffect NewEffect = new SpellUserLosesLevelHitPointsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
