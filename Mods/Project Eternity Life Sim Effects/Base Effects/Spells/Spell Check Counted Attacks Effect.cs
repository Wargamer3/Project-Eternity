using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check of the action, rolled once against several creatures, is an attack that counts as several for the multiple attack penalty, as wings that beat two foes. The
    // penalty only grows after it. Runs at the Spell Cast moment, after the check is added.
    public sealed class SpellCheckCountedAttacksEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Counted Attacks";

        private int _Attacks = 2;

        public SpellCheckCountedAttacksEffect()
            : base(Name, false)
        {
        }

        public SpellCheckCountedAttacksEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Attacks = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Attacks);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellUserCheck UserCheck = Params.SpellCastContext.Outcome.UserCheck;
            UserCheck.IsAttack = true;
            UserCheck.SharedAttackCount = _Attacks;
            return "Counts as " + _Attacks + " attacks";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckCountedAttacksEffect NewEffect = new SpellCheckCountedAttacksEffect(Params);
            NewEffect._Attacks = _Attacks;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckCountedAttacksEffect CopyEffect = (SpellCheckCountedAttacksEffect)Copy;
            _Attacks = CopyEffect._Attacks;
        }

        #region Properties

        [Category("Check")]
        [Description("How many attacks it counts for.")]
        [DefaultValue(2)]
        public int Attacks
        {
            get
            {
                return _Attacks;
            }

            set
            {
                _Attacks = value;
            }
        }

        #endregion
    }
}
