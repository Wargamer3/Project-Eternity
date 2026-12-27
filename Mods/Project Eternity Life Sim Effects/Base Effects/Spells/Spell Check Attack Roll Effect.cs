using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check of the action's user is an attack roll with the weapon it holds, as to help an ally strike. Goes after Life Sim Spell User Check.
    public sealed class SpellCheckAttackRollEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Attack Roll";

        public SpellCheckAttackRollEffect()
            : base(Name, false)
        {
        }

        public SpellCheckAttackRollEffect(LifeSimCharacterParams Params)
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
            return Params.SpellCastContext.Outcome.UserCheck != null;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserCheck.UsesAttackRoll = true;
            return "Attack roll";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCheckAttackRollEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
