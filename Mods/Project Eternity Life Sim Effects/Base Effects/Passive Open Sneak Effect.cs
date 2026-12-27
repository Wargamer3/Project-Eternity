using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can end a successful Sneak without cover nor concealment: it stays unseen as long as it does nothing but Sneak, and has one of them at the end of its turn.
    public sealed class PassiveOpenSneakEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Open Sneak";

        private bool _OnlyInDimLight = false;

        public PassiveOpenSneakEffect()
            : base(Name, false)
        {
        }

        public PassiveOpenSneakEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OnlyInDimLight = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OnlyInDimLight);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            if (_OnlyInDimLight)
            {
                Combat.SneaksInDimLight = true;
            }
            else
            {
                Combat.SneaksInOpen = true;
            }

            return "Sneaks in the open";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveOpenSneakEffect NewEffect = new PassiveOpenSneakEffect(Params);
            NewEffect._OnlyInDimLight = _OnlyInDimLight;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveOpenSneakEffect CopyEffect = (PassiveOpenSneakEffect)Copy;
            _OnlyInDimLight = CopyEffect._OnlyInDimLight;
        }

        #region Properties

        [Category("Sneak")]
        [Description("True for one that does so only where the light is dim or out.")]
        [DefaultValue(false)]
        public bool OnlyInDimLight
        {
            get
            {
                return _OnlyInDimLight;
            }

            set
            {
                _OnlyInDimLight = value;
            }
        }

        #endregion
    }
}
