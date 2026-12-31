using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Threading;
using ControlzEx.Behaviors;
using ControlzEx.Native;
using Gsof.Xaml.BlankWindow;
using Gsof.Xaml.BlankWindow.Behaviours;
using Gsof.Xaml.BlankWindow.Native;
using Microsoft.Xaml.Behaviors;

internal static class Program
{
    private sealed class PlacementSettings : IWindowPlacementSettings
    {
        public WINDOWPLACEMENT? Placement { get; set; }
        public int LoadCount { get; private set; }
        public int SaveCount { get; private set; }
        public void Reload() => LoadCount++;
        public void Save() => SaveCount++;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    private static HT HitTest(Window window, int x, int y)
    {
        const int WmNcHitTest = 0x84;
        var p = window.PointToScreen(new Point(x, y));
        var pos = ((int)p.X & 0xffff) | ((int)p.Y << 16);
        return (HT)SendMessage(new WindowInteropHelper(window).Handle, WmNcHitTest, IntPtr.Zero, new IntPtr(pos)).ToInt32();
    }

    private static void CheckWindowButtons(Window window, WindowChromeBehavior chrome, bool minimize, bool maximize)
    {
        const int GwlStyle = -16, WsMinimizeBox = 0x20000, WsMaximizeBox = 0x10000;
        var style = GetWindowLong(new WindowInteropHelper(window).Handle, GwlStyle);
        var expected = (minimize ? WsMinimizeBox : 0) | (maximize ? WsMaximizeBox : 0);
        if (chrome.EnableMinimize != minimize || chrome.EnableMaxRestore != maximize ||
            (style & (WsMinimizeBox | WsMaximizeBox)) != expected)
            throw new Exception($"Incorrect window buttons for {window.ResizeMode}, style 0x{style:X}.");
    }

    private static void CheckTitleBarButtons(BlankWindow window)
    {
        window.Template = (ControlTemplate)XamlReader.Parse(@"
            <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                xmlns:local='clr-namespace:Gsof.Xaml.BlankWindow;assembly=Gsof.Xaml.BlankWindow'
                TargetType='{x:Type local:BlankWindow}'>
                <Grid Height='44' VerticalAlignment='Top'>
                    <Border x:Name='PART_TitleBar' Background='Transparent' local:BlankWindow.Draggable='True'>
                        <Button HorizontalAlignment='Left' Width='120' Content='Title' />
                    </Border>
                    <ContentControl x:Name='PART_WindowButtonCommands' HorizontalAlignment='Right'
                                    HorizontalContentAlignment='Stretch' VerticalContentAlignment='Stretch' Width='120'>
                        <Button Content='Command' />
                    </ContentControl>
                </Grid>
            </ControlTemplate>");
        window.UpdateLayout();
        if (HitTest(window, 80, 2) != HT.CLIENT || HitTest(window, 320, 2) != HT.CLIENT)
            throw new Exception("The resize border swallowed a title bar button.");
        if (HitTest(window, 200, 2) != HT.TOP)
            throw new Exception("The empty top edge must still resize the window.");
    }

    private static void CheckCornerPreference()
    {
        var window = (BlankWindow)XamlReader.Parse(@"
            <gsof:BlankWindow xmlns:gsof='http://gsof.top' CornerPreference='DoNotRound'
                              Left='-16000' Top='-16000' ShowActivated='False' ShowInTaskbar='False' />");
        try
        {
            window.Show();
            var chrome = Interaction.GetBehaviors(window).OfType<WindowChromeBehavior>().Single();
            if (chrome.CornerPreference != WindowCornerPreference.DoNotRound)
                throw new Exception("The XAML corner preference did not reach the window chrome.");
            window.CornerPreference = WindowCornerPreference.RoundSmall;
            if (chrome.CornerPreference != WindowCornerPreference.RoundSmall)
                throw new Exception("The window chrome ignored a corner preference change.");
            window.ClearValue(BlankWindow.CornerPreferenceProperty);
            if (chrome.CornerPreference != WindowCornerPreference.Default)
                throw new Exception("Clearing the corner preference did not restore the system default.");
        }
        finally
        {
            window.Close();
        }
    }

    private static void CheckDeferredPlacement()
    {
        var settings = new PlacementSettings();
        var hidden = new BlankWindow { WindowPlacementSettings = settings };
        Interaction.GetBehaviors(hidden).Add(new WindowsSettingBehaviour());
        new WindowInteropHelper(hidden).EnsureHandle();
        hidden.Close();
        if (settings.LoadCount != 0 || settings.SaveCount != 0)
            throw new Exception("A window closed before Show accessed placement settings.");

        var window = new BlankWindow
        {
            WindowPlacementSettings = settings,
            Left = -16000, Top = -16000, ShowActivated = false, ShowInTaskbar = false
        };
        try
        {
            new WindowInteropHelper(window).EnsureHandle();
            Interaction.GetBehaviors(window).Add(new WindowsSettingBehaviour());
            if (settings.LoadCount != 0) throw new Exception("Placement loaded before Show.");
            window.Show();
            if (settings.LoadCount != 1) throw new Exception("Placement did not load on first Show.");
            window.Hide();
            window.Show();
            if (settings.LoadCount != 1) throw new Exception("Placement reloaded after Hide.");
        }
        finally
        {
            window.Close();
        }
        if (!settings.Placement.HasValue) throw new Exception("Deferred placement was not saved on close.");
    }

    [STAThread]
    private static void Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var settings = new PlacementSettings();
        var window = new BlankWindow
        {
            WindowPlacementSettings = settings,
            ResizeMode = ResizeMode.NoResize,
            Width = 400, Height = 260, Left = -16000, Top = -16000,
            ShowActivated = false, ShowInTaskbar = false, TitleBarHeight = 44
        };
        try
        {
            CheckDeferredPlacement();
            CheckCornerPreference();
            window.Show();
            window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            var chrome = Interaction.GetBehaviors(window).OfType<WindowChromeBehavior>().Single();
            if (chrome.GlassFrameThickness != new Thickness(1) || chrome.KeepBorderOnMaximize)
                throw new Exception("Unexpected DWM frame or maximized border settings.");
            Interaction.GetBehaviors(window).Add(new WindowsSettingBehaviour());
            if (settings.LoadCount != 1) throw new Exception("Placement did not load after chrome attached.");
            var title = (Border)window.Template.FindName("PART_TitleBar", window);
            if (window.WindowStyle != WindowStyle.None || window.OwnedWindows.Count != 0 ||
                title.ActualHeight != 44 || !BlankWindow.GetDraggable(title))
                throw new Exception("Expected a borderless window with a draggable title and no glow windows.");

            window.IgnoreTaskbarOnMaximize = true;
            if (!chrome.IgnoreTaskbarOnMaximize) throw new Exception("Taskbar binding was lost.");
            window.IgnoreTaskbarOnMaximize = false;
            if (chrome.IgnoreTaskbarOnMaximize) throw new Exception("Taskbar binding did not reset.");
            CheckWindowButtons(window, chrome, minimize: false, maximize: false);
            window.ResizeMode = ResizeMode.CanMinimize;
            CheckWindowButtons(window, chrome, minimize: true, maximize: false);
            window.ResizeMode = ResizeMode.CanResizeWithGrip;
            CheckWindowButtons(window, chrome, minimize: true, maximize: true);
            window.ResizeMode = ResizeMode.CanResize;
            CheckWindowButtons(window, chrome, minimize: true, maximize: true);
            if (HitTest(window, 1, 120) != HT.LEFT) throw new Exception("Missing left resize border.");
            if (HitTest(window, 80, 2) != HT.TOP) throw new Exception("Missing top resize border.");
            if (HitTest(window, 80, 22) != HT.CAPTION) throw new Exception("Missing native caption.");
            var panel = new Grid();
            BlankWindow.SetDraggable(panel, true);
            panel.Children.Add(new Button { Content = "Test" });
            window.Content = panel;
            window.UpdateLayout();
            if (HitTest(window, 80, 22) != HT.CLIENT) throw new Exception("Caption swallowed a child control.");
            CheckTitleBarButtons(window);
        }
        finally
        {
            window.Close();
            app.Shutdown();
        }
        if (!settings.Placement.HasValue) throw new Exception("Placement was not saved on close.");
    }
}
