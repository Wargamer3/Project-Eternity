using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // If the next action of the spell user is to cast a spell with a range, that spell starts from the target of this action instead of from its user, as from an animal it
    // casts through. Runs at the Spell Cast moment.
    public sealed class SpellConduitEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Conduit";

        public SpellConduitEffect()
            : base(Name, false)
        {
        }

        public SpellConduitEffect(LifeSimCharacterParams Params)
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
            if (Params.SpellCastContext.Target != null)
            {
                Params.BattleContext.Self.Combat.SpellConduit = Params.SpellCastContext.Target;
            }

            return "Conduit";
        }

        protected override BaseEffect DoCopy()
        {
            SpellConduitEffect NewEffect = new SpellConduitEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
