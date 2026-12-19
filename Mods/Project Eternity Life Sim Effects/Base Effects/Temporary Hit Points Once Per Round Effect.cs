using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Offers the character temporary Hit Points, once per round.
    public sealed class TemporaryHitPointsOncePerRoundEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Temporary Hit Points Once Per Round";

        private string _SourceName = "";
        private int _Amount = 20;
        private bool _ExpiresAtTurnStart = true;

        public TemporaryHitPointsOncePerRoundEffect()
            : base(Name, false)
        {
        }

        public TemporaryHitPointsOncePerRoundEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SourceName = BR.ReadString();
            _Amount = BR.ReadInt32();
            _ExpiresAtTurnStart = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SourceName);
            BW.Write(_Amount);
            BW.Write(_ExpiresAtTurnStart);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Recipient = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            if (!Recipient.Combat.SpendOncePerRound(_SourceName, Fight.Round))
            {
                return _SourceName + " was already used this round";
            }

            Fight.OfferTemporaryHitPoints(Recipient, _Amount, _SourceName, _ExpiresAtTurnStart);

            return _Amount + " temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            TemporaryHitPointsOncePerRoundEffect NewEffect = new TemporaryHitPointsOncePerRoundEffect(Params);

            NewEffect._SourceName = _SourceName;
            NewEffect._Amount = _Amount;
            NewEffect._ExpiresAtTurnStart = _ExpiresAtTurnStart;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TemporaryHitPointsOncePerRoundEffect CopyEffect = (TemporaryHitPointsOncePerRoundEffect)Copy;

            _SourceName = CopyEffect._SourceName;
            _Amount = CopyEffect._Amount;
            _ExpiresAtTurnStart = CopyEffect._ExpiresAtTurnStart;
        }

        #region Properties

        [Category("Temporary Hit Points")]
        [Description("Name shown as the source of the temporary Hit Points. It is also what is used once per round.")]
        [DefaultValue("")]
        public string SourceName
        {
            get
            {
                return _SourceName;
            }
            set
            {
                _SourceName = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("Temporary Hit Points offered to the character.")]
        [DefaultValue(20)]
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

        [Category("Temporary Hit Points")]
        [Description("True when the temporary Hit Points are lost at the start of the next turn of the character.")]
        [DefaultValue(true)]
        public bool ExpiresAtTurnStart
        {
            get
            {
                return _ExpiresAtTurnStart;
            }
            set
            {
                _ExpiresAtTurnStart = value;
            }
        }

        #endregion
    }
}
