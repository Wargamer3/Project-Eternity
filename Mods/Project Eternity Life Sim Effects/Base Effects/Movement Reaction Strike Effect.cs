using ProjectEternity.Core;
using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction of the character is a melee Strike against the opponent that moves or gives it another opening, with its weapon or its unarmed attack.
    // The skills that follow this effect are activated once that Strike is over.
    public sealed class MovementReactionStrikeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Movement Reaction Strike";

        private string _LongReachStancePath = "";
        private int _ReachBonusFeet = 5;
        private string _RangedStancePath = "";
        private int _RangedReactionFeet = 5;

        public MovementReactionStrikeEffect()
            : base(Name, false)
        {
        }

        public MovementReactionStrikeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LongReachStancePath = BR.ReadString();
            _ReachBonusFeet = BR.ReadInt32();
            _RangedStancePath = BR.ReadString();
            _RangedReactionFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LongReachStancePath);
            BW.Write(_ReachBonusFeet);
            BW.Write(_RangedStancePath);
            BW.Write(_RangedReactionFeet);
        }

        public override bool CanActivate()
        {
            return GetReactionWeapon() != null;
        }

        private Weapon GetReactionWeapon()
        {
            PlayerCharacter Reactor = Params.BattleContext.Self;
            int RangedFeet = Reactor.Combat.RangedReactionFeet;
            if (Reactor.Combat.IsInStance(_RangedStancePath))
            {
                RangedFeet = Math.Max(RangedFeet, _RangedReactionFeet);
            }

            return MeleeReach.GetReactionWeapon(Reactor, Params.BattleContext.Opponent, GetReachBonusFeet(), RangedFeet);
        }

        private int GetReachBonusFeet()
        {
            if (Params.BattleContext.Self.Combat.IsInStance(_LongReachStancePath))
            {
                return _ReachBonusFeet;
            }

            return 0;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Reactor = Params.BattleContext.Self;
            PlayerCharacter Mover = Params.BattleContext.Opponent;
            Skirmish Fight = Params.BattleContext.Fight;
            LifeSimWatcherReactionContext ReactionContext = Params.WatcherReactionContext;
            string ReactionName = ReactionContext.ReactionName;
            Weapon ReactionWeapon = GetReactionWeapon();
            float ReachFeet = 0f;
            int ReachBonusFeet = GetReachBonusFeet();
            if (ReachBonusFeet > 0 && ReactionWeapon.WeaponType == Weapon.WeaponTypes.Melee)
            {
                ReachFeet = MeleeReach.GetFeet(Reactor, ReactionWeapon) + ReachBonusFeet;
            }

            // The Strike can play other skills before it comes back: nothing is read from the contexts after it.
            EncounterReactionStrike StartedStrike = Fight.Strikes.StartReactionStrike(Reactor, Mover, ReactionWeapon, RandomHelper.Next(20) + 1, ReactionName, 0, true, ReachFeet);
            if (StartedStrike != null)
            {
                StartedStrike.ListActiveSkill.AddRange(ListFollowingSkill);
            }

            ReactionContext.StartedStrike = StartedStrike;

            return ReactionName;
        }

        protected override BaseEffect DoCopy()
        {
            MovementReactionStrikeEffect NewEffect = new MovementReactionStrikeEffect(Params);
            NewEffect._LongReachStancePath = _LongReachStancePath;
            NewEffect._ReachBonusFeet = _ReachBonusFeet;
            NewEffect._RangedStancePath = _RangedStancePath;
            NewEffect._RangedReactionFeet = _RangedReactionFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            MovementReactionStrikeEffect CopyEffect = (MovementReactionStrikeEffect)Copy;
            _LongReachStancePath = CopyEffect._LongReachStancePath;
            _ReachBonusFeet = CopyEffect._ReachBonusFeet;
            _RangedStancePath = CopyEffect._RangedStancePath;
            _RangedReactionFeet = CopyEffect._RangedReactionFeet;
        }

        #region Properties

        [Category("Reach")]
        [Description("Capability path of the stance in which a melee weapon held reaches farther for the Strike, as a lunge. Empty for none.")]
        [DefaultValue("")]
        public string LongReachStancePath
        {
            get
            {
                return _LongReachStancePath;
            }
            set
            {
                _LongReachStancePath = value;
            }
        }

        [Category("Reach")]
        [Description("How much farther the weapon reaches in that stance, in feet.")]
        [DefaultValue(5)]
        public int ReachBonusFeet
        {
            get
            {
                return _ReachBonusFeet;
            }
            set
            {
                _ReachBonusFeet = value;
            }
        }

        [Category("Reach")]
        [Description("Capability path of the stance in which the Strike can be made with a loaded ranged weapon. Empty for none.")]
        [DefaultValue("")]
        public string RangedStancePath
        {
            get
            {
                return _RangedStancePath;
            }
            set
            {
                _RangedStancePath = value;
            }
        }

        [Category("Reach")]
        [Description("How close the opponent must be for the ranged weapon in that stance, in feet.")]
        [DefaultValue(5)]
        public int RangedReactionFeet
        {
            get
            {
                return _RangedReactionFeet;
            }
            set
            {
                _RangedReactionFeet = value;
            }
        }

        #endregion
    }
}
