using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature the moment acts on catches what the creature the spell was cast at suffers from, as a miasma that spreads a disease: the most serious of its afflictions,
    // or all of them when that creature critically failed its save against the spell. Goes with a zone moment and a save.
    public sealed class SpellCarriesAfflictionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Carries Affliction";

        private string _AfflictionTypes = "Disease";
        private string _When = "FailureOnly";
        private int _Stage = 1;

        public SpellCarriesAfflictionEffect()
            : base(Name, false)
        {
        }

        public SpellCarriesAfflictionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AfflictionTypes = BR.ReadString();
            _When = BR.ReadString();
            _Stage = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AfflictionTypes);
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
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            foreach (PlayerCharacter Carrier in LastingSpell.GetZoneCenters())
            {
                bool SpreadsAll = LastingSpell.HasSaveResult(Carrier, "CriticalFailure");
                foreach (ActiveAffliction CarriedAffliction in Carrier.Afflictions.GetAfflictions(_AfflictionTypes))
                {
                    SpellCastContext.Outcome.ListAffliction.Add(new SpellAfflictionGrant(CarriedAffliction.Asset.RelativePath, _When, _Stage, SpellCastContext.DifficultyClass,
                        SpellCastContext.CastRank));
                    if (!SpreadsAll)
                    {
                        break;
                    }
                }
            }

            return "Spreads " + _AfflictionTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellCarriesAfflictionEffect NewEffect = new SpellCarriesAfflictionEffect(Params);
            NewEffect._AfflictionTypes = _AfflictionTypes;
            NewEffect._When = _When;
            NewEffect._Stage = _Stage;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCarriesAfflictionEffect CopyEffect = (SpellCarriesAfflictionEffect)Copy;
            _AfflictionTypes = CopyEffect._AfflictionTypes;
            _When = CopyEffect._When;
            _Stage = CopyEffect._Stage;
        }

        #region Properties

        [Category("Affliction")]
        [Description("The kinds of afflictions, as Curse, Disease or Poison, separated by |.")]
        [DefaultValue("Disease")]
        public string AfflictionTypes
        {
            get
            {
                return _AfflictionTypes;
            }

            set
            {
                _AfflictionTypes = value;
            }
        }

        [Category("Affliction")]
        [Description("The result of the save that gives the afflictions.")]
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
        [Description("The stage they start at.")]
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
