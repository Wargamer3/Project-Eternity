using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Uses An Action moment, valid when the action that starts isn't the one the user of the spell named as it cast it (Spell Names Action).
    public sealed class ActionDiffersFromNamedRequirement : LifeSimRequirement
    {
        public ActionDiffersFromNamedRequirement()
            : this(null)
        {
        }

        public ActionDiffersFromNamedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Action Differs From Named", Params)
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
            return !Params.SpellCastContext.LastingSpell.Naming.IsActionNamed(Params.BattleContext.TriggeringAction);
        }

        public override BaseSkillRequirement Copy()
        {
            return new ActionDiffersFromNamedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
