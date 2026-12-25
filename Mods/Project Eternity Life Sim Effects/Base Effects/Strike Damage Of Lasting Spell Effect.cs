using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike deals more damage of the type a lasting spell of the attacker holds as its option, as that of a stance.
    public sealed class StrikeDamageOfLastingSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Damage Of Lasting Spell";

        private string _SpellPath = "";
        private string _DefaultChoice = "Force";
        private int _Amount = 1;
        private bool _OfSpellUser = false;

        public StrikeDamageOfLastingSpellEffect()
            : base(Name, false)
        {
        }

        public StrikeDamageOfLastingSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _DefaultChoice = BR.ReadString();
            _Amount = BR.ReadInt32();
            _OfSpellUser = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_DefaultChoice);
            BW.Write(_Amount);
            BW.Write(_OfSpellUser);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter HoldingCharacter = Params.BattleContext.Self;
            if (_OfSpellUser)
            {
                HoldingCharacter = Params.SpellCastContext.LastingSpell.SpellUser;
            }

            DamagePacket StrikeDamage = new DamagePacket();
            StrikeDamage.Flat = _Amount;
            StrikeDamage.Type = HoldingCharacter.ActiveSpells.GetHeldChoice(_SpellPath, _DefaultChoice);
            StrikeDamage.When = "Hit";
            StrikeDamage.IsMagical = true;
            Params.BattleContext.Roll.Packets.Add(StrikeDamage);
            return StrikeDamage.Type + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeDamageOfLastingSpellEffect NewEffect = new StrikeDamageOfLastingSpellEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            NewEffect._DefaultChoice = _DefaultChoice;
            NewEffect._Amount = _Amount;
            NewEffect._OfSpellUser = _OfSpellUser;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeDamageOfLastingSpellEffect CopyEffect = (StrikeDamageOfLastingSpellEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
            _DefaultChoice = CopyEffect._DefaultChoice;
            _Amount = CopyEffect._Amount;
            _OfSpellUser = CopyEffect._OfSpellUser;
        }

        #region Properties

        [Category("Spell")]
        [Description("Path of the action or the spell that lasts on its user, under Life Sim/Spells, without the extension.")]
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

        [Category("Spell")]
        [Description("The option when that spell doesn't last or has none.")]
        [DefaultValue("Force")]
        public string DefaultChoice
        {
            get
            {
                return _DefaultChoice;
            }

            set
            {
                _DefaultChoice = value;
            }
        }

        [Category("Damage")]
        [Description("The added damage.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        [Category("Spell")]
        [Description("True for the lasting spell of the user of the spell these skills belong to, as an aura that strengthens allies, instead of one of the attacker.")]
        [DefaultValue(false)]
        public bool OfSpellUser
        {
            get
            {
                return _OfSpellUser;
            }

            set
            {
                _OfSpellUser = value;
            }
        }

        #endregion
    }
}
