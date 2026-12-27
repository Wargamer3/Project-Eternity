using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature drops the weapons it holds on the degree of its result, as one a word commands to let go. A weapon it wears, or that is fixed to its arm, stays.
    public sealed class SpellDropsHeldWeaponsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Drops Held Weapons";

        private string _When = "Failure";
        private bool _OnlyOne = false;

        public SpellDropsHeldWeaponsEffect()
            : base(Name, false)
        {
        }

        public SpellDropsHeldWeaponsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _OnlyOne = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_OnlyOne);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.DropsWeaponsWhen = _When;
            Params.SpellCastContext.Outcome.DropsOneWeapon = _OnlyOne;
            return "Drops its weapons";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDropsHeldWeaponsEffect NewEffect = new SpellDropsHeldWeaponsEffect(Params);
            NewEffect._When = _When;
            NewEffect._OnlyOne = _OnlyOne;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDropsHeldWeaponsEffect CopyEffect = (SpellDropsHeldWeaponsEffect)Copy;
            _When = CopyEffect._When;
            _OnlyOne = CopyEffect._OnlyOne;
        }

        #region Properties

        [Category("Spell")]
        [Description("The result it takes, as that of a condition: Failure, CriticalFailure, Hit, Critical or Always.")]
        [DefaultValue("Failure")]
        public string When
        {
            get
            {
                return _When;
            }

            set
            {
                _When = value;
            }
        }

        [Category("Spell")]
        [Description("True for a blow that knocks away a single weapon.")]
        [DefaultValue(false)]
        public bool OnlyOne
        {
            get
            {
                return _OnlyOne;
            }

            set
            {
                _OnlyOne = value;
            }
        }

        #endregion
    }
}
