using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that succeeds at its save against the spell keeps at least that result each time it saves against it again, and one that critically succeeds isn't affected by
    // it anymore, as an illusion it sees through.
    public sealed class SpellKeepsSaveSuccessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Save Success";

        public SpellKeepsSaveSuccessEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsSaveSuccessEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.KeepsSaveSuccess = true;
            return "Keeps the success";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellKeepsSaveSuccessEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
