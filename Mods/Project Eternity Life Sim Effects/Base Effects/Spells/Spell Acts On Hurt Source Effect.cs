using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction of the lasting spell acts on the creature that deals the hurt that triggered it, as a guardian that strikes back at whoever would fell its ward. Runs at
    // the moments about a hurt.
    public sealed class SpellActsOnHurtSourceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Acts On Hurt Source";

        public SpellActsOnHurtSourceEffect()
            : base(Name, false)
        {
        }

        public SpellActsOnHurtSourceEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ActsOnHurtSource = true;
            return "Acts on the source of the hurt";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellActsOnHurtSourceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
