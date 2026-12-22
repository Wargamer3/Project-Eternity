using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction also reaches the reactor and its allies within the distance that the effect saved against targets, as a united defense: what it does to the save
    // holds for each of them (SaveReaction). Added at the Before Save moment.
    public sealed class SaveReactionReachesAlliesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reaction Reaches Allies";

        private int _DistanceFeet = 30;

        public SaveReactionReachesAlliesEffect()
            : base(Name, false)
        {
        }

        public SaveReactionReachesAlliesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Reactor = Params.BattleContext.Self;
            CombatRelations FightRelations = Params.BattleContext.Fight.Relations;
            SaveReaction UsedReaction = Params.SaveContext.UsedReaction;
            foreach (PlayerCharacter EffectTarget in Params.SaveContext.Save.Effect.ListTarget)
            {
                bool IsReached = EffectTarget == Reactor || (FightRelations.IsAllied(Reactor, EffectTarget) && OverworldEncounter.IsWithinRange(Reactor, EffectTarget, _DistanceFeet));
                if (IsReached && !UsedReaction.ListCreature.Contains(EffectTarget))
                {
                    UsedReaction.ListCreature.Add(EffectTarget);
                }
            }

            return "Save reaction reaches allies";
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            SaveReactionReachesAlliesEffect NewEffect = new SaveReactionReachesAlliesEffect(Params);

            NewEffect._DistanceFeet = _DistanceFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveReactionReachesAlliesEffect CopyEffect = (SaveReactionReachesAlliesEffect)Copy;

            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Save")]
        [Description("How far from the reactor its allies can be, in feet.")]
        [DefaultValue(30)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
