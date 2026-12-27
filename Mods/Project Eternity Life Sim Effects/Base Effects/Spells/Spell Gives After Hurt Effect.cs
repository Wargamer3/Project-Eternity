using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the skill gives for a time waits until the hurt that brought the moment about is taken, as temporary Hit Points it must not take. Runs at the Would Be Reduced To Zero
    // Hit Points moment.
    public sealed class SpellGivesAfterHurtEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Gives After Hurt";

        public SpellGivesAfterHurtEffect()
            : base(Name, false)
        {
        }

        public SpellGivesAfterHurtEffect(LifeSimCharacterParams Params)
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
            // A cast is also prepared without its trigger, to know what its user chooses.
            if (Params.SpellCastContext.Trigger != null)
            {
                Params.SpellCastContext.Outcome.GivesAfterHurt = Params.SpellCastContext.Trigger.Hurt;
            }

            return "Given after the hurt";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellGivesAfterHurtEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
