using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Chooses Cast Gesture and Chooses Maneuver Gesture moments, the gesture the character makes. In the chain of a spell or an action, it is the gesture of that one alone.
    public sealed class MakesGestureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Makes Gesture";

        private string _GestureName = "";

        public MakesGestureEffect()
            : base(Name, false)
        {
        }

        public MakesGestureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _GestureName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GestureName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.GestureContext.GestureName = _GestureName;
            return _GestureName;
        }

        protected override BaseEffect DoCopy()
        {
            MakesGestureEffect NewEffect = new MakesGestureEffect(Params);
            NewEffect._GestureName = _GestureName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            MakesGestureEffect CopyEffect = (MakesGestureEffect)Copy;
            _GestureName = CopyEffect._GestureName;
        }

        #region Properties

        [Category("Gesture")]
        [DisplayName("Gesture")]
        [Description("The file of the gesture, under Life Sim/Gestures. Leave it empty for the character to keep still.")]
        [DefaultValue("")]
        [TypeConverter(typeof(GestureNameConverter))]
        public string GestureName
        {
            get
            {
                return _GestureName;
            }
            set
            {
                _GestureName = value;
            }
        }

        #endregion
    }
}
