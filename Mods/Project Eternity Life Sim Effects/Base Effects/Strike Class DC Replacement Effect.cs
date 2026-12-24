using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The saves against the class DC of the attacker on this Strike can use the DC of its spells instead, as a cleric with the weapon of its deity. Runs at the Before Strike
    // Roll moment.
    public sealed class StrikeClassDCReplacementEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Class DC Replacement";

        private string _SpellcastingSource = "";

        public StrikeClassDCReplacementEffect()
            : base(Name, false)
        {
        }

        public StrikeClassDCReplacementEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellcastingSource = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellcastingSource);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Self.Combat.HasSpellcastingSource(_SpellcastingSource);
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            Roll.ClassDCReplacement = Math.Max(Roll.ClassDCReplacement, Roll.Who.Combat.SpellDifficultyClass(_SpellcastingSource));

            return "Class DC replaced by " + Roll.ClassDCReplacement;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeClassDCReplacementEffect NewEffect = new StrikeClassDCReplacementEffect(Params);

            NewEffect._SpellcastingSource = _SpellcastingSource;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeClassDCReplacementEffect CopyEffect = (StrikeClassDCReplacementEffect)Copy;

            _SpellcastingSource = CopyEffect._SpellcastingSource;
        }

        #region Properties

        [Category("Strike")]
        [Description("Name of the spellcasting whose DC is used, such as Cleric Spellcasting.")]
        [DefaultValue("")]
        public string SpellcastingSource
        {
            get
            {
                return _SpellcastingSource;
            }
            set
            {
                _SpellcastingSource = value;
            }
        }

        #endregion
    }
}
