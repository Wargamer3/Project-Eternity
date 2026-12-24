using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the last Strike added to the spell must deal. Runs at the Spell Cast moment, after that Strike is added.
    public sealed class SpellStrikeLimitsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Limits";

        private string _DamageTypes = "";
        private bool _NeedsDamage = false;

        public SpellStrikeLimitsEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeLimitsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _NeedsDamage = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_NeedsDamage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            if (ListStrike.Count > 0)
            {
                SpellStrikeRules LastStrikeRules = ListStrike[ListStrike.Count - 1];
                LastStrikeRules.NeedsDamage = _NeedsDamage;
                if (_DamageTypes.Length > 0)
                {
                    LastStrikeRules.ListDamageType.AddRange(_DamageTypes.Split('|'));
                }
            }

            return "Limits a Strike";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeLimitsEffect NewEffect = new SpellStrikeLimitsEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._NeedsDamage = _NeedsDamage;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeLimitsEffect CopyEffect = (SpellStrikeLimitsEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _NeedsDamage = CopyEffect._NeedsDamage;
        }

        #region Properties

        [Category("Strike")]
        [Description("The only types of damage the Strike can deal, separated by |, which a versatile weapon turns to. Empty for any.")]
        [DefaultValue("")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Strike")]
        [Description("What the spell does on a hit also needs the Strike to deal damage.")]
        [DefaultValue(false)]
        public bool NeedsDamage
        {
            get
            {
                return _NeedsDamage;
            }
            set
            {
                _NeedsDamage = value;
            }
        }

        #endregion
    }
}
