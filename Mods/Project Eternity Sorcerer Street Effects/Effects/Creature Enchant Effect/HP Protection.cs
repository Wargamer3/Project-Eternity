using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//HP & MHP cannot be altered by spells or territory abilities.
    public sealed class HPProtectionEffect : SorcererStreetEffect
    {
        public enum Scopes { AllHPChanges, DamageOnly, AttackDamage }

        public static string Name = "Sorcerer Street HP Protection";

        private Scopes _Scope = Scopes.AllHPChanges;

        public HPProtectionEffect()
            : base(Name, false)
        {
        }

        public HPProtectionEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Scope = (Scopes)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Scope);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (_Scope != Scopes.AttackDamage || ExpectedCreatureState == null)
            {
                return false;
            }

            ++ExpectedCreatureState.DefenseAbilityCount;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (_Scope == Scopes.AttackDamage)
            {
                LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).BattleDamageProtection = true;
                return "Unlimited HP";
            }

            if (_Scope == Scopes.DamageOnly)
            {
                LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).DamageProtection = true;
                return "HP cannot be lowered by spells or territory abilities.";
            }

            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).HPProtection = true;
            return "HP & MHP cannot be altered by spells or territory abilities.";
        }

        protected override BaseEffect DoCopy()
        {
            HPProtectionEffect NewEffect = new HPProtectionEffect(Params);
            NewEffect._Scope = _Scope;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            HPProtectionEffect SourceEffect = (HPProtectionEffect)Copy;
            _Scope = SourceEffect._Scope;
        }

        #region Properties

        [Category("Effects")]
        [Description("All HP changes blocks every HP and MHP change from spells and territory abilities. Damage only blocks their damage. Attack damage blocks the damage of attacks in battle.")]
        [DefaultValue(Scopes.AllHPChanges)]
        public Scopes Scope
        {
            get
            {
                return _Scope;
            }
            set
            {
                _Scope = value;
            }
        }

        #endregion
    }
}
