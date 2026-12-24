using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends once the shield of its user is no longer raised. For a spell that raises it (Spell Raises Shield).
    public sealed class SpellLastsWithRaisedShieldEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasts With Raised Shield";

        public SpellLastsWithRaisedShieldEffect()
            : base(Name, false)
        {
        }

        public SpellLastsWithRaisedShieldEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.LastsWithRaisedShield = true;
            return "Ends with the raised shield";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellLastsWithRaisedShieldEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
