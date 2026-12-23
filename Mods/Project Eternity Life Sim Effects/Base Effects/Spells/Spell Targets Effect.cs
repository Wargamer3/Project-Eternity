using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How many creatures a spell without an area targets as it is cast, such as up to 5 creatures once heightened: put it in an activation that requires that rank or
    // those actions. Without it a spell targets 1 creature; a later activation sets it again.
    public sealed class SpellTargetsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Targets";

        private int _MaxTargets = 2;

        public SpellTargetsEffect()
            : base(Name, false)
        {
        }

        public SpellTargetsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaxTargets = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaxTargets);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.MaxTargets = _MaxTargets;
            Params.SpellCastContext.TargetsCreatures = true;
            return "Up to " + _MaxTargets + " targets";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTargetsEffect NewEffect = new SpellTargetsEffect(Params);
            NewEffect._MaxTargets = _MaxTargets;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTargetsEffect CopyEffect = (SpellTargetsEffect)Copy;
            _MaxTargets = CopyEffect._MaxTargets;
        }

        #region Properties

        [Category("Targets")]
        [Description("The most creatures the spell targets.")]
        [DefaultValue(2)]
        public int MaxTargets
        {
            get
            {
                return _MaxTargets;
            }
            set
            {
                _MaxTargets = value;
            }
        }

        #endregion
    }
}
