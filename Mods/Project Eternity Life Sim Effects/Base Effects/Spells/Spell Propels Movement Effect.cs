using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Stride or Leap the creature is starting carries on once it ends, in the direction of its last 5 feet, as a wind at its back. Added at the Spell Cast moment
    // of a spell cast as the reaction to a move.
    public sealed class SpellPropelsMovementEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Propels Movement";

        private int _DistanceFeet = 15;

        public SpellPropelsMovementEffect()
            : base(Name, false)
        {
        }

        public SpellPropelsMovementEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.PropelledMovementFeet = _DistanceFeet;

            return "Movement propelled";
        }

        protected override BaseEffect DoCopy()
        {
            SpellPropelsMovementEffect NewEffect = new SpellPropelsMovementEffect(Params);

            NewEffect._DistanceFeet = _DistanceFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellPropelsMovementEffect CopyEffect = (SpellPropelsMovementEffect)Copy;

            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Movement")]
        [Description("How far the move carries on once it ends, in feet.")]
        [DefaultValue(15)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
