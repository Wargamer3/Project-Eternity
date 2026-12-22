using System.IO;
using System;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hurt that triggered the reaction leaves the creature with at least the Hit Points, as one that keeps it at 1 Hit Point instead of 0. Added at the
    // moment a hurt would bring the creature to 0 Hit Points.
    public sealed class HurtLeavesHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Hurt Leaves Hit Points";

        private int _HitPoints = 1;

        public HurtLeavesHitPointsEffect()
            : base(Name, false)
        {
        }

        public HurtLeavesHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPoints = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPoints);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.Hurt != null && !Trigger.Hurt.IsTaken;
        }

        protected override string DoExecuteEffect()
        {
            HurtEvent TriggeringHurt = Params.SpellCastContext.Trigger.Hurt;
            TriggeringHurt.MinimumHitPoints = Math.Max(TriggeringHurt.MinimumHitPoints, _HitPoints);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(TriggeringHurt.Target).AddText(" keeps at least ").AddNumber(_HitPoints).AddText(" Hit Points."));

            return "Hurt leaves Hit Points";
        }

        // The AI always keeps its Hit Points.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            HurtLeavesHitPointsEffect NewEffect = new HurtLeavesHitPointsEffect(Params);

            NewEffect._HitPoints = _HitPoints;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            HurtLeavesHitPointsEffect CopyEffect = (HurtLeavesHitPointsEffect)Copy;

            _HitPoints = CopyEffect._HitPoints;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("The Hit Points the creature keeps at least.")]
        [DefaultValue(1)]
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

        #endregion
    }
}
