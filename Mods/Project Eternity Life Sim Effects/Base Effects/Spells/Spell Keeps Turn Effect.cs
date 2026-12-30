using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, a new turn of its user follows each of its turns: nobody else has one, as time stopped for them. In real time, everybody goes on. Added at the
    // Spell Cast moment.
    public sealed class SpellKeepsTurnEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Turn";

        public SpellKeepsTurnEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsTurnEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.KeepsTurn = true;
            return "Keeps the turn";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellKeepsTurnEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
