using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell its user has waiting takes effect on the creature, for its user's reaction, and the action that kept its place ends. Nothing happens while its user has no
    // reaction. Added at a moment of a zone, as Spell Zone Enter.
    public sealed class SpellReleasesWaitingCastEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Releases Waiting Cast";

        public SpellReleasesWaitingCastEffect()
            : base(Name, false)
        {
        }

        public SpellReleasesWaitingCastEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.ReleasesWaitingCast = true;
            return "Releases the waiting spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellReleasesWaitingCastEffect NewEffect = new SpellReleasesWaitingCastEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
