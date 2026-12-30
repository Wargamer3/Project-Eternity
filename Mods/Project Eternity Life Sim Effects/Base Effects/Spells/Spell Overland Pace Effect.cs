using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects go faster on foot outside fights while it lasts.
    public sealed class SpellOverlandPaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Overland Pace";

        private int _AddedSpeed = 0;
        private int _RoadShare = 0;

        public SpellOverlandPaceEffect()
            : base(Name, false)
        {
        }

        public SpellOverlandPaceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AddedSpeed = BR.ReadInt32();
            _RoadShare = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AddedSpeed);
            BW.Write(_RoadShare);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.OverlandPace = new SpellOverlandPace(_AddedSpeed, _RoadShare);
            return "Overland pace";
        }

        protected override BaseEffect DoCopy()
        {
            SpellOverlandPaceEffect NewEffect = new SpellOverlandPaceEffect(Params);
            NewEffect._AddedSpeed = _AddedSpeed;
            NewEffect._RoadShare = _RoadShare;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellOverlandPaceEffect CopyEffect = (SpellOverlandPaceEffect)Copy;
            _AddedSpeed = CopyEffect._AddedSpeed;
            _RoadShare = CopyEffect._RoadShare;
        }

        #region Properties

        [Category("Travel")]
        [Description("How much faster, in percent.")]
        [DefaultValue(0)]
        public int AddedSpeed
        {
            get
            {
                return _AddedSpeed;
            }

            set
            {
                _AddedSpeed = value;
            }
        }

        [Category("Travel")]
        [Description("The share of the speed of the best road they have everywhere, in percent, as those that know the way through rough land. 0 for none.")]
        [DefaultValue(0)]
        public int RoadShare
        {
            get
            {
                return _RoadShare;
            }

            set
            {
                _RoadShare = value;
            }
        }

        #endregion
    }
}
