using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, the melee weapons and the unarmed attacks of the creatures it affects reach at least a distance, as with a stretched body. What a larger size
    // adds to their reach still counts. Added at the Spell Cast moment.
    public sealed class SpellMinimumReachEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Minimum Reach";

        private int _ReachFeet = 10;

        public SpellMinimumReachEffect()
            : base(Name, false)
        {
        }

        public SpellMinimumReachEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReachFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ReachFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.MinimumReachFeet = _ReachFeet;
            return "Reach of " + _ReachFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMinimumReachEffect NewEffect = new SpellMinimumReachEffect(Params);
            NewEffect._ReachFeet = _ReachFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMinimumReachEffect CopyEffect = (SpellMinimumReachEffect)Copy;
            _ReachFeet = CopyEffect._ReachFeet;
        }

        #region Properties

        [Category("Reach")]
        [Description("The reach of the attacks that would have less, in feet.")]
        [DefaultValue(10)]
        public int ReachFeet
        {
            get
            {
                return _ReachFeet;
            }
            set
            {
                _ReachFeet = value;
            }
        }

        #endregion
    }
}
