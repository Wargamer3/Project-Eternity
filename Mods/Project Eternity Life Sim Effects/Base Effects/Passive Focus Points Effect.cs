using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character's focus pool gains Focus Points, as the 2 a psychic starts with without focus spells. The pool holds 3 at most.
    public sealed class PassiveFocusPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Focus Points";

        private int _Points = 1;

        public PassiveFocusPointsEffect()
            : base(Name, false)
        {
        }

        public PassiveFocusPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Points = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Points);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.Focus.GrantedPoints += _Points;
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFocusPointsEffect NewEffect = new PassiveFocusPointsEffect(Params);
            NewEffect._Points = _Points;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveFocusPointsEffect CopyEffect = (PassiveFocusPointsEffect)Copy;
            _Points = CopyEffect._Points;
        }

        #region Properties

        [Category("Focus")]
        [Description("Focus Points added to the character's focus pool, along with one for each focus spell it knows, up to 3.")]
        [DefaultValue(1)]
        public int Points
        {
            get
            {
                return _Points;
            }
            set
            {
                _Points = value;
            }
        }

        #endregion
    }
}
