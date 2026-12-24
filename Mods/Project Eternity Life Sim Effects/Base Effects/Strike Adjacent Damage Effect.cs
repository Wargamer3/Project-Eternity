using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike also hurts creatures beside the one it hit, as the edge of an axe: the attacker chooses them among the enemies within its reach whose Armor Class is lower than the
    // attack roll. Each takes what the weapon dice showed. Runs at the After Strike Hit moment.
    public sealed class StrikeAdjacentDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Adjacent Damage";

        private int _CreatureCount = 1;

        public StrikeAdjacentDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeAdjacentDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CreatureCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CreatureCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            Params.BattleContext.Fight.StartSequence(new EncounterAdjacentDamage(Params.BattleContext.Fight, Attacker, Params.BattleContext.Opponent, Params.BattleContext.Roll, _CreatureCount), Attacker);

            return "Damage beside the target";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeAdjacentDamageEffect NewEffect = new StrikeAdjacentDamageEffect(Params);

            NewEffect._CreatureCount = _CreatureCount;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeAdjacentDamageEffect CopyEffect = (StrikeAdjacentDamageEffect)Copy;

            _CreatureCount = CopyEffect._CreatureCount;
        }

        #region Properties

        [Category("Damage")]
        [Description("How many creatures beside the target are hurt.")]
        [DefaultValue(1)]
        public int CreatureCount
        {
            get
            {
                return _CreatureCount;
            }
            set
            {
                _CreatureCount = value;
            }
        }

        #endregion
    }
}
