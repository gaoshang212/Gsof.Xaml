namespace Gsof.Xaml.BlankWindow.Native
{
    internal static class Constants
    {
        public enum ShowWindowCommands
        {
            SW_HIDE = 0,
            SW_SHOWNORMAL = 1,
            SW_SHOWMINIMIZED = 2
        }

        public const int WM_NCLBUTTONDOWN = 0x00A1;
        public const int HT_CAPTION = 2;
    }
}
