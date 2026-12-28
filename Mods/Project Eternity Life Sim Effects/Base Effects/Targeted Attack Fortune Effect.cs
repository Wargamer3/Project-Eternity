using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacker rolls the triggering attack twice and keeps the better result, as one that sees how its target will move. Runs at the Before Targeted By Attack moment.
    public sealed class TargetedAttackFortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Fortune";

        private bool _IgnoresHindrances = false;

        public TargetedAttackFortuneEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackFortuneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IgnoresHindrances = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IgnoresHindrances);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            TargetedAttackReaction UsedReaction = Params.TargetedAttackContext.UsedReaction;
            UsedReaction.GivesFortune = true;
            UsedReaction.IgnoresHindrances = _IgnoresHindrances;
            return "Fortune on the attack";
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackFortuneEffect NewEffect = new TargetedAttackFortuneEffect(Params);
            NewEffect._IgnoresHindrances = _IgnoresHindrances;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TargetedAttackFortuneEffect CopyEffect = (TargetedAttackFortuneEffect)Copy;
            _IgnoresHindrances = CopyEffect._IgnoresHindrances;
        }

        #region Properties

        [Category("Effects")]
        [Description("True for the attack to ignore its circumstance penalties, and the flat check against a target it doesn't see well.")]
        [DefaultValue(false)]
        public bool IgnoresHindrances
        {
            get
            {
                return _IgnoresHindrances;
            }

            set
            {
                _IgnoresHindrances = value;
            }
        }

        #endregion
    }
}
