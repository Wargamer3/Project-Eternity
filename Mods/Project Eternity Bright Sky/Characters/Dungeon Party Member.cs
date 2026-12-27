using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the party's characters (CUserStatus keeps HP, water, ailments, weapon and defense per character): its file, its model, the
    /// weapons the game gives it, its own shots, its face on the Allies page, and the body the player controls while it is the current
    /// character.
    /// </summary>
    public class DungeonPartyMember
    {
        public readonly PlayerCharacter Character;

        /// <summary>
        /// The name the player gave the character, its own until then.
        /// </summary>
        public string Name;
        public readonly CharacterModel Model;
        public readonly Weapon StartingWeapon;
        public readonly Weapon BrokenWeapon;

        /// <summary>
        /// CharaMainEffect: the character's own shots, with their models.
        /// </summary>
        public readonly List<DungeonShotEffect> ListShotEffect;

        /// <summary>
        /// CharaHand: the arm the character acts by in the eye camera, or null without one.
        /// </summary>
        public CharacterModel HandModel;

        /// <summary>
        /// The shadow model (shadow_frame), posed as the body, and its triangles for the shadow volume, or null without a shadow.
        /// </summary>
        public CharacterModel ShadowModel;
        public ShadowMesh ShadowMesh;
        public Texture2D FaceSheet;
        public DungeonPlayer Player;

        /// <summary>
        /// MenuCharaKage: the character's outline behind the weapon it holds on the weapon page, or null without one.
        /// </summary>
        public Texture2D ShadowSheet;

        /// <summary>
        /// The weapons the character carries, given by the screen.
        /// </summary>
        public WeaponStock Stock;

        /// <summary>
        /// The other player controls it.
        /// </summary>
        public bool IsTaken;

        public DungeonPartyMember(PlayerCharacter Character, CharacterModel Model, Weapon StartingWeapon, Weapon BrokenWeapon)
        {
            this.Character = Character;
            Name = Character.Name;
            this.Model = Model;
            this.StartingWeapon = StartingWeapon;
            this.BrokenWeapon = BrokenWeapon;
            ListShotEffect = new List<DungeonShotEffect>();
            HandModel = null;
            ShadowModel = null;
            ShadowMesh = null;
            FaceSheet = null;
            Player = null;
            ShadowSheet = null;
            Stock = null;
            IsTaken = false;
        }

        /// <summary>
        /// A member with no HP left cannot be chosen (hp &lt;= 0 on the Allies page).
        /// </summary>
        public bool IsAlive
        {
            get
            {
                return Player != null && Player.HP > 0;
            }
        }

        public bool CanBeChosen
        {
            get
            {
                return IsAlive && !IsTaken;
            }
        }
    }
}
