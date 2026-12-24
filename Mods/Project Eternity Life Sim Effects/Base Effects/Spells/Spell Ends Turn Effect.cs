using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The turn of the spell user is over once everything the spell does is: it loses its remaining actions. Runs at the Spell Cast moment.
    public sealed class SpellEndsTurnEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends Turn";

        public SpellEndsTurnEffect()
            : base(Name, false)
        {
        }

        public SpellEndsTurnEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Aftermath.EndsTurn = true;
            return "Ends the turn";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsTurnEffect NewEffect = new SpellEndsTurnEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
