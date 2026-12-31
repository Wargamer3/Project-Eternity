using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user goes last in the order of the fight, as one that lets its foes begin. Runs at the Spell Cast moment, for an action used as initiative is rolled.
    public sealed class SpellUserGoesLastEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Goes Last";

        public SpellUserGoesLastEffect()
            : base(Name, false)
        {
        }

        public SpellUserGoesLastEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Aftermath.GoesLast = true;
            return "Goes last";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellUserGoesLastEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
