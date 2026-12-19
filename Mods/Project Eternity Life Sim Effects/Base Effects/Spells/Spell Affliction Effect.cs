using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell afflicts the creature it affects with an affliction of the content, by the degree of its save or of the spell attack, at a stage: such as goblin pox
    // at stage 1 on a failure and stage 2 on a critical failure. The saves against it use the spell's DC. A later activation's affliction for the same degree
    // replaces it, as a heightened version.
    public sealed class SpellAfflictionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Affliction";

        private string _AfflictionPath = "";
        private string _When = "FailureOnly";
        private int _Stage = 1;

        public SpellAfflictionEffect()
            : base(Name, false)
        {
        }

        public SpellAfflictionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AfflictionPath = BR.ReadString();
            _When = BR.ReadString();
            _Stage = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AfflictionPath);
            BW.Write(_When);
            BW.Write(_Stage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            for (int A = SpellCastContext.Outcome.ListAffliction.Count - 1; A >= 0; A--)
            {
                if (SpellCastContext.Outcome.ListAffliction[A].When == _When)
                {
                    SpellCastContext.Outcome.ListAffliction.RemoveAt(A);
                }
            }

            SpellCastContext.Outcome.ListAffliction.Add(new SpellAfflictionGrant(_AfflictionPath, _When, _Stage, SpellCastContext.DifficultyClass, SpellCastContext.CastRank));
            return _AfflictionPath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAfflictionEffect NewEffect = new SpellAfflictionEffect(Params);
            NewEffect._AfflictionPath = _AfflictionPath;
            NewEffect._When = _When;
            NewEffect._Stage = _Stage;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAfflictionEffect CopyEffect = (SpellAfflictionEffect)Copy;
            _AfflictionPath = CopyEffect._AfflictionPath;
            _When = CopyEffect._When;
            _Stage = CopyEffect._Stage;
        }

        #region Properties

        [Category("Affliction")]
        [Description("Path of the affliction under Life Sim/Afflictions, without the extension.")]
        [DefaultValue("")]
        public string AfflictionPath
        {
            get
            {
                return _AfflictionPath;
            }
            set
            {
                _AfflictionPath = value;
            }
        }

        [Category("Affliction")]
        [Description("Save degree that gives it: Critical, Success, FailureOnly, Failure (both failures) or CriticalFailure. Spell attack: Hit or Critical. Always: any degree.")]
        [DefaultValue("FailureOnly")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Affliction")]
        [Description("The stage the creature is afflicted at, or the stages a creature already afflicted climbs for an affliction whose exposures add up.")]
        [DefaultValue(1)]
        public int Stage
        {
            get
            {
                return _Stage;
            }
            set
            {
                _Stage = value;
            }
        }

        #endregion
    }
}
