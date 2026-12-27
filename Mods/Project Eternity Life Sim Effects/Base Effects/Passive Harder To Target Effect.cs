using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the character is concealed or hidden, the flat check to target it is 1 harder: DC 6 or DC 12.
    public sealed class PassiveHarderToTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Harder To Target";

        private bool _OnlyInFog = false;

        public PassiveHarderToTargetEffect()
            : base(Name, false)
        {
        }

        public PassiveHarderToTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OnlyInFog = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OnlyInFog);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            if (_OnlyInFog)
            {
                Combat.BlendsInFog = true;
            }
            else
            {
                Combat.BlendsWhenConcealed = true;
            }

            return "Harder to target";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveHarderToTargetEffect NewEffect = new PassiveHarderToTargetEffect(Params);
            NewEffect._OnlyInFog = _OnlyInFog;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveHarderToTargetEffect CopyEffect = (PassiveHarderToTargetEffect)Copy;
            _OnlyInFog = CopyEffect._OnlyInFog;
        }

        #region Properties

        [Category("Senses")]
        [Description("True for one that is harder to target only while smoke, mist or the like conceals it.")]
        [DefaultValue(false)]
        public bool OnlyInFog
        {
            get
            {
                return _OnlyInFog;
            }

            set
            {
                _OnlyInFog = value;
            }
        }

        #endregion
    }
}
