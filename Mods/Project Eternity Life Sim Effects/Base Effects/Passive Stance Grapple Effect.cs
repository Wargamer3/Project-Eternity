using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a circumstance bonus to Grapple and to the DC to Escape the character until it leaves its stance.
    public sealed class PassiveStanceGrappleEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Grapple";

        private int _GrappleBonus = 2;
        private int _EscapeDifficultyBonus = 2;

        public PassiveStanceGrappleEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceGrappleEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _GrappleBonus = BR.ReadInt32();
            _EscapeDifficultyBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GrappleBonus);
            BW.Write(_EscapeDifficultyBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Combat.StanceGrappleBonus = Math.Max(TraitOwner.Combat.StanceGrappleBonus, _GrappleBonus);
            TraitOwner.Combat.StanceEscapeDifficultyBonus = Math.Max(TraitOwner.Combat.StanceEscapeDifficultyBonus, _EscapeDifficultyBonus);

            return "Grapple +" + _GrappleBonus;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceGrappleEffect NewEffect = new PassiveStanceGrappleEffect(Params);

            NewEffect._GrappleBonus = _GrappleBonus;
            NewEffect._EscapeDifficultyBonus = _EscapeDifficultyBonus;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceGrappleEffect CopyEffect = (PassiveStanceGrappleEffect)Copy;

            _GrappleBonus = CopyEffect._GrappleBonus;
            _EscapeDifficultyBonus = CopyEffect._EscapeDifficultyBonus;
        }

        #region Properties

        [Category("Grapple")]
        [Description("Circumstance bonus to Athletics checks to Grapple while in the stance.")]
        [DefaultValue(2)]
        public int GrappleBonus
        {
            get
            {
                return _GrappleBonus;
            }

            set
            {
                _GrappleBonus = value;
            }
        }

        [Category("Grapple")]
        [Description("Circumstance bonus to the DC for a creature to Escape the grappler while in the stance.")]
        [DefaultValue(2)]
        public int EscapeDifficultyBonus
        {
            get
            {
                return _EscapeDifficultyBonus;
            }

            set
            {
                _EscapeDifficultyBonus = value;
            }
        }

        #endregion
    }
}
