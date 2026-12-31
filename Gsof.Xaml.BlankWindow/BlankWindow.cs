using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using ControlzEx.Behaviors;
using Gsof.Xaml.BlankWindow.Native;
using Gsof.Xaml.Extensions;
using WindowChrome = ControlzEx.WindowChrome;

namespace Gsof.Xaml.BlankWindow
{
    [TemplatePart(Name = PART_TITLEBAR, Type = typeof(UIElement))]
    public class BlankWindow : Window
    {
        private const string PART_TITLEBAR = "PART_TitleBar";

        public double TitleBarHeight
        {
            get { return (double)GetValue(TitleBarHeightProperty); }
            set { SetValue(TitleBarHeightProperty, value); }
        }

        public static readonly DependencyProperty TitleBarHeightProperty =
            DependencyProperty.Register("TitleBarHeight", typeof(double), typeof(BlankWindow), new PropertyMetadata(30d));

        public bool IgnoreTaskbarOnMaximize
        {
            get { return (bool)GetValue(IgnoreTaskbarOnMaximizeProperty); }
            set { SetValue(IgnoreTaskbarOnMaximizeProperty, value); }
        }

        public static readonly DependencyProperty IgnoreTaskbarOnMaximizeProperty =
            DependencyProperty.Register("IgnoreTaskbarOnMaximize", typeof(bool), typeof(BlankWindow), new PropertyMetadata(false));

        public WindowCornerPreference CornerPreference
        {
            get => (WindowCornerPreference)GetValue(CornerPreferenceProperty);
            set => SetValue(CornerPreferenceProperty, value);
        }

        public static readonly DependencyProperty CornerPreferenceProperty =
            DependencyProperty.Register(nameof(CornerPreference), typeof(WindowCornerPreference), typeof(BlankWindow),
                new PropertyMetadata(WindowCornerPreference.Default));

        public Brush GlowBrush
        {
            get { return (Brush)GetValue(GlowBrushProperty); }
            set { SetValue(GlowBrushProperty, value); }
        }

        public static readonly DependencyProperty GlowBrushProperty = DependencyProperty.Register("GlowBrush", typeof(Brush), typeof(BlankWindow), new PropertyMetadata(null));

        public Brush NonActiveGlowBrush
        {
            get { return (Brush)GetValue(NonActiveGlowBrushProperty); }
            set { SetValue(NonActiveGlowBrushProperty, value); }
        }

        public static readonly DependencyProperty NonActiveGlowBrushProperty = DependencyProperty.Register("NonActiveGlowBrush", typeof(Brush), typeof(BlankWindow), new PropertyMetadata(new SolidColorBrush(Color.FromRgb(153, 153, 153)))); // #999999

        public bool HasMaximized
        {
            get { return (bool)GetValue(HasMaximizedProperty); }
            set { SetValue(HasMaximizedProperty, value); }
        }

        // Using a DependencyProperty as the backing store for HasMaximized.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty HasMaximizedProperty =
            DependencyProperty.Register("HasMaximized", typeof(bool), typeof(BlankWindow), new PropertyMetadata(false));

        static BlankWindow()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(BlankWindow), new FrameworkPropertyMetadata(typeof(BlankWindow)));
        }

        public BlankWindow()
        {
            AddHandler(MouseDownEvent, new MouseButtonEventHandler(TitleBarMouseDown), true);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            foreach (var name in new[] { "PART_Icon", "PART_LeftWindowCommands", "PART_RightWindowCommands", "PART_WindowButtonCommands" })
            {
                GetTemplateChild(name)?.SetCurrentValue(WindowChrome.IsHitTestVisibleInChromeProperty, true);
            }

            // Native captions bypass WPF mouse events. Keep custom templates and overrides interactive.
            var titleBar = GetTemplateChild(PART_TITLEBAR);
            if (titleBar is Border { Child: null } bar && GetDraggable(bar)
                && new MouseButtonEventHandler(TitleBarMouseDown).Method.DeclaringType == typeof(BlankWindow))
            {
                NonClientControlProperties.SetHitTestResult(bar, ControlzEx.Native.HT.CAPTION);
            }
            else if (titleBar is Control or ContentPresenter)
            {
                titleBar.SetCurrentValue(WindowChrome.IsHitTestVisibleInChromeProperty, true);
            }
            else if (titleBar is UIElement)
            {
                // Keep the empty edge resizable between controls.
                foreach (var control in titleBar.ChildrenOfType<Control>())
                {
                    control.SetCurrentValue(WindowChrome.IsHitTestVisibleInChromeProperty, true);
                }
            }
        }

        protected virtual void TitleBarMouseDown(object sender, MouseButtonEventArgs e)
        {
            // Only the marked surface is draggable, not every button or input inside it.
            if (e.ChangedButton != MouseButton.Left ||
                !(GetDraggable((DependencyObject)e.Source) || GetDraggable((DependencyObject)e.OriginalSource)))
            {
                return;
            }

            if (e.ClickCount == 2 && (ResizeMode == ResizeMode.CanResize || ResizeMode == ResizeMode.CanResizeWithGrip))
            {
                if (WindowState == WindowState.Maximized)
                    SystemCommands.RestoreWindow(this);
                else
                    SystemCommands.MaximizeWindow(this);
                return;
            }

            // Window.DragMove does not restore a maximized window when dragging starts.
            var point = PointToScreen(e.GetPosition(this));
            var position = ((int)point.X & 0xffff) | ((int)point.Y << 16);
            UnsafeNativeMethods.ReleaseCapture();
            UnsafeNativeMethods.SendMessage(new WindowInteropHelper(this).Handle, Constants.WM_NCLBUTTONDOWN,
                new IntPtr(Constants.HT_CAPTION), new IntPtr(position));
        }

        /// <summary>
        /// Gets the window placement settings (can be overwritten).
        /// </summary>
        public virtual IWindowPlacementSettings GetWindowPlacementSettings()
        {
            return WindowPlacementSettings ?? new WindowApplicationSettings(this);
        }

        public IWindowPlacementSettings? WindowPlacementSettings { get; set; }

        public static bool GetDraggable(DependencyObject obj)
        {
            return (bool)obj.GetValue(DraggableProperty);
        }

        public static void SetDraggable(DependencyObject obj, bool value)
        {
            obj.SetValue(DraggableProperty, value);
        }

        // Using a DependencyProperty as the backing store for Draggable.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty DraggableProperty =
            DependencyProperty.RegisterAttached("Draggable", typeof(bool), typeof(BlankWindow), new PropertyMetadata(false));
    }
}
