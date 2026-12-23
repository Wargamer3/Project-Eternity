using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Targeted By Hostile Action moment, valid when the action is an attack, as a Strike, a spell attack or a Grapple.
    public sealed class HostileActionIsAttackRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public HostileActionIsAttackRequirement()
            : this(null)
        {
        }

        public HostileActionIsAttackRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Hostile Action Is Attack", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.TriggeringAction.IsAttack != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            HostileActionIsAttackRequirement NewRequirement = new HostileActionIsAttackRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            HostileActionIsAttackRequirement CopyRequirement = (HostileActionIsAttackRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Hostile Action")]
        [Description("Valid when it isn't an attack instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
