using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Would Take Damage moment, valid when the character is among the creatures the effect threatens, whichever of them it would damage now, as in an area.
    public sealed class DamageThreatensCharacterRequirement : LifeSimRequirement
    {
        public DamageThreatensCharacterRequirement()
            : this(null)
        {
        }

        public DamageThreatensCharacterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Damage Threatens Character", Params)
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
            return Params.SpellCastContext.Trigger.ListThreatenedCreature.Contains(Params.BattleContext.Self);
        }

        public override BaseSkillRequirement Copy()
        {
            DamageThreatensCharacterRequirement NewRequirement = new DamageThreatensCharacterRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
