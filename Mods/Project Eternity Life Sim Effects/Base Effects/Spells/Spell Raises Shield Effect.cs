using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user raises its shield as part of the spell, before its Strikes, or casts the spell of a shield it knows instead. With both, it chooses as it casts the spell.
    // Without either, the spell does the rest. Runs at the Spell Cast moment.
    public sealed class SpellRaisesShieldEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Raises Shield";

        private string _SpellPath = "";

        public SpellRaisesShieldEffect()
            : base(Name, false)
        {
        }

        public SpellRaisesShieldEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            const string RaiseChoice = "Raise a Shield";
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            PlayerCharacter SpellUser = Params.BattleContext.Self;
            CastableSpell ShieldSpell = GetShieldSpell(SpellUser);
            bool HasShield = ShieldBlock.HasShieldToRaise(SpellUser);
            if (HasShield && ShieldSpell != null)
            {
                SpellCastContext.ListCastChoice.Add(RaiseChoice);
                SpellCastContext.ListCastChoice.Add(ShieldSpell.CastSpell.Name);
                HasShield = SpellCastContext.Choice != ShieldSpell.CastSpell.Name;
            }

            SpellCastContext.ShieldRaise.RaisesOwnShield = HasShield;
            if (!HasShield)
            {
                SpellCastContext.ShieldRaise.ShieldSpell = ShieldSpell;
            }

            return RaiseChoice;
        }

        // The spell of the shield as its user knows it. Null when it doesn't, or can't cast it again yet since its shield blocked.
        private CastableSpell GetShieldSpell(PlayerCharacter SpellUser)
        {
            KnownSpell OwnedSpell = SpellUser.Spells.GetKnownSpell(_SpellPath);
            if (OwnedSpell == null || SpellUser.Combat.HasTemporaryImmunity(ShieldBlock.GetRecastKey(OwnedSpell.LearnedSpell)))
            {
                return null;
            }

            return new CastableSpell(SpellUser, OwnedSpell.LearnedSpell);
        }

        protected override BaseEffect DoCopy()
        {
            SpellRaisesShieldEffect NewEffect = new SpellRaisesShieldEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRaisesShieldEffect CopyEffect = (SpellRaisesShieldEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
        }

        #region Properties

        [Category("Shield")]
        [Description("Path under Life Sim/Spells of the spell its user can cast instead of raising a shield, such as the shield cantrip. Empty for none.")]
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

        #endregion
    }
}
