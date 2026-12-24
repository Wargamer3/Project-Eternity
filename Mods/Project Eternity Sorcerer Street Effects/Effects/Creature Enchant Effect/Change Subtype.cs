using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The creature counts as another subtype, only for the battle when used in one.
    public sealed class ChangeSubtypeEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Change Subtype";

        private string _Subtype = "";

        public ChangeSubtypeEffect()
            : base(Name, false)
        {
        }

        public ChangeSubtypeEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Subtype = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Subtype);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ReplacementSubtype = _Subtype;
            return "Becomes " + _Subtype;
        }

        protected override BaseEffect DoCopy()
        {
            ChangeSubtypeEffect NewEffect = new ChangeSubtypeEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeSubtypeEffect SourceEffect = (ChangeSubtypeEffect)Copy;
            _Subtype = SourceEffect._Subtype;
        }

        #region Properties

        [Category("Effects")]
        [Description("The subtype the creature takes, such as Plant.")]
        [DefaultValue("")]
        public string Subtype
        {
            get
            {
                return _Subtype;
            }
            set
            {
                _Subtype = value;
            }
        }

        #endregion
    }
}
