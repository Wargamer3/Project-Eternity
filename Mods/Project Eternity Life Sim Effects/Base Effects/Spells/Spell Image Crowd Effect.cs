using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell makes several of what it makes (Spell Calls Image), beside the foes in its area. Added after that effect.
    public sealed class SpellImageCrowdEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Image Crowd";

        private int _Count = 6;
        private int _CountPerHeighten = 0;
        private bool _IsUnderfoot = false;

        public SpellImageCrowdEffect()
            : base(Name, false)
        {
        }

        public SpellImageCrowdEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Count = BR.ReadInt32();
            _CountPerHeighten = BR.ReadInt32();
            _IsUnderfoot = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Count);
            BW.Write(_CountPerHeighten);
            BW.Write(_IsUnderfoot);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellImageRules ImageRules = Params.SpellCastContext.Images;
            if (ImageRules == null)
            {
                return "No image";
            }

            if (ImageRules.Body == null)
            {
                ImageRules.Body = new SpellImageBody();
            }

            ImageRules.Body.Count = _Count;
            ImageRules.Body.CountPerHeighten = _CountPerHeighten;
            ImageRules.Body.IsUnderfoot = _IsUnderfoot;
            return "A crowd";
        }

        protected override BaseEffect DoCopy()
        {
            SpellImageCrowdEffect NewEffect = new SpellImageCrowdEffect(Params);
            NewEffect._Count = _Count;
            NewEffect._CountPerHeighten = _CountPerHeighten;
            NewEffect._IsUnderfoot = _IsUnderfoot;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellImageCrowdEffect CopyEffect = (SpellImageCrowdEffect)Copy;
            _Count = CopyEffect._Count;
            _CountPerHeighten = CopyEffect._CountPerHeighten;
            _IsUnderfoot = CopyEffect._IsUnderfoot;
        }

        #region Properties

        [Category("Image")]
        [Description("How many of them there are.")]
        [DefaultValue(6)]
        public int Count
        {
            get
            {
                return _Count;
            }

            set
            {
                _Count = value;
            }
        }

        [Category("Image")]
        [Description("How many more for each heightening step of the spell.")]
        [DefaultValue(0)]
        public int CountPerHeighten
        {
            get
            {
                return _CountPerHeighten;
            }

            set
            {
                _CountPerHeighten = value;
            }
        }

        [Category("Image")]
        [Description("True when they stop nobody, and their spaces are difficult terrain for the others than the user of the spell.")]
        [DefaultValue(false)]
        public bool IsUnderfoot
        {
            get
            {
                return _IsUnderfoot;
            }

            set
            {
                _IsUnderfoot = value;
            }
        }

        #endregion
    }
}
