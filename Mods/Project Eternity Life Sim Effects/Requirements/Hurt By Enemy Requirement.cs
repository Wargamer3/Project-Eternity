using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments about a hurt, valid when an enemy of the character deals it.
    public sealed class HurtByEnemyRequirement : LifeSimRequirement
    {
        private bool _MustBeSeen = true;

        public HurtByEnemyRequirement()
            : this(null)
        {
        }

        public HurtByEnemyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Hurt By Enemy", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MustBeSeen = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MustBeSeen);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter HurtSource = Params.SpellCastContext.Trigger.Hurt.Source;
            PlayerCharacter Self = Params.BattleContext.Self;
            if (HurtSource == null || !Params.BattleContext.Fight.Relations.IsEnemy(Self, HurtSource))
            {
                return false;
            }

            return !_MustBeSeen || ConditionRules.SeesCreature(Self, HurtSource);
        }

        public override BaseSkillRequirement Copy()
        {
            HurtByEnemyRequirement NewRequirement = new HurtByEnemyRequirement(Params);
            NewRequirement._MustBeSeen = _MustBeSeen;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            HurtByEnemyRequirement CopyRequirement = (HurtByEnemyRequirement)Copy;
            _MustBeSeen = CopyRequirement._MustBeSeen;
        }

        #region Properties

        [Category("Hurt")]
        [Description("True when the character must see that enemy.")]
        [DefaultValue(true)]
        public bool MustBeSeen
        {
            get
            {
                return _MustBeSeen;
            }
            set
            {
                _MustBeSeen = value;
            }
        }

        #endregion
    }
}
