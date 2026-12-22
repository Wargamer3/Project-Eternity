using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user chooses an option each time it Sustains the spell, as the next mischief of a poltergeist. Its skills act by option with the Spell Sustain Choice
    // requirement. Added at the Spell Cast moment; each list is separated by commas.
    public sealed class SpellSustainChoicesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Sustain Choices";

        private string _Choices = "";
        private string _TargetedChoices = "";
        private string _PlacedChoices = "";
        private string _KeptChoices = "";
        private string _EndingChoices = "";
        private bool _TargetsInZone = false;

        public SpellSustainChoicesEffect()
            : base(Name, false)
        {
        }

        public SpellSustainChoicesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Choices = BR.ReadString();
            _TargetedChoices = BR.ReadString();
            _PlacedChoices = BR.ReadString();
            _KeptChoices = BR.ReadString();
            _EndingChoices = BR.ReadString();
            _TargetsInZone = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Choices);
            BW.Write(_TargetedChoices);
            BW.Write(_PlacedChoices);
            BW.Write(_KeptChoices);
            BW.Write(_EndingChoices);
            BW.Write(_TargetsInZone);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellSustainRules Rules = Params.SpellCastContext.LastingSpell.SustainRules;
            AddChoices(Rules.ListChoice, _Choices);
            AddChoices(Rules.ListTargetedChoice, _TargetedChoices);
            AddChoices(Rules.ListPlacedChoice, _PlacedChoices);
            AddChoices(Rules.ListKeptChoice, _KeptChoices);
            AddChoices(Rules.ListEndingChoice, _EndingChoices);
            Rules.TargetsInZone = _TargetsInZone;

            return "Sustain choices";
        }

        // Adds the options written one after the other, separated by commas.
        private static void AddChoices(List<string> ListChoice, string Choices)
        {
            foreach (string WrittenChoice in Choices.Split(','))
            {
                if (WrittenChoice.Trim().Length > 0)
                {
                    ListChoice.Add(WrittenChoice.Trim());
                }
            }
        }

        protected override BaseEffect DoCopy()
        {
            SpellSustainChoicesEffect NewEffect = new SpellSustainChoicesEffect(Params);

            NewEffect._Choices = _Choices;
            NewEffect._TargetedChoices = _TargetedChoices;
            NewEffect._PlacedChoices = _PlacedChoices;
            NewEffect._KeptChoices = _KeptChoices;
            NewEffect._EndingChoices = _EndingChoices;
            NewEffect._TargetsInZone = _TargetsInZone;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSustainChoicesEffect CopyEffect = (SpellSustainChoicesEffect)Copy;

            _Choices = CopyEffect._Choices;
            _TargetedChoices = CopyEffect._TargetedChoices;
            _PlacedChoices = CopyEffect._PlacedChoices;
            _KeptChoices = CopyEffect._KeptChoices;
            _EndingChoices = CopyEffect._EndingChoices;
            _TargetsInZone = CopyEffect._TargetsInZone;
        }

        #region Properties

        [Category("Options")]
        [Description("The options offered at each Sustain, separated by commas.")]
        [DefaultValue("")]
        public string Choices
        {
            get
            {
                return _Choices;
            }
            set
            {
                _Choices = value;
            }
        }

        [Category("Options")]
        [Description("Those that act on one creature the spell user chooses.")]
        [DefaultValue("")]
        public string TargetedChoices
        {
            get
            {
                return _TargetedChoices;
            }
            set
            {
                _TargetedChoices = value;
            }
        }

        [Category("Options")]
        [Description("Those that raise the barrier described at the Spell Sustain moment, where the spell user places it.")]
        [DefaultValue("")]
        public string PlacedChoices
        {
            get
            {
                return _PlacedChoices;
            }
            set
            {
                _PlacedChoices = value;
            }
        }

        [Category("Options")]
        [Description("Those that replace the option the spell was cast with, as another damage type.")]
        [DefaultValue("")]
        public string KeptChoices
        {
            get
            {
                return _KeptChoices;
            }
            set
            {
                _KeptChoices = value;
            }
        }

        [Category("Options")]
        [Description("Those after which the spell ends.")]
        [DefaultValue("")]
        public string EndingChoices
        {
            get
            {
                return _EndingChoices;
            }
            set
            {
                _EndingChoices = value;
            }
        }

        [Category("Options")]
        [Description("True when the creature chosen, or the barrier placed, stands in the spell's zone, wherever the spell user is.")]
        [DefaultValue(false)]
        public bool TargetsInZone
        {
            get
            {
                return _TargetsInZone;
            }
            set
            {
                _TargetsInZone = value;
            }
        }

        #endregion
    }
}
