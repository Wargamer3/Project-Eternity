using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The next check of the user of the action uses the d20 kept by the spell that grants the action. Added at the Spell Cast moment, for an action that can only be used
    // with the Life Sim Granting Spell Keeps Roll requirement.
    public sealed class SpellUsesKeptRollEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Uses Kept Roll";

        public SpellUsesKeptRollEffect()
            : base(Name, false)
        {
        }

        public SpellUsesKeptRollEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellKeptRollFollowUp());
            return "Uses the kept roll";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellUsesKeptRollEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
