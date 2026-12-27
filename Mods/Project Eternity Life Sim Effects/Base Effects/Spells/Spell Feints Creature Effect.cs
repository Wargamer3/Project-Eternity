using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user Feints each creature the spell or the action reached, however far it is. Added at the Spell Cast moment.
    public sealed class SpellFeintsCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Feints Creature";

        public SpellFeintsCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellFeintsCreatureEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellFeintFollowUp(RollNames.Perception));
            return "Feints";
        }

        protected override BaseEffect DoCopy()
        {
            SpellFeintsCreatureEffect NewEffect = new SpellFeintsCreatureEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
