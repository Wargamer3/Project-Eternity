using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character remembers its opponent for what it just did, as a creature it saw casting a spell (Life Sim Opponent Remembered).
    public sealed class RememberOpponentEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Remember Opponent";

        private string _MemoryName = "";
        private float _Hours = 1f;

        public RememberOpponentEffect()
            : base(Name, false)
        {
        }

        public RememberOpponentEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MemoryName = BR.ReadString();
            _Hours = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MemoryName);
            BW.Write(_Hours);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Witness = Params.BattleContext.Self;
            Witness.Combat.RememberedCreatures.Remember(_MemoryName, Params.BattleContext.Opponent, Witness.SimHour + _Hours);
            return "Remembers " + _MemoryName;
        }

        protected override BaseEffect DoCopy()
        {
            RememberOpponentEffect NewEffect = new RememberOpponentEffect(Params);
            NewEffect._MemoryName = _MemoryName;
            NewEffect._Hours = _Hours;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RememberOpponentEffect CopyEffect = (RememberOpponentEffect)Copy;
            _MemoryName = CopyEffect._MemoryName;
            _Hours = CopyEffect._Hours;
        }

        #region Properties

        [Category("Memory")]
        [Description("Name of what the opponent did, the same as in Life Sim Opponent Remembered.")]
        [DefaultValue("")]
        public string MemoryName
        {
            get
            {
                return _MemoryName;
            }
            set
            {
                _MemoryName = value;
            }
        }

        [Category("Memory")]
        [Description("Hours of the world before the character forgets.")]
        [DefaultValue(1f)]
        public float Hours
        {
            get
            {
                return _Hours;
            }
            set
            {
                _Hours = value;
            }
        }

        #endregion
    }
}
