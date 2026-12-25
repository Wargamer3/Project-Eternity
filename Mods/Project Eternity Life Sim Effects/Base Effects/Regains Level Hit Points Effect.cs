using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character regains Hit Points for each of its levels, even as it lies dying, as many times a day as the skill says: a life that comes back.
    public sealed class RegainsLevelHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Regains Level Hit Points";

        private int _HitPointsPerLevel = 1;
        private string _DailyUseName = "";

        public RegainsLevelHitPointsEffect()
            : base(Name, false)
        {
        }

        public RegainsLevelHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPointsPerLevel = BR.ReadInt32();
            _DailyUseName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPointsPerLevel);
            BW.Write(_DailyUseName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter HealedCreature = Params.BattleContext.Self;
            if (_DailyUseName.Length > 0)
            {
                HealedCreature.Combat.InnateUses.Use(_DailyUseName);
            }

            int HitPoints = HealedCreature.Level * _HitPointsPerLevel;
            Params.BattleContext.Fight.Spells.HealCreature(HealedCreature, HitPoints, false);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(HealedCreature).AddText(" regained ").AddNumber(HitPoints).AddText(" HP."));
            return "Regains " + HitPoints;
        }

        protected override BaseEffect DoCopy()
        {
            RegainsLevelHitPointsEffect NewEffect = new RegainsLevelHitPointsEffect(Params);
            NewEffect._HitPointsPerLevel = _HitPointsPerLevel;
            NewEffect._DailyUseName = _DailyUseName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RegainsLevelHitPointsEffect CopyEffect = (RegainsLevelHitPointsEffect)Copy;
            _HitPointsPerLevel = CopyEffect._HitPointsPerLevel;
            _DailyUseName = CopyEffect._DailyUseName;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("Hit Points for each level.")]
        [DefaultValue(1)]
        public int HitPointsPerLevel
        {
            get
            {
                return _HitPointsPerLevel;
            }

            set
            {
                _HitPointsPerLevel = value;
            }
        }

        [Category("Hit Points")]
        [Description("The name its use counts under for the day (Character Daily Uses Left). Empty for none.")]
        [DefaultValue("")]
        public string DailyUseName
        {
            get
            {
                return _DailyUseName;
            }

            set
            {
                _DailyUseName = value;
            }
        }

        #endregion
    }
}
