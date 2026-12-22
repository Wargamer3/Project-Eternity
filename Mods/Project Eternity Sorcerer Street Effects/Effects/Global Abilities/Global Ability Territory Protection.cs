using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //All territories are immune to effects that lower land levels and, optionally, to land transformation via spells or territory abilities.
    public sealed class GlobalAbilityTerritoryProtectionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Global Ability Territory Protection";

        private bool _ProtectElement = true;

        public GlobalAbilityTerritoryProtectionEffect()
            : base(Name, false)
        {
        }

        public GlobalAbilityTerritoryProtectionEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ProtectElement = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ProtectElement);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GlobalAbilities.ProtectTerritoryLevel = true;
            LocalContext.SelfCreature.Creature.GlobalAbilities.ProtectTerritoryElement = _ProtectElement;
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            GlobalAbilityTerritoryProtectionEffect NewEffect = new GlobalAbilityTerritoryProtectionEffect(Params);
            NewEffect._ProtectElement = _ProtectElement;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GlobalAbilityTerritoryProtectionEffect SourceEffect = (GlobalAbilityTerritoryProtectionEffect)Copy;
            _ProtectElement = SourceEffect._ProtectElement;
        }

        #region Properties

        [Category("Protection")]
        [Description("Whether spells and territory abilities are also prevented from changing the element of lands. Land levels are always protected from being lowered.")]
        [DefaultValue(true)]
        public bool ProtectElement
        {
            get
            {
                return _ProtectElement;
            }
            set
            {
                _ProtectElement = value;
            }
        }

        #endregion
    }
}
