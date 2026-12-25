using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is flying.
    public sealed class CharacterFlyingRequirement : LifeSimRequirement
    {
        public CharacterFlyingRequirement()
            : this(null)
        {
        }

        public CharacterFlyingRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Flying", Params)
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
            return OverworldEncounter.IsHoldingFlight(Params.BattleContext.Self);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterFlyingRequirement NewRequirement = new CharacterFlyingRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
