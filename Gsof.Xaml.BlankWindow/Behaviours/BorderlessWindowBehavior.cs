using System;
using System.Windows;
using System.Windows.Data;
using ControlzEx;
using ControlzEx.Behaviors;

namespace Gsof.Xaml.BlankWindow.Behaviours
{
    public class BorderlessWindowBehavior : WindowChromeBehavior
    {
        private PropertyChangeNotifier? resizeModeNotifier;
        private BindingExpressionBase? cornerPreferenceBinding;

        public static readonly DependencyProperty EnableDWMDropShadowProperty =
            DependencyProperty.Register(nameof(EnableDWMDropShadow), typeof(bool), typeof(BorderlessWindowBehavior),
                new PropertyMetadata(false, (d, e) =>
                    d.SetCurrentValue(GlassFrameThicknessProperty, new Thickness((bool)e.NewValue ? 1 : 0))));

        public bool EnableDWMDropShadow
        {
            get => (bool)GetValue(EnableDWMDropShadowProperty);
            set => SetValue(EnableDWMDropShadowProperty, value);
        }

        protected override void OnAttached()
        {
            AssociatedObject.SetCurrentValue(Window.WindowStyleProperty, WindowStyle.None);
            resizeModeNotifier = new PropertyChangeNotifier(AssociatedObject, Window.ResizeModeProperty);
            resizeModeNotifier.ValueChanged += OnResizeModeChanged;
            OnResizeModeChanged(AssociatedObject, EventArgs.Empty);

            if (AssociatedObject is BlankWindow window)
            {
                BindingOperations.SetBinding(this, IgnoreTaskbarOnMaximizeProperty,
                    new Binding(nameof(BlankWindow.IgnoreTaskbarOnMaximize)) { Source = window });
                if (ReadLocalValue(CornerPreferenceProperty) == DependencyProperty.UnsetValue)
                {
                    cornerPreferenceBinding = BindingOperations.SetBinding(this, CornerPreferenceProperty,
                        new Binding(nameof(BlankWindow.CornerPreference)) { Source = window });
                }
            }

            base.OnAttached();
        }

        private void OnResizeModeChanged(object? sender, EventArgs e)
        {
            var mode = AssociatedObject.ResizeMode;
            SetCurrentValue(EnableMinimizeProperty, mode != ResizeMode.NoResize);
            SetCurrentValue(EnableMaxRestoreProperty, mode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip);
        }

        protected override void OnDetaching()
        {
            if (resizeModeNotifier != null)
            {
                resizeModeNotifier.ValueChanged -= OnResizeModeChanged;
                resizeModeNotifier.Dispose();
                resizeModeNotifier = null;
            }

            if (AssociatedObject is BlankWindow)
            {
                BindingOperations.ClearBinding(this, IgnoreTaskbarOnMaximizeProperty);
                if (cornerPreferenceBinding != null && ReadLocalValue(CornerPreferenceProperty) == cornerPreferenceBinding)
                    BindingOperations.ClearBinding(this, CornerPreferenceProperty);
                cornerPreferenceBinding = null;
            }
            base.OnDetaching();
        }
    }
}
