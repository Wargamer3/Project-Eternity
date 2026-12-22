using System.IO;
using ProjectEternity.Core;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attack that triggered the reaction deals more damage once it hits, rolled now and not doubled by a critical hit, as a cry that rings with an ally's blow.
    // Added at the moments of a targeted attack, as Targeted Attack Hit.
    public sealed class TriggeringAttackExtraDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Triggering Attack Extra Damage";

        private int _DiceCount = 1;
        private int _DiceFaces = 6;
        private string _DamageType = "Sonic";
        private int _DiceCountPerHeighten = 1;

        public TriggeringAttackExtraDamageEffect()
            : base(Name, false)
        {
        }

        public TriggeringAttackExtraDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _DiceCountPerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_DamageType);
            BW.Write(_DiceCountPerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            DamagePacket ExtraDamage = new DamagePacket();
            ExtraDamage.Type = _DamageType;
            int DiceCount = _DiceCount + _DiceCountPerHeighten * Params.SpellCastContext.HeightenSteps;
            for (int D = 0; D < DiceCount; D++)
            {
                ExtraDamage.Flat += RandomHelper.Next(_DiceFaces) + 1;
            }

            Params.TargetedAttackContext.UsedReaction.ListExtraDamage.Add(ExtraDamage);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Params.BattleContext.Self).AddText(" adds ").AddNumber(ExtraDamage.Flat)
                .AddText(" " + _DamageType.ToLowerInvariant() + " damage to ").AddCombatant(Params.BattleContext.Opponent).AddText("'s attack."));

            return "Triggering attack extra damage";
        }

        // The AI adds the damage whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            TriggeringAttackExtraDamageEffect NewEffect = new TriggeringAttackExtraDamageEffect(Params);

            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._DamageType = _DamageType;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TriggeringAttackExtraDamageEffect CopyEffect = (TriggeringAttackExtraDamageEffect)Copy;

            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _DamageType = CopyEffect._DamageType;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
        }

        #region Properties

        [Category("Damage")]
        [Description("Number of dice at the spell's rank.")]
        [DefaultValue(1)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }
            set
            {
                _DiceCount = value;
            }
        }

        [Category("Damage")]
        [Description("Faces of each die.")]
        [DefaultValue(6)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }
            set
            {
                _DiceFaces = value;
            }
        }

        [Category("Damage")]
        [Description("The type of the damage, as Sonic.")]
        [DefaultValue("Sonic")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        [Category("Damage")]
        [Description("Dice added for each step the spell is heightened.")]
        [DefaultValue(1)]
        public int DiceCountPerHeighten
        {
            get
            {
                return _DiceCountPerHeighten;
            }
            set
            {
                _DiceCountPerHeighten = value;
            }
        }

        #endregion
    }
}
