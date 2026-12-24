using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell Points Out the creatures it reaches to its allies. Runs at the Spell Cast moment.
    public sealed class SpellPointOutEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Point Out";

        public SpellPointOutEffect()
            : base(Name, false)
        {
        }

        public SpellPointOutEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellPointOutFollowUp());
            return "Point Out";
        }

        protected override BaseEffect DoCopy()
        {
            SpellPointOutEffect NewEffect = new SpellPointOutEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
