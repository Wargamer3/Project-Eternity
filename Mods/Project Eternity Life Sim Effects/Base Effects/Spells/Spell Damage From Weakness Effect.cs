using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action deals its target as much damage as its weakness to something, as a burst that scatters a swarm. Added at the Spell Cast moment.
    public sealed class SpellDamageFromWeaknessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage From Weakness";

        private string _WeaknessName = "Area Damage";
        private string _DamageType = "Fire";

        public SpellDamageFromWeaknessEffect()
            : base(Name, false)
        {
        }

        public SpellDamageFromWeaknessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaknessName = BR.ReadString();
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_WeaknessName);
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Target = Params.SpellCastContext.Target;
            if (Target == null)
            {
                return "No target";
            }

            DamagePacket SpellDamage = new DamagePacket();
            SpellDamage.Flat = Target.Combat.Weakness(_WeaknessName);
            SpellDamage.Type = _DamageType;
            SpellDamage.When = "Always";
            SpellDamage.IsMagical = true;
            Params.SpellCastContext.ListDamage.Add(SpellDamage);
            return _DamageType;
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageFromWeaknessEffect NewEffect = new SpellDamageFromWeaknessEffect(Params);
            NewEffect._WeaknessName = _WeaknessName;
            NewEffect._DamageType = _DamageType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamageFromWeaknessEffect CopyEffect = (SpellDamageFromWeaknessEffect)Copy;
            _WeaknessName = CopyEffect._WeaknessName;
            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Damage")]
        [Description("The weakness read, as Area Damage.")]
        [DefaultValue("Area Damage")]
        public string WeaknessName
        {
            get
            {
                return _WeaknessName;
            }

            set
            {
                _WeaknessName = value;
            }
        }

        [Category("Damage")]
        [Description("The type of the damage dealt.")]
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

        #endregion
    }
}
