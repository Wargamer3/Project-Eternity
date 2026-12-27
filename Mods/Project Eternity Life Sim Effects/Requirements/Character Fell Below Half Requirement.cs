using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage the character just took brought it below half its maximum Hit Points. At the Took Damage moment.
    public sealed class CharacterFellBelowHalfRequirement : LifeSimRequirement
    {
        public CharacterFellBelowHalfRequirement()
            : this(null)
        {
        }

        public CharacterFellBelowHalfRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Fell Below Half", Params)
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
            PlayerCharacter Self = Params.BattleContext.Self;
            int HitPointsBefore = Self.CurrentHP + Params.DamageContext.DamageTaken;
            return Self.CurrentHP > 0 && Self.CurrentHP * 2 < Self.MaxHP && HitPointsBefore * 2 >= Self.MaxHP;
        }

        public override BaseSkillRequirement Copy()
        {
            return new CharacterFellBelowHalfRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
