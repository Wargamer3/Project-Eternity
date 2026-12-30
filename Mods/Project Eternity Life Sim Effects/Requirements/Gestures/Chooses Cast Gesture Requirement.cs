using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a character is about to cast a spell or to use an action, and its gesture is chosen. The usual choices run first (Effect Chains/Gestures), then the traits and
    // feats of the character, then the spell itself: the last one that chooses is right. What the spell does is known then, and so are its targets.
    public sealed class ChoosesCastGestureRequirement : LifeSimRequirement
    {
        public ChoosesCastGestureRequirement()
            : this(null)
        {
        }

        public ChoosesCastGestureRequirement(LifeSimCharacterParams Params)
            : base(ChoosesCastGestureRequirementName, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            ChoosesCastGestureRequirement NewRequirement = new ChoosesCastGestureRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
