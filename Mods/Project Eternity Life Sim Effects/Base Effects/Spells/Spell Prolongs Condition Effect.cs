using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell makes the worst timed condition of each creature it reaches last one more round, once for each condition, as a familiar that keeps a misery alive. Added at the
    // Spell Cast moment.
    public sealed class SpellProlongsConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Prolongs Condition";

        public SpellProlongsConditionEffect()
            : base(Name, false)
        {
        }

        public SpellProlongsConditionEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellProlongedConditionFollowUp());
            return "Prolongs a condition";
        }

        protected override BaseEffect DoCopy()
        {
            SpellProlongsConditionEffect NewEffect = new SpellProlongsConditionEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
