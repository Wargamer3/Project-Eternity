using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Uses An Action moment, valid when the creature takes the action during its own turn, unlike a reaction or an action another creature gives it.
    public sealed class ActionIsOnOwnTurnRequirement : LifeSimRequirement
    {
        public ActionIsOnOwnTurnRequirement()
            : this(null)
        {
        }

        public ActionIsOnOwnTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Action Is On Own Turn", Params)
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
            return Params.BattleContext.TriggeringAction.IsOnOwnTurn;
        }

        public override BaseSkillRequirement Copy()
        {
            return new ActionIsOnOwnTurnRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
