using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The actions of the character with the trait that cost a single action cost none, as the ways to shape a spell of a master. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveFreeActionsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Free Actions";

        private string _TraitPath = "";

        public PassiveFreeActionsEffect()
            : base(Name, false)
        {
        }

        public PassiveFreeActionsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.MakeTraitFree(_TraitPath);
            return "Free actions";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFreeActionsEffect NewEffect = new PassiveFreeActionsEffect(Params);
            NewEffect._TraitPath = _TraitPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveFreeActionsEffect CopyEffect = (PassiveFreeActionsEffect)Copy;
            _TraitPath = CopyEffect._TraitPath;
        }

        #region Properties

        [Category("Action")]
        [Description("The path of the trait under Life Sim/Traits.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }

            set
            {
                _TraitPath = value;
            }
        }

        #endregion
    }
}
