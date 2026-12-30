using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The being the spell calls (Spell Incarnate Being) stands in the spaces of others, as a swarm. Added after that effect.
    public sealed class SpellBeingSharesSpacesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Being Shares Spaces";

        public SpellBeingSharesSpacesEffect()
            : base(Name, false)
        {
        }

        public SpellBeingSharesSpacesEffect(LifeSimCharacterParams Params)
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
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.Incarnate != null)
            {
                SpellCastContext.Incarnate.SharesSpaces = true;
            }

            return "Shares spaces";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellBeingSharesSpacesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
