using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user attempts a Grapple check with an unarmed attack the spell gives it against the creature the spell acts on, as with a tentacle. Runs at a moment of a lasting
    // spell, such as Spell Sustain.
    public sealed class SpellGrappleEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Grapple";

        private string _AttackName = "Tentacle";

        public SpellGrappleEffect()
            : base(Name, false)
        {
        }

        public SpellGrappleEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttackName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.GrapplingAttackName = _AttackName;
            return "Grapple with " + _AttackName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellGrappleEffect NewEffect = new SpellGrappleEffect(Params);
            NewEffect._AttackName = _AttackName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGrappleEffect CopyEffect = (SpellGrappleEffect)Copy;
            _AttackName = CopyEffect._AttackName;
        }

        #region Properties

        [Category("Attack")]
        [Description("Name of the attack of the spell that Grapples.")]
        [DefaultValue("Tentacle")]
        public string AttackName
        {
            get
            {
                return _AttackName;
            }
            set
            {
                _AttackName = value;
            }
        }

        #endregion
    }
}
