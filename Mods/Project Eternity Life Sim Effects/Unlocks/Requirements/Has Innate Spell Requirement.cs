using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can cast an innate spell, of one of the traditions when they are set, such as a primal one its people gave it.
    public sealed class HasInnateSpellUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Has Innate Spell";

        private string _Traditions = "";
        private string _OrHeritagePaths = "";
        private string _SourceNameStart = "Innate ";

        public HasInnateSpellUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (string HeritagePath in _OrHeritagePaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.HasHeritage(HeritagePath))
                {
                    return true;
                }
            }

            foreach (KnownSpell OwnedSpell in Params.Owner.Spells.GetSpells())
            {
                bool IsInnate = OwnedSpell.IsInnate || (_SourceNameStart.Length > 0 && OwnedSpell.SourceName.StartsWith(_SourceNameStart, StringComparison.OrdinalIgnoreCase));
                if (IsInnate && IsOfOneTradition(OwnedSpell.SourceName))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsOfOneTradition(string SourceName)
        {
            string[] ArrayTradition = _Traditions.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            return ArrayTradition.Length == 0 || Array.IndexOf(ArrayTradition, Params.Owner.Combat.GetSpellcastingSource(SourceName).Tradition) >= 0;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Traditions);
            BW.Write(_OrHeritagePaths);
            BW.Write(_SourceNameStart);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new HasInnateSpellUnlockRequirementEvaluator { _Traditions = _Traditions, _OrHeritagePaths = _OrHeritagePaths, _SourceNameStart = _SourceNameStart };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new HasInnateSpellUnlockRequirementEvaluator { _Traditions = BR.ReadString(), _OrHeritagePaths = BR.ReadString(), _SourceNameStart = BR.ReadString() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Traditions separated by |, such as Arcane|Occult. An innate spell of one of them meets the requirement. Empty: any innate spell.")]
        [DefaultValue("")]
        public string Traditions
        {
            get
            {
                return _Traditions;
            }

            set
            {
                _Traditions = value;
            }
        }

        [Category("Requirement")]
        [Description("The paths of the heritages, separated by |, that meet the requirement without an innate spell. Empty for none.")]
        [DefaultValue("")]
        public string OrHeritagePaths
        {
            get
            {
                return _OrHeritagePaths;
            }

            set
            {
                _OrHeritagePaths = value;
            }
        }

        [Category("Requirement")]
        [Description("The spells of a source whose name starts with this are innate, such as a cantrip chosen for the source Innate Primal Spells.")]
        [DefaultValue("Innate ")]
        public string SourceNameStart
        {
            get
            {
                return _SourceNameStart;
            }

            set
            {
                _SourceNameStart = value;
            }
        }

        #endregion
    }
}
