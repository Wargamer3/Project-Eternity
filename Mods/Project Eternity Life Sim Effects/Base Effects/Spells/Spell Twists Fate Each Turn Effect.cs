using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once on each of its turns, each creature the spell affects rolls twice its first attack roll or skill check against another one the spell affects and keeps the
    // better, or has that one roll its first save against it twice and keep the worse. Added at the Spell Cast moment.
    public sealed class SpellTwistsFateEachTurnEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Twists Fate Each Turn";

        public SpellTwistsFateEachTurnEffect()
            : base(Name, false)
        {
        }

        public SpellTwistsFateEachTurnEffect(LifeSimCharacterParams Params)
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
            LastingSpell.TurnFate = new SpellTurnFate();
            return "Twists fate each turn";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellTwistsFateEachTurnEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
