using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion a hurt threatens goes away before its worst, and its master can't call it back for a while. A reaction of its master.
    public sealed class SendsCompanionAwayEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Sends Companion Away";

        private int _CallCooldownRounds = 2;
        private int _ResistancePerLevel = 0;

        public SendsCompanionAwayEffect()
            : base(Name, false)
        {
        }

        public SendsCompanionAwayEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CallCooldownRounds = BR.ReadInt32();
            _ResistancePerLevel = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CallCooldownRounds);
            BW.Write(_ResistancePerLevel);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Companion = Params.BattleContext.ThreatenedCreature;
            int Resistance = _ResistancePerLevel * Params.BattleContext.Self.Level;
            if (Resistance > 0)
            {
                Params.DamageContext.Reactions.ListProtection.Add(new DamageProtection(Companion, "All", Resistance));
            }

            Companion.Combat.CombatEncounter.Banish(Companion);
            Params.BattleContext.Self.Combat.StartAbilityCooldown(CharacterCompanion.CallCooldownKey, _CallCooldownRounds, 0d);
            return "Sends " + Companion.Name + " away";
        }

        // The AI only gives up its companion to stay on its feet.
        public override bool PreviewForAI()
        {
            int IncomingDamage = 0;
            foreach (int TypeDamage in Params.DamageContext.DicDamageByType.Values)
            {
                IncomingDamage += TypeDamage;
            }

            return IncomingDamage >= Params.BattleContext.Self.CurrentHP;
        }

        protected override BaseEffect DoCopy()
        {
            SendsCompanionAwayEffect NewEffect = new SendsCompanionAwayEffect(Params);
            NewEffect._CallCooldownRounds = _CallCooldownRounds;
            NewEffect._ResistancePerLevel = _ResistancePerLevel;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SendsCompanionAwayEffect CopyEffect = (SendsCompanionAwayEffect)Copy;
            _CallCooldownRounds = CopyEffect._CallCooldownRounds;
            _ResistancePerLevel = CopyEffect._ResistancePerLevel;
        }

        #region Properties

        [Category("Companion")]
        [Description("How many turns of the master start before it can be called again.")]
        [DefaultValue(2)]
        public int CallCooldownRounds
        {
            get
            {
                return _CallCooldownRounds;
            }

            set
            {
                _CallCooldownRounds = value;
            }
        }

        [Category("Companion")]
        [Description("How much less damage the companion takes for each level of its master.")]
        [DefaultValue(0)]
        public int ResistancePerLevel
        {
            get
            {
                return _ResistancePerLevel;
            }

            set
            {
                _ResistancePerLevel = value;
            }
        }

        #endregion
    }
}
