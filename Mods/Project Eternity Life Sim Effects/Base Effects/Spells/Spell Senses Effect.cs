using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the creatures the spell affects a vision for its duration, such as darkvision, and can let them see invisible creatures, as concealed.
    public sealed class SpellSensesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Senses";

        private CreatureVision.Visions _Vision = CreatureVision.Visions.Normal;
        private bool _SeesInvisible = false;

        public SpellSensesEffect()
            : base(Name, false)
        {
        }

        public SpellSensesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Vision = (CreatureVision.Visions)BR.ReadByte();
            _SeesInvisible = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Vision);
            BW.Write(_SeesInvisible);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (_Vision > LastingSpell.Vision)
            {
                LastingSpell.Vision = _Vision;
            }

            LastingSpell.SeesInvisible |= _SeesInvisible;
            return "Senses";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSensesEffect NewEffect = new SpellSensesEffect(Params);
            NewEffect._Vision = _Vision;
            NewEffect._SeesInvisible = _SeesInvisible;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSensesEffect CopyEffect = (SpellSensesEffect)Copy;
            _Vision = CopyEffect._Vision;
            _SeesInvisible = CopyEffect._SeesInvisible;
        }

        #region Properties

        [Category("Senses")]
        [Description("The vision the creatures get: low-light vision sees in dim light as in bright light, darkvision in darkness too, greater darkvision through the magical darkness that conceals from darkvision. Normal gives none.")]
        [DefaultValue(CreatureVision.Visions.Normal)]
        public CreatureVision.Visions Vision
        {
            get
            {
                return _Vision;
            }
            set
            {
                _Vision = value;
            }
        }

        [Category("Senses")]
        [Description("True when the creatures see invisible creatures as though they were not invisible, but concealed.")]
        [DefaultValue(false)]
        public bool SeesInvisible
        {
            get
            {
                return _SeesInvisible;
            }
            set
            {
                _SeesInvisible = value;
            }
        }

        #endregion
    }
}
