using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the action goes back to the moment kept by the spell that grants the action: nothing that happened since did. That spell attempts to counteract each
    // harmful effect its user suffered since, and one it fails to stop holds the user back. It then ends. Added at the Spell Cast moment.
    public sealed class SpellReturnsToMomentEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Returns To Moment";

        public SpellReturnsToMomentEffect()
            : base(Name, false)
        {
        }

        public SpellReturnsToMomentEffect(LifeSimCharacterParams Params)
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
            ActiveSpell GrantingSpell = Params.SpellCastContext.LastingSpell.SourceCastableSpell.GrantingSpell;
            if (GrantingSpell == null || GrantingSpell.Moment == null)
            {
                return "No moment to go back to";
            }

            Params.SpellCastContext.ListFollowUp.Add(new SpellMomentReturnFollowUp());
            return "Goes back in time";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellReturnsToMomentEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
