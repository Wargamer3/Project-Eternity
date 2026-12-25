using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user learns the highest weakness of the creature on a success, and all its weaknesses, resistances and immunities on a critical success. Runs at the Spell Cast
    // moment.
    public sealed class SpellRevealsWeaknessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Reveals Weakness";

        public SpellRevealsWeaknessEffect()
            : base(Name, false)
        {
        }

        public SpellRevealsWeaknessEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new RevealedWeaknessFollowUp());
            return "Learns a weakness";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRevealsWeaknessEffect NewEffect = new SpellRevealsWeaknessEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
