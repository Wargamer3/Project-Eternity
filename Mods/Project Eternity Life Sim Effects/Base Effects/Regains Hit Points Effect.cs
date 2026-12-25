using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character regains Hit Points at once, even unconscious, as one a spirit saves from death. Added at the moment the reaction acts on.
    public sealed class RegainsHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Regains Hit Points";

        private int _HitPoints = 0;
        private int _HitPointsPerLevel = 1;

        public RegainsHitPointsEffect()
            : base(Name, false)
        {
        }

        public RegainsHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPoints = BR.ReadInt32();
            _HitPointsPerLevel = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPoints);
            BW.Write(_HitPointsPerLevel);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            int HealAmount = _HitPoints + _HitPointsPerLevel * Self.Level;
            Fight.Spells.HealCreature(Self, HealAmount, false);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Self).AddText(" regains ").AddNumber(HealAmount).AddText(" Hit Points."));
            return "Regains " + HealAmount + " Hit Points";
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            RegainsHitPointsEffect NewEffect = new RegainsHitPointsEffect(Params);
            NewEffect._HitPoints = _HitPoints;
            NewEffect._HitPointsPerLevel = _HitPointsPerLevel;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RegainsHitPointsEffect CopyEffect = (RegainsHitPointsEffect)Copy;
            _HitPoints = CopyEffect._HitPoints;
            _HitPointsPerLevel = CopyEffect._HitPointsPerLevel;
        }

        #region Properties

        [Category("Healing")]
        [Description("The Hit Points regained.")]
        [DefaultValue(0)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }

            set
            {
                _HitPoints = value;
            }
        }

        [Category("Healing")]
        [Description("The Hit Points regained for each level of the character.")]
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

        #endregion
    }
}
