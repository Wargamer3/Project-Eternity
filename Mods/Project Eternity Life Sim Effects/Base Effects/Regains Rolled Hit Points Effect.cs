using ProjectEternity.Core;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character regains Hit Points, which are rolled.
    public sealed class RegainsRolledHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Regains Rolled Hit Points";

        private int _DiceCount = 4;
        private int _DiceFaces = 8;

        public RegainsRolledHitPointsEffect()
            : base(Name, false)
        {
        }

        public RegainsRolledHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            int HealAmount = 0;
            for (int D = 0; D < _DiceCount; D++)
            {
                HealAmount += RandomHelper.Next(_DiceFaces) + 1;
            }

            Fight.Spells.HealCreature(Self, HealAmount, false);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Self).AddText(" regains ").AddNumber(HealAmount).AddText(" Hit Points."));
            return "Regains " + HealAmount + " Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            RegainsRolledHitPointsEffect NewEffect = new RegainsRolledHitPointsEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RegainsRolledHitPointsEffect CopyEffect = (RegainsRolledHitPointsEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("How many dice.")]
        [DefaultValue(4)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }

            set
            {
                _DiceCount = value;
            }
        }

        [Category("Hit Points")]
        [Description("How many faces they have.")]
        [DefaultValue(8)]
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
