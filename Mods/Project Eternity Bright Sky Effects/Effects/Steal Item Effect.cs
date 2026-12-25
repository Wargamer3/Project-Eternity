using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The hit can take one of the items the monster would leave. Goes with the Damage Dealt requirement.
    /// </summary>
    public sealed class StealItemEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Steal Item";
        private const int DefaultChance = 12;
        private const int DefaultSecondItemChance = 20;

        private int _Chance;
        private int _SecondItemChance;

        public StealItemEffect()
            : this(null)
        {
        }

        public StealItemEffect(DarkCloud2EffectParams Params)
            : base(Name, Params)
        {
            _Chance = DefaultChance;
            _SecondItemChance = DefaultSecondItemChance;
        }

        protected override void Load(BinaryReader BR)
        {
            _Chance = BR.ReadInt32();
            _SecondItemChance = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Chance);
            BW.Write(_SecondItemChance);
        }

        protected override string DoExecuteEffect()
        {
            WeaponEffectContext Context = Params.GlobalContext;
            int Roll = (Context.Monsters.MonsterRandom.Next(100) + Context.Monsters.MonsterRandom.Next(100)) / 2;
            if (Roll <= HitChance.Share(_Chance, Context.Hit))
            {
                Context.Monsters.StealItem(Context.Target, _SecondItemChance);
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            StealItemEffect NewEffect = new StealItemEffect(Params);
            NewEffect._Chance = _Chance;
            NewEffect._SecondItemChance = _SecondItemChance;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StealItemEffect CopiedEffect = (StealItemEffect)Copy;
            _Chance = CopiedEffect._Chance;
            _SecondItemChance = CopiedEffect._SecondItemChance;
        }

        #region Properties

        [Category("Chance"),
        Description("Chance in percent, shared between the hits of a same blow and rolled with two dice: the lower ones are rarer."),
        DefaultValue(DefaultChance)]
        public int Chance
        {
            get
            {
                return _Chance;
            }
            set
            {
                _Chance = value;
            }
        }

        [Category("Chance"),
        Description("Chance in percent to take the second item of the monster rather than the first."),
        DefaultValue(DefaultSecondItemChance)]
        public int SecondItemChance
        {
            get
            {
                return _SecondItemChance;
            }
            set
            {
                _SecondItemChance = value;
            }
        }

        #endregion
    }
}
