using ProjectEternity.Core;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When an obstacle or a creature stops the push of the Shove, the pushed creature takes one die of damage per step it could not move.
    // The creature it collides with takes the same damage.
    public sealed class ShovePushCollisionDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Shove Push Collision Damage";

        private string _DamageType = "Bludgeoning";
        private int _DiceFaces = 6;

        public ShovePushCollisionDamageEffect()
            : base(Name, false)
        {
        }

        public ShovePushCollisionDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _DiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_DiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Skirmish Fight = Params.BattleContext.Fight;
            CombatPushResult PushResult = Params.ShovePushContext.PushResult;
            if (PushResult.BlockingCombatant == null && !PushResult.HitSolid)
            {
                return "No collision";
            }

            int PreventedSteps = PushResult.RequestedSteps - PushResult.MovedSteps;
            int Damage = 0;
            for (int S = 0; S < PreventedSteps; S++)
            {
                Damage += RandomHelper.Next(_DiceFaces) + 1;
            }

            LifeSimCombatOperations.ApplyDamage(PushResult.Target, _DamageType, Damage);
            if (PushResult.BlockingCombatant != null)
            {
                LifeSimCombatOperations.ApplyDamage(PushResult.BlockingCombatant, _DamageType, Damage);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(PushResult.Target).AddText(" collides with ").AddCombatant(PushResult.BlockingCombatant).AddText("."));
            }
            else
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(PushResult.Target).AddText(" hits a solid obstacle."));
            }

            return Damage + " collision damage";
        }

        protected override BaseEffect DoCopy()
        {
            ShovePushCollisionDamageEffect NewEffect = new ShovePushCollisionDamageEffect(Params);

            NewEffect._DamageType = _DamageType;
            NewEffect._DiceFaces = _DiceFaces;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ShovePushCollisionDamageEffect CopyEffect = (ShovePushCollisionDamageEffect)Copy;

            _DamageType = CopyEffect._DamageType;
            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Damage")]
        [Description("Type of the damage of the collision.")]
        [DefaultValue("Bludgeoning")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        [Category("Damage")]
        [Description("Faces of the die rolled for each step the pushed creature could not move.")]
        [DefaultValue(6)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }
            set
            {
                _DiceFaces = value;
            }
        }

        #endregion
    }
}
