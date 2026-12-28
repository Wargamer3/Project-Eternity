using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Whoever would move the creature must succeed at a check against the DC of the spell, or the creature stays where it is: the best of its Athletics and of its spell
    // attacks. A movement that already needed a check only needs this one when the DC of the spell is higher. Runs at the Would Be Moved moment of a lasting spell.
    public sealed class ForcedMovementNeedsCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Forced Movement Needs Check";

        private int _PushFeet = 5;

        public ForcedMovementNeedsCheckEffect()
            : base(Name, false)
        {
        }

        public ForcedMovementNeedsCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PushFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_PushFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ForcedMovement TriggeringMovement = SpellCastContext.Trigger.ForcedMovement;
            PlayerCharacter Mover = TriggeringMovement.Mover;
            PlayerCharacter MovedCreature = TriggeringMovement.MovedCreature;
            int DifficultyClass = SpellCastContext.LastingSpell.DifficultyClass;
            if (TriggeringMovement.FollowsCheck && DifficultyClass <= SaveDifficulty.GetDC(MovedCreature, "Fortitude"))
            {
                return "Moved by its check";
            }

            int Modifier = Math.Max(Mover.Combat.GetAthleticsModifier(), Mover.Combat.GetBestSpellAttackModifier());
            StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, Modifier, 0, DifficultyClass);
            Skirmish Fight = Params.BattleContext.Fight;
            if (Degree >= StrikeDegree.Success)
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Mover).AddText(" tears ").AddCombatant(MovedCreature).AddText(" from its hold."));
                return "Moved";
            }

            TriggeringMovement.AllowedFeet = 0f;
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Mover).AddText(" fails to move ").AddCombatant(MovedCreature).AddText("."));
            if (_PushFeet > 0)
            {
                Vector3 Direction = CombatFrame.PositionSeenBy(MovedCreature, Mover) - MovedCreature.Position;
                MovedCreature.Combat.CombatEncounter.ForceCombatantMovement(MovedCreature, Mover, Direction, _PushFeet / 5, false, null);
            }

            return "Anchored";
        }

        protected override BaseEffect DoCopy()
        {
            ForcedMovementNeedsCheckEffect NewEffect = new ForcedMovementNeedsCheckEffect(Params);
            NewEffect._PushFeet = _PushFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ForcedMovementNeedsCheckEffect CopyEffect = (ForcedMovementNeedsCheckEffect)Copy;
            _PushFeet = CopyEffect._PushFeet;
        }

        #region Properties

        [Category("Effects")]
        [Description("How far the creature pushes back the one that failed to move it, in feet. 0 for nothing.")]
        [DefaultValue(5)]
        public int PushFeet
        {
            get
            {
                return _PushFeet;
            }

            set
            {
                _PushFeet = value;
            }
        }

        #endregion
    }
}
