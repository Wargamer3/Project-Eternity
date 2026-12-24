using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature needs lands or discarded cards to be summoned.
    /// </summary>
    public sealed class HasSummoningConditionsRequirement : SorcererStreetRequirement
    {
        public HasSummoningConditionsRequirement()
            : this(null)
        {
        }

        public HasSummoningConditionsRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Has Summoning Conditions", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.GlobalContext.SelfCreature.Creature.HasSummoningConditions();
        }

        public override BaseSkillRequirement Copy()
        {
            return new HasSummoningConditionsRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
