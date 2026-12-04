namespace Game.UIFramework
{
    public enum WindowType
    {
        Normal = 0,
        Popup = 1,
        Modal = 2,
        GlobalPopup = 3,
        Toast = 4,
        Joystick = 5,
        Passive = 6,
    }

    public static class WindowTypeExtension
    {
        public static bool IsPassive(this WindowType windowType)
        {
            return windowType == WindowType.Passive
                || windowType == WindowType.Joystick;
        }
    }
}
