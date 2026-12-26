using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check of the action is an attack: it has the multiple attack penalty and counts for it, as an underhanded trick.
    public sealed class SpellCheckIsAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Is Attack";

        public SpellCheckIsAttackEffect()
            : base(Name, false)
        {
        }

        public SpellCheckIsAttackEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.UserCheck.IsAttack = true;
            return "Counts as an attack";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCheckIsAttackEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
