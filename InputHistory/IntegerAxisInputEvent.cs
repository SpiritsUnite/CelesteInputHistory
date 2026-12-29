using Celeste;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.InputHistory
{
    public class IntegerAxisInputEvent : InputEvent
    {
        public int X { get; }
        public int Y { get; }
        // The direction the game would dash in. This can differ from X and Y because of
        // dash-only/move-only binds, and because analog sticks are rounded differently.
        public int AimX { get; }
        public int AimY { get; }
        public bool MenuLeft { get; } = false;
        public bool MenuRight { get; } = false;
        public bool MenuUp { get; } = false;
        public bool MenuDown { get; } = false;
        private readonly bool _dashHeld;
        private Vector2 DisplayDirection => _dashHeld ? new Vector2(AimX, AimY) : new Vector2(X, Y);

        public IntegerAxisInputEvent(VirtualIntegerAxis axisX, VirtualIntegerAxis axisY)
        {
            X = (int)axisX;
            Y = (int)axisY;
            // GetAimVector falls back to a default direction if nothing is held.
            if (Input.Aim.Value != Vector2.Zero)
            {
                // EightWayNormal only matters for the 360 dashing assist.
                var aim = Input.GetAimVector().EightWayNormal();
                AimX = Math.Sign(aim.X);
                AimY = Math.Sign(aim.Y);
            }
            _dashHeld = Input.Dash.Check || Input.CrouchDash.Check;
            if (Engine.Scene is Level level)
            {
                // The frame you hit a button to close the pause menu, level.Pause becomes false,
                // so check wasPaused instead, as that stays true for one extra frame.
                if (level.Paused || DynamicData.For(level).Get<bool>("wasPaused"))
                {
                    MenuLeft = Input.MenuLeft;
                    MenuRight = Input.MenuRight;
                    MenuUp = Input.MenuUp;
                    MenuDown = Input.MenuDown;
                }
            }
        }

        public float Render(float x, float y, float fontSize)
        {
            var icon = Input.GuiDirection(DisplayDirection);
            icon?.Draw(new Vector2(x, y), Vector2.Zero, InputHistoryModule.GetColor(), fontSize / icon.Height);
            var rightDir = Input.GuiDirection(new Vector2(1, 0));
            return x + rightDir.Width * fontSize / rightDir.Height;
        }

        public bool Extends(InputEvent orig, bool tas)
        {
            if (orig is IntegerAxisInputEvent axisEvent)
            {
                if (!tas) return DisplayDirection == axisEvent.DisplayDirection;
                return X == axisEvent.X && Y == axisEvent.Y &&
                    AimX == axisEvent.AimX && AimY == axisEvent.AimY &&
                    MenuLeft == axisEvent.MenuLeft &&
                    MenuRight == axisEvent.MenuRight &&
                    MenuUp == axisEvent.MenuUp &&
                    MenuDown == axisEvent.MenuDown;
            }
            return false;
        }

        public string ToTasString()
        {
            var ret = "";
            ret += DirectionToTas("L", X == -1, AimX == -1, MenuLeft);
            ret += DirectionToTas("R", X == 1, AimX == 1, MenuRight);
            ret += DirectionToTas("U", Y == -1, AimY == -1, MenuUp);
            ret += DirectionToTas("D", Y == 1, AimY == 1, MenuDown);
            return ret.Trim(',');
        }

        private static string DirectionToTas(string direction, bool move, bool aim, bool menu)
        {
            if (menu || (move && aim)) return direction + ",";
            if (move) return "M" + direction + ",";
            if (aim) return "A" + direction + ",";
            return "";
        }

        public bool hasInput()
        {
            return X != 0 || Y != 0;
        }
    }
}
