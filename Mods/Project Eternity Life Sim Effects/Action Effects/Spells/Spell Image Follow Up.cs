using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The images of the spell appear once it is cast.
    public sealed class SpellImageFollowUp : SpellFollowUp
    {
        // How far behind the target an image that draws its eyes stands.
        private const float BehindTargetFeet = 20f;
        private const int AIStrikeCount = 2;
        private const int ArrivalActions = 2;

        private readonly SpellImageRules Rules;

        public SpellImageFollowUp(SpellImageRules Rules)
        {
            this.Rules = Rules;
        }

        // What the image would deal in two turns, for one that strikes. The others draw a blow each, which its user is spared. Nothing more for one who has images already.
        public override int GetAIDamage(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            LifeSimSpellCastContext SpellCastContext = LifeSimCharacterParams.GlobalParams.SpellCastContext;
            // The other creatures near the image add nothing: it only strikes one, or draws one blow.
            if (Rules.SharesLife || Creature != SpellCastContext.Target || SpellImages.GetImagesOf(SpellUser).Count > 0)
            {
                return 0;
            }

            if (Rules.Body != null && Rules.Body.AIActionPath.Length > 0)
            {
                return GetAIActionDamage(SpellUser, Rules.Body.AIActionPath, Creature) * AIStrikeCount;
            }

            if (Rules.CanStrike())
            {
                return Rules.GetAverageStrikeDamage(SpellCastContext.CastRank, SpellCastContext.LastingSpell.CastSpell) * AIStrikeCount;
            }

            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Creature);
            if (StrikeWeapon == null)
            {
                return 0;
            }

            return WeaponStrikeEstimate.GetAverageHitDamage(Creature, StrikeWeapon, 0) * Math.Max(1, SpellCastContext.AreaCount) / 2;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell CallingSpell = SpellCastContext.LastingSpell;
            OverworldEncounter Encounter = CallingSpell.SpellUser.Combat.CombatEncounter;
            CallingSpell.ImageShatterDifficulty = Rules.ShatterDifficulty;
            CallingSpell.ImagesFallAlone = Rules.Body != null && Rules.Body.Count > 1;
            bool IsUnderfoot = Rules.Body != null && Rules.Body.IsUnderfoot;
            // One that resisted sees nothing, so there is nothing to show.
            bool HasWitness = !Rules.SeenOnlyByAffected || CallingSpell.ListAffected.Count > 0;
            if (HasWitness)
            {
                foreach (Vector3 ImagePoint in GetPoints(CallingSpell, SpellCastContext))
                {
                    PlayerCharacter Image = Encounter.BringImage(CallingSpell, Rules.CreateEntry(CallingSpell), ImagePoint, Rules.CanAct(), IsUnderfoot);

                    if (Rules.Body != null)
                    {
                        Rules.Body.GiveCondition(Image);
                    }

                    // What has actions of its own acts as soon as it is there.
                    if (Rules.CanAct() && !Rules.CanStrike() && Fight.CanCommandMinion(Image))
                    {
                        Fight.CommandMinion(Image, ArrivalActions);
                    }

                    if (Rules.LikenessPath.Length == 0)
                    {
                        SpellImages.ShowEquipment(Image, CallingSpell.SpellUser);
                    }

                    if (Rules.SharesLife)
                    {
                        Image.ShareVitality(CallingSpell.SpellUser);
                    }

                    if (Rules.BodyCount > 1)
                    {
                        Image.Animation.Troop = new BodyTroop(Rules.BodyCount, Rules.BodySize, CharacterSize.GetSpaceRadiusUnits(Rules.Size));
                        Image.Animation.RefreshBodySize();
                    }
                }

                if (Rules.SeenOnlyByAffected)
                {
                    HideFromOthers(Fight, CallingSpell);
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        // In the frame of the spell user's chunk.
        private List<Vector3> GetPoints(ActiveSpell CallingSpell, LifeSimSpellCastContext SpellCastContext)
        {
            PlayerCharacter SpellUser = CallingSpell.SpellUser;
            if (Rules.Body != null && Rules.Body.Count > 1)
            {
                return GetCrowdPoints(CallingSpell, SpellCastContext, Rules.Body.GetCount(SpellCastContext.HeightenSteps));
            }

            List<Vector3> ListPoint = new List<Vector3>();
            if (Rules.Place == SpellImageRules.Places.BesideSpellUser)
            {
                ListPoint.Add(SpellUser.Position);
                return ListPoint;
            }

            if (Rules.Place == SpellImageRules.Places.BehindTarget)
            {
                Vector3 TargetPosition = CombatFrame.PositionSeenBy(SpellUser, SpellCastContext.Target);
                Vector3 Away = TargetPosition - SpellUser.Position;
                Away.Z = 0f;
                ListPoint.Add(TargetPosition + Vector3.Normalize(Away) * PracticeMath.ToUnits(BehindTargetFeet));
                return ListPoint;
            }

            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(SpellCastContext.Target);
            foreach (SpellDamageArea PlacedArea in CallingSpell.SourceCastableSpell.GetCastArea(ListTarget, SpellCastContext).GetPieces())
            {
                ListPoint.Add(ChunkOrigin.Rebase(PlacedArea.Origin, PlacedArea.Frame, CombatFrame.FrameOf(SpellUser)));
            }

            return ListPoint;
        }

        // Around the foes in the area of the spell, one after the other, or in the middle of it when there is none.
        private static List<Vector3> GetCrowdPoints(ActiveSpell CallingSpell, LifeSimSpellCastContext SpellCastContext, int Count)
        {
            PlayerCharacter SpellUser = CallingSpell.SpellUser;
            Skirmish Fight = SpellUser.Combat.CombatEncounter.Fight;
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(SpellCastContext.Target);
            SpellDamageArea CrowdArea = CallingSpell.SourceCastableSpell.GetCastArea(ListTarget, SpellCastContext).InFrame(CombatFrame.FrameOf(SpellUser));
            List<Vector3> ListFoePoint = new List<Vector3>();
            foreach (PlayerCharacter Foe in Fight.Bodies)
            {
                if (Foe.CurrentHP > 0 && Fight.Relations.IsHostile(SpellUser, Foe) && CrowdArea.Contains(Foe))
                {
                    ListFoePoint.Add(CombatFrame.PositionSeenBy(SpellUser, Foe));
                }
            }

            if (ListFoePoint.Count == 0)
            {
                Vector3 Middle = CrowdArea.Origin;
                if (CrowdArea.Shape == SpellDamageArea.Shapes.Cone || CrowdArea.Shape == SpellDamageArea.Shapes.Line)
                {
                    Middle += CrowdArea.Direction * (CrowdArea.Size * .5f);
                }

                ListFoePoint.Add(Middle);
            }

            List<Vector3> ListPoint = new List<Vector3>();
            for (int I = 0; I < Count; I++)
            {
                ListPoint.Add(ListFoePoint[I % ListFoePoint.Count]);
            }

            return ListPoint;
        }

        // The others see nothing there from the start.
        private static void HideFromOthers(Skirmish Fight, ActiveSpell CallingSpell)
        {
            if (CallingSpell.Disbelief == null)
            {
                return;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != CallingSpell.SpellUser && !CallingSpell.ListAffected.Contains(Combatant))
                {
                    CallingSpell.Disbelief.NoteDisbeliever(Combatant);
                }
            }
        }
    }
}
