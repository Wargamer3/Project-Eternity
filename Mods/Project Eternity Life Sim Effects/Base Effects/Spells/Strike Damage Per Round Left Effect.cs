using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike has a circumstance bonus to damage equal to the rounds left to a lasting spell or action of its user, as a last blow that spends a rage. Runs at the Before
    // Strike Damage moment.
    public sealed class StrikeDamagePerRoundLeftEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Damage Per Round Left";

        private string _SpellPath = "";
        private int _Maximum = 10;

        public StrikeDamagePerRoundLeftEffect()
            : base(Name, false)
        {
        }

        public StrikeDamagePerRoundLeftEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _Maximum = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_Maximum);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            foreach (ActiveSpell OwnSpell in Params.BattleContext.Self.ActiveSpells.GetCastSpells())
            {
                if (string.Equals(OwnSpell.CastSpell.RelativePath, _SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    Roll.RaiseCircumstanceDamageBonus(Math.Min(OwnSpell.RoundsLeft, _Maximum));
                }
            }

            return "Damage for the rounds left";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeDamagePerRoundLeftEffect NewEffect = new StrikeDamagePerRoundLeftEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            NewEffect._Maximum = _Maximum;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeDamagePerRoundLeftEffect CopyEffect = (StrikeDamagePerRoundLeftEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
            _Maximum = CopyEffect._Maximum;
        }

        #region Properties

        [Category("Spell")]
        [Description("The lasting spell or action, relative to Life Sim/Spells.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }
            set
            {
                _SpellPath = value;
            }
        }

        [Category("Damage")]
        [Description("The most the bonus can be.")]
        [DefaultValue(10)]
        public int Maximum
        {
            get
            {
                return _Maximum;
            }
            set
            {
                _Maximum = value;
            }
        }

        #endregion
    }
}
