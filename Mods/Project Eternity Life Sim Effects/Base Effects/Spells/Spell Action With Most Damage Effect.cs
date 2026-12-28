using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the spell hurt its creatures, its user uses an action that knows the most damage one of them took, as a seed that blooms with the life it drew. The action reads
    // it
    // with a Spell Stored Healing, Spell Stored Damage or Spell Stored Temporary Hit Points effect. Added at the Spell Cast moment.
    public sealed class SpellActionWithMostDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action With Most Damage";

        private string _ActionPath = "";
        private SpellMostDamageFollowUp.Recipients _Recipient = SpellMostDamageFollowUp.Recipients.SpellUser;
        private int _Multiplier = 1;
        private int _Divisor = 1;

        public SpellActionWithMostDamageEffect()
            : base(Name, false)
        {
        }

        public SpellActionWithMostDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
            _Recipient = (SpellMostDamageFollowUp.Recipients)BR.ReadByte();
            _Multiplier = BR.ReadInt32();
            _Divisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
            BW.Write((byte)_Recipient);
            BW.Write(_Multiplier);
            BW.Write(_Divisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellMostDamageFollowUp(_ActionPath, _Recipient, _Multiplier, _Divisor));
            return "Uses " + _ActionPath + " with its damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionWithMostDamageEffect NewEffect = new SpellActionWithMostDamageEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            NewEffect._Recipient = _Recipient;
            NewEffect._Multiplier = _Multiplier;
            NewEffect._Divisor = _Divisor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionWithMostDamageEffect CopyEffect = (SpellActionWithMostDamageEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
            _Recipient = CopyEffect._Recipient;
            _Multiplier = CopyEffect._Multiplier;
            _Divisor = CopyEffect._Divisor;
        }

        #region Properties

        [Category("Action")]
        [Description("The path of the action.")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }

            set
            {
                _ActionPath = value;
            }
        }

        [Category("Action")]
        [Description("Who the action goes to: the spell user, the target of the spell, or a creature the spell user chooses.")]
        [DefaultValue(SpellMostDamageFollowUp.Recipients.SpellUser)]
        public SpellMostDamageFollowUp.Recipients Recipient
        {
            get
            {
                return _Recipient;
            }

            set
            {
                _Recipient = value;
            }
        }

        [Category("Amount")]
        [Description("The damage is multiplied by this.")]
        [DefaultValue(1)]
        public int Multiplier
        {
            get
            {
                return _Multiplier;
            }

            set
            {
                _Multiplier = value;
            }
        }

        [Category("Amount")]
        [Description("Then divided by this, rounded down.")]
        [DefaultValue(1)]
        public int Divisor
        {
            get
            {
                return _Divisor;
            }

            set
            {
                _Divisor = value;
            }
        }

        #endregion
    }
}
