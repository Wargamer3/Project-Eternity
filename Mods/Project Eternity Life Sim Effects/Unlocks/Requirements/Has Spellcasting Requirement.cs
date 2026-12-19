using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can cast spells: it has a source of spells, of one of the traditions when they are set, such as divine or primal spells.
    public sealed class HasSpellcastingUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Has Spellcasting";

        private string _Traditions = "";

        public HasSpellcastingUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            string[] ArrayTradition = _Traditions.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (ArrayTradition.Length == 0)
            {
                return Params.Owner.Combat.HasSpellcastingSources();
            }

            foreach (string Tradition in ArrayTradition)
            {
                if (Params.Owner.Combat.HasSpellcastingTradition(Tradition))
                {
                    return true;
                }
            }

            return false;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Traditions);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new HasSpellcastingUnlockRequirementEvaluator { _Traditions = _Traditions };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new HasSpellcastingUnlockRequirementEvaluator { _Traditions = BR.ReadString() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Traditions separated by |, such as Divine|Primal. A source of one of them meets the requirement. Empty: any source of spells.")]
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

        #endregion
    }
}
