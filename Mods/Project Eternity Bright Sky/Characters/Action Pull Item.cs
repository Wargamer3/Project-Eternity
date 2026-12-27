using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CPullItem: one thing the dungeon drops for the player to pick up (a coin, a weapon's experience orb, an item...), its state, its flight
    /// and the part of the keyetc picture it shows. ActionPullItems moves it.
    /// </summary>
    public class ActionPullItem
    {
        public enum Kinds { Money, WeaponExp, GateKey, MoneyLarge, Item, Item2, Badge, Stolen }

        public enum States { Free, Fall, Float, Land, Collect, Fade, Got }

        public Kinds Kind;
        public States State;
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 DrawPosition;
        public float Angle;
        public bool CanGet;
        public int FallTime;
        public int WaitTime;
        public int GetDelay;
        public float Alpha;
        public bool IsGlowing;
        public float BobHeight;
        public int WireIndex;
        public int TextureU;
        public int TextureV;
        public int TextureWidth;
        public int TextureHeight;
        public float Width;
        public float Height;
        public float GetRange;
        public int AnimationFrame;
        public float PullSpeed;
        public float PullAcceleration;

        /// <summary>
        /// exp, exp_param and item_no: a weapon orb's experience, the character whose hit it was and the kind of that hit (DAMAGE_SOURCE); the
        /// money of a coin; the item number of an item.
        /// </summary>
        public float Exp;
        public int ExpOwner;
        public int ItemNumber;

        /// <summary>
        /// Whose it is, of the players on the floor.
        /// </summary>
        public ActionCharacter Taker;

        public ActionPullItem()
        {
            Kind = Kinds.Money;
            State = States.Free;
            Position = Vector3.Zero;
            Velocity = Vector3.Zero;
            DrawPosition = Vector3.Zero;
            Angle = 0f;
            CanGet = false;
            FallTime = 0;
            WaitTime = 0;
            GetDelay = 0;
            Alpha = 128f;
            IsGlowing = false;
            BobHeight = 0f;
            WireIndex = -1;
            TextureU = 0;
            TextureV = 0;
            TextureWidth = 32;
            TextureHeight = 32;
            Width = 0f;
            Height = 0f;
            GetRange = 0f;
            AnimationFrame = 0;
            PullSpeed = 0f;
            PullAcceleration = 0f;
            Exp = 0f;
            ExpOwner = -1;
            ItemNumber = -1;
            Taker = null;
        }

        /// <summary>
        /// CPullItem::SetItem without the wire: where it starts, its flight and how each kind looks, flies and is picked up.
        /// </summary>
        public void Set(Vector3 Start, Vector3 StartVelocity, Kinds NewKind, int RandomFrame)
        {
            Position = Start;
            Velocity = StartVelocity;
            DrawPosition = Start;
            Kind = NewKind;
            Angle = 0f;
            CanGet = false;
            FallTime = 300;
            ExpOwner = -1;
            ItemNumber = -1;
            Taker = null;
            Exp = 0f;
            Alpha = 128f;
            IsGlowing = false;
            BobHeight = 15f;
            WireIndex = -1;

            switch (NewKind)
            {
                case Kinds.GateKey:
                    SetFloating(0, 0, 32, 32);
                    break;

                case Kinds.Stolen:
                    SetFloating(0x61, 0x21, 30, 30);
                    break;

                case Kinds.MoneyLarge:
                    SetLook(States.Fall, 32, 0, 32, 32, 7f, 8f, 4.5f);
                    AnimationFrame = 0;
                    GetDelay = 40;
                    WaitTime = 240;
                    break;

                case Kinds.Money:
                    SetLook(States.Fall, 0, 32, 16, 16, 3f, 4f, 4.5f);
                    AnimationFrame = RandomFrame;
                    GetDelay = 40;
                    WaitTime = 180;
                    break;

                case Kinds.WeaponExp:
                    SetLook(States.Fall, 1, 0x31, 14, 14, 3f, 3f, 4.5f);
                    GetDelay = 30;
                    WaitTime = 180;
                    PullSpeed = 1.8f;
                    PullAcceleration = 0.1f;
                    IsGlowing = true;
                    break;

                case Kinds.Item:
                    SetItemLook(0, 8f, 4.5f);
                    break;

                case Kinds.Item2:
                    SetItemLook(32, 7f, 4.5f);
                    break;

                case Kinds.Badge:
                    SetItemLook(0, 8f, 1.5f);
                    break;
            }
        }

        /// <summary>
        /// The gate key and a stolen item float where they are, glowing, until they fly to the player.
        /// </summary>
        private void SetFloating(int U, int V, int TextureSizeX, int TextureSizeY)
        {
            SetLook(States.Float, U, V, TextureSizeX, TextureSizeY, 7f, 8f, 0.8f);
            AnimationFrame = 0;
            GetDelay = 30;
            PullSpeed = 1.8f;
            PullAcceleration = 0.1f;
            BobHeight = 4f;
            IsGlowing = true;
        }

        /// <summary>
        /// An item's bag (the second one is at 64, 32), bobbing high.
        /// </summary>
        private void SetItemLook(int V, float SpriteHeight, float Range)
        {
            SetLook(States.Fall, 64, V, 31, 31, 7f, SpriteHeight, Range);
            AnimationFrame = 0;
            GetDelay = 10;
            WaitTime = 300;
            BobHeight = 25f;
        }

        private void SetLook(States NewState, int U, int V, int TextureSizeX, int TextureSizeY, float SpriteWidth, float SpriteHeight, float Range)
        {
            State = NewState;
            TextureU = U;
            TextureV = V;
            TextureWidth = TextureSizeX;
            TextureHeight = TextureSizeY;
            Width = SpriteWidth;
            Height = SpriteHeight;
            GetRange = Range;
        }
    }
}
