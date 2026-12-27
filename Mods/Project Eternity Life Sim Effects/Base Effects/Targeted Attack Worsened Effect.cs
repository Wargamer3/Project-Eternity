using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The result of the triggering attack is one degree worse, or a miss, as one that strikes an illusory double. Runs at the moments of an attack, up to Targeted Attack
    // Hit.
    public sealed class TargetedAttackWorsenedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Worsened";

        private bool _Misses = false;

        public TargetedAttackWorsenedEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackWorsenedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Misses = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Misses);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            TargetedAttackReaction UsedReaction = Params.TargetedAttackContext.UsedReaction;
            if (_Misses)
            {
                UsedReaction.MakesAttackMiss = true;
            }
            else
            {
                UsedReaction.WorsensDegree = true;
            }

            return "Worse attack";
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackWorsenedEffect NewEffect = new TargetedAttackWorsenedEffect(Params);
            NewEffect._Misses = _Misses;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TargetedAttackWorsenedEffect CopyEffect = (TargetedAttackWorsenedEffect)Copy;
            _Misses = CopyEffect._Misses;
        }

        #region Properties

        [Category("Reaction")]
        [Description("True for an attack that misses whatever its roll. False for one whose critical hit is a hit, and whose hit is a miss.")]
        [DefaultValue(false)]
        public bool Misses
        {
            get
            {
                return _Misses;
            }

            set
            {
                _Misses = value;
            }
        }

        #endregion
    }
}
