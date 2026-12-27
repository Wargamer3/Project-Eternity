using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is immune to some effects, by their traits, and to some conditions, by their names.
    public sealed class PassiveImmunityEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Immunity";

        private string _Immunities = "";

        public PassiveImmunityEffect()
            : base(Name, false)
        {
        }

        public PassiveImmunityEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Immunities = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Immunities);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (string ImmunityName in _Immunities.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.BattleContext.Self.Combat.ListPassiveImmunity.Add(ImmunityName);
            }

            return "Immune to " + _Immunities;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveImmunityEffect NewEffect = new PassiveImmunityEffect(Params);
            NewEffect._Immunities = _Immunities;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveImmunityEffect CopyEffect = (PassiveImmunityEffect)Copy;
            _Immunities = CopyEffect._Immunities;
        }

        #region Properties

        [Category("Defenses")]
        [Description("The names of the traits and of the conditions, separated by |, as Sleep|Paralyzed.")]
        [DefaultValue("")]
        public string Immunities
        {
            get
            {
                return _Immunities;
            }

            set
            {
                _Immunities = value;
            }
        }

        #endregion
    }
}
