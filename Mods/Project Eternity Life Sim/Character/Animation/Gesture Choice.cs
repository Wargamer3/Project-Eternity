using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Asks the chains of effects which gesture a cast or a maneuver is made with: the usual ones first, then those of the character, then the spell itself. The last one that
    // chooses is right.
    public static class GestureChoice
    {
        private const string UsualChainPath = "Content/Life Sim/Effect Chains/Gestures/Usual Gestures.pesc";

        // The gestures a character that casts spells is likely to make: their clips are read before it needs them.
        public static readonly List<string> ListPreparedCastGestureName = new List<string>
        {
            GestureNames.ThrowSpell, GestureNames.SeizeWithSpell, GestureNames.PushSpell, GestureNames.HurlSpell, GestureNames.BeamSpell, GestureNames.GroundSlam, GestureNames.RaiseHand,
            GestureNames.RaiseHands, GestureNames.RaiseArea, GestureNames.RadiateSpell, GestureNames.HealAlly, GestureNames.HealSelf, GestureNames.HealFallen, GestureNames.SustainSpell,
            GestureNames.Counterspell,
        };

        private static readonly List<BaseAutomaticSkill> ListUsualSkill = new List<BaseAutomaticSkill>();

        // Reads the usual choices while the game loads.
        public static void Load()
        {
            using FileStream FS = new FileStream(UsualChainPath, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            ListUsualSkill.Clear();
            int SkillCount = BR.ReadInt32();
            for (int S = 0; S < SkillCount; S++)
            {
                ListUsualSkill.Add(new BaseAutomaticSkill(BR, LifeSimCharacterParams.DicRequirement, LifeSimCharacterParams.DicEffect, LifeSimCharacterParams.DicAutomaticSkillTarget));
            }
        }

        // Null for a cast without a gesture, as an action that is seen by itself.
        public static Gesture GetCastGesture(PlayerCharacter Performer, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListTarget)
        {
            // The conditions read the context of this cast, whatever was cast since it started.
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            PlayerCharacter PreviousSelf = BattleContext.Self;
            PlayerCharacter PreviousOpponent = BattleContext.Opponent;
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.ResumeCast(SpellCastContext);
            Begin(Performer, ListTarget, string.Empty);
            Choose(ListUsualSkill, LifeSimRequirement.ChoosesCastGestureRequirementName);
            Choose(Performer.GetTraitSkills(SpellCastContext.LastingSpell), LifeSimRequirement.ChoosesCastGestureRequirementName);
            Choose(SpellCastContext.CastSpell.ListActiveSkill, LifeSimRequirement.ChoosesCastGestureRequirementName);
            SpellCasts.EndNestedCast();
            BattleContext.Self = PreviousSelf;
            BattleContext.Opponent = PreviousOpponent;
            return GetChosenGesture();
        }

        // ManeuverName: as Trip. Target: null for a maneuver made on nobody.
        public static Gesture GetManeuverGesture(PlayerCharacter ManeuverUser, string ManeuverName, PlayerCharacter Target)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            if (Target != null)
            {
                ListTarget.Add(Target);
            }

            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            PlayerCharacter PreviousSelf = BattleContext.Self;
            PlayerCharacter PreviousOpponent = BattleContext.Opponent;
            Begin(ManeuverUser, ListTarget, ManeuverName);
            Choose(ListUsualSkill, LifeSimRequirement.ChoosesManeuverGestureRequirementName);
            Choose(ManeuverUser.GetTraitSkills(), LifeSimRequirement.ChoosesManeuverGestureRequirementName);
            BattleContext.Self = PreviousSelf;
            BattleContext.Opponent = PreviousOpponent;
            return GetChosenGesture();
        }

        private static void Begin(PlayerCharacter GestureUser, List<PlayerCharacter> ListTarget, string ManeuverName)
        {
            LifeSimGestureContext GestureContext = LifeSimCharacterParams.GlobalParams.GestureContext;
            GestureContext.ListTarget.Clear();
            GestureContext.ManeuverName = ManeuverName;
            GestureContext.GestureName = string.Empty;
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = GestureUser;
            BattleContext.Opponent = null;
            foreach (PlayerCharacter Target in ListTarget)
            {
                if (Target != null)
                {
                    GestureContext.ListTarget.Add(Target);
                    if (BattleContext.Opponent == null)
                    {
                        BattleContext.Opponent = Target;
                    }
                }
            }
        }

        private static void Choose(List<BaseAutomaticSkill> ListSkill, string MomentRequirementName)
        {
            foreach (BaseAutomaticSkill ActiveSkill in ListSkill)
            {
                ActiveSkill.AddSkillEffectsToTarget(MomentRequirementName);
            }
        }

        private static Gesture GetChosenGesture()
        {
            string GestureName = LifeSimCharacterParams.GlobalParams.GestureContext.GestureName;
            if (GestureName.Length == 0)
            {
                return null;
            }

            return Gesture.Get(GestureName);
        }
    }
}
