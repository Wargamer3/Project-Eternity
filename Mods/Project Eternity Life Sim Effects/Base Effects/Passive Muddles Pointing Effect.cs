using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that Points Out the character has to beat a flat check: nobody understands where it is otherwise. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveMuddlesPointingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Muddles Pointing";

        private int _Difficulty = 14;

        public PassiveMuddlesPointingEffect()
            : base(Name, false)
        {
        }

        public PassiveMuddlesPointingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Difficulty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Difficulty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.PointedOutDifficulty = _Difficulty;
            return "Hard to point out";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveMuddlesPointingEffect NewEffect = new PassiveMuddlesPointingEffect(Params);
            NewEffect._Difficulty = _Difficulty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveMuddlesPointingEffect CopyEffect = (PassiveMuddlesPointingEffect)Copy;
            _Difficulty = CopyEffect._Difficulty;
        }

        #region Properties

        [Category("Stealth")]
        [Description("The DC of the flat check.")]
        [DefaultValue(14)]
        public int Difficulty
        {
            get
            {
                return _Difficulty;
            }

            set
            {
                _Difficulty = value;
            }
        }

        #endregion
    }
}
