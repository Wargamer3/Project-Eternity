using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike hurts the character that makes it, for each of the weapon's damage dice, as black powder that burns the hand. Its resistances count. Runs at the After
    // Strike Hit moment.
    public sealed class StrikeHurtsAttackerEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Hurts Attacker";

        private string _DamageType = "Fire";
        private int _AmountPerDie = 1;

        public StrikeHurtsAttackerEffect()
            : base(Name, false)
        {
        }

        public StrikeHurtsAttackerEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _AmountPerDie = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_AmountPerDie);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            int Dealt = _AmountPerDie * Params.BattleContext.Roll.WeaponDiceCount;
            int Taken = FightRoll.ApplyResistance(Attacker, _DamageType, Dealt, Spellcast.CreateAutomaticDamageRoll());
            Skirmish Fight = Attacker.Combat.CombatEncounter.Fight;
            Taken = Fight.Hurt(Attacker, Taken, false, Attacker);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Attacker).AddText(" took ").AddNumber(Taken).AddText(" " + _DamageType.ToLowerInvariant() + " damage from its own Strike, ")
                .AddNumber(Attacker.CurrentHP).AddText(" HP left."));
            return "Hurt by its own Strike";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeHurtsAttackerEffect NewEffect = new StrikeHurtsAttackerEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._AmountPerDie = _AmountPerDie;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeHurtsAttackerEffect CopyEffect = (StrikeHurtsAttackerEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _AmountPerDie = CopyEffect._AmountPerDie;
        }

        #region Properties

        [Category("Damage")]
        [Description("Type of the damage.")]
        [DefaultValue("Fire")]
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
        [Description("Damage for each weapon damage die.")]
        [DefaultValue(1)]
        public int AmountPerDie
        {
            get
            {
                return _AmountPerDie;
            }

            set
            {
                _AmountPerDie = value;
            }
        }

        #endregion
    }
}
