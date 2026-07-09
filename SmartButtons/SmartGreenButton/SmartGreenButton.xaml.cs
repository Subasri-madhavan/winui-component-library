using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows.Input;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI;

namespace DevEnvironment1.DeveloperScripts
{
    public sealed partial class SmartGreenButton : UserControl
    {
        private Storyboard _shineStoryboard;
        private Storyboard _glowStoryboard;
        private Storyboard _shineOpacityStoryboard;
        private bool _isPointerInside;

        public SmartGreenButton()
        {
            this.InitializeComponent();
            CreateShineAnimation();
            CreateGlowAnimation();
            CreateShineOpacityAnimation();
            UpdateContentGradient();
        }

        private void UpdateContentGradient()
        {
            // Enhanced gold gradient for better visibility on dark green background
            var goldGradient = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0)
            };

            // Bright gold gradient for maximum visibility
            goldGradient.GradientStops.Add(new GradientStop
            {
                Color = Color.FromArgb(255, 255, 215, 0), // Bright gold
                Offset = 1
            });

            goldGradient.GradientStops.Add(new GradientStop
            {
                Color = Color.FromArgb(255, 255, 240, 180), // Very bright gold
                Offset = 1
            });

            goldGradient.GradientStops.Add(new GradientStop
            {
                Color = Color.FromArgb(255, 255, 215, 0), // Bright gold
                Offset = 1
            });

            ButtonContent.Foreground = goldGradient;
        }

        #region Dependency Properties

        public static readonly DependencyProperty WidthProperty =
            DependencyProperty.Register("Width", typeof(double), typeof(SmartGreenButton),
                new PropertyMetadata(200.0, OnSizePropertyChanged));

        public new double Width
        {
            get { return (double)GetValue(WidthProperty); }
            set { SetValue(WidthProperty, value); }
        }

        public static readonly DependencyProperty HeightProperty =
            DependencyProperty.Register("Height", typeof(double), typeof(SmartGreenButton),
                new PropertyMetadata(60.0, OnSizePropertyChanged));

        public new double Height
        {
            get { return (double)GetValue(HeightProperty); }
            set { SetValue(HeightProperty, value); }
        }

        public static readonly DependencyProperty ContentProperty =
            DependencyProperty.Register("Content", typeof(object), typeof(SmartGreenButton),
                new PropertyMetadata("SMART BUTTON", OnContentPropertyChanged));

        public new object Content
        {
            get { return GetValue(ContentProperty); }
            set { SetValue(ContentProperty, value); }
        }

        public static readonly DependencyProperty CommandProperty =
            DependencyProperty.Register("Command", typeof(ICommand), typeof(SmartGreenButton),
                new PropertyMetadata(null));

        public ICommand Command
        {
            get { return (ICommand)GetValue(CommandProperty); }
            set { SetValue(CommandProperty, value); }
        }

        public static readonly DependencyProperty CommandParameterProperty =
            DependencyProperty.Register("CommandParameter", typeof(object), typeof(SmartGreenButton),
                new PropertyMetadata(null));

        public object CommandParameter
        {
            get { return GetValue(CommandParameterProperty); }
            set { SetValue(CommandParameterProperty, value); }
        }

        public event RoutedEventHandler Click;

        #endregion

        private static void OnContentPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as SmartGreenButton;
            control?.UpdateContentGradient();
        }

        private static void OnSizePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as SmartGreenButton;
            control?.UpdateLayout();
        }

        private void CreateShineAnimation()
        {
            _shineStoryboard = new Storyboard
            {
                // Continuous shine animation while pointer is inside
                RepeatBehavior = RepeatBehavior.Forever
            };

            DoubleAnimation CreateAnim(GradientStop stop, double from, double to, int ms)
            {
                var anim = new DoubleAnimation
                {
                    From = from,
                    To = to,
                    Duration = TimeSpan.FromMilliseconds(ms),
                    EnableDependentAnimation = true,
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
                };

                Storyboard.SetTarget(anim, stop);
                Storyboard.SetTargetProperty(anim, "Offset");
                return anim;
            }

            // Same animation as black button - moving shine across entire button
            _shineStoryboard.Children.Add(CreateAnim(GS1, -1.0, 2.5, 1600));
            _shineStoryboard.Children.Add(CreateAnim(GS2, -0.6, 2.8, 1600));
            _shineStoryboard.Children.Add(CreateAnim(GS3, -0.2, 3.0, 1600));
            _shineStoryboard.Children.Add(CreateAnim(GS4, 0.2, 3.2, 1600));
            _shineStoryboard.Children.Add(CreateAnim(GS5, 0.6, 3.5, 1600));
        }

        private void CreateShineOpacityAnimation()
        {
            _shineOpacityStoryboard = new Storyboard();

            // Animate shine layer opacity from 0.4 (default) to 1.0 (full brightness) on hover
            var opacityAnim = new DoubleAnimation
            {
                From = 0.8, // Default opacity (dim)
                To = 1.0,   // Full brightness on hover
                Duration = TimeSpan.FromMilliseconds(300),
                EnableDependentAnimation = true
            };

            Storyboard.SetTarget(opacityAnim, ShineLayer);
            Storyboard.SetTargetProperty(opacityAnim, "Opacity");

            _shineOpacityStoryboard.Children.Add(opacityAnim);
        }

        private void CreateGlowAnimation()
        {
            _glowStoryboard = new Storyboard();

            // Glow animation for background
            var glowAnim = new DoubleAnimation
            {
                From = 0,
                To = 1.0,
                Duration = TimeSpan.FromMilliseconds(180),
                AutoReverse = true,
                EnableDependentAnimation = true
            };

            Storyboard.SetTarget(glowAnim, BackgroundGlow);
            Storyboard.SetTargetProperty(glowAnim, "Opacity");

            // Border brightness pulse - same as black button
            var borderPulse = new DoubleAnimation
            {
                From = 0.9,
                To = 1.4,
                Duration = TimeSpan.FromMilliseconds(220),
                AutoReverse = true,
                EnableDependentAnimation = true
            };

            // Animate the brush opacity property
            Storyboard.SetTarget(borderPulse, GoldBorderBrush);
            Storyboard.SetTargetProperty(borderPulse, "Opacity");

            _glowStoryboard.Children.Add(glowAnim);
            _glowStoryboard.Children.Add(borderPulse);
        }

        private void StartShine()
        {
            // Reset offsets to initial positions so every start looks consistent
            GS1.Offset = -1.0;
            GS2.Offset = -0.6;
            GS3.Offset = -0.2;
            GS4.Offset = 0.2;
            GS5.Offset = 0.6;

            // Start shine animation
            _shineStoryboard?.Stop();
            _shineStoryboard?.Begin();

            // Increase shine opacity to full brightness
            _shineOpacityStoryboard?.Begin();
        }

        private void StopShine()
        {
            // Stop shine animation
            _shineStoryboard?.Stop();

            // Reset to initial positions so you don't see a partially-shifted band
            GS1.Offset = -1.0;
            GS2.Offset = -0.6;
            GS3.Offset = -0.2;
            GS4.Offset = 0.2;
            GS5.Offset = 0.6;

            // Reset shine opacity back to default (0.4)
            ShineLayer.Opacity = 0.8;

            BackgroundGlow.Opacity = 0; // Ensure glow hidden
        }

        private void PointerEntered(object sender, PointerRoutedEventArgs e)
        {
            _isPointerInside = true;
            StartShine();
        }

        private void PointerExited(object sender, PointerRoutedEventArgs e)
        {
            _isPointerInside = false;
            StopShine();
        }

        private void PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            PressScale.ScaleX = 0.95;
            PressScale.ScaleY = 0.95;
            _glowStoryboard?.Begin(); // Short pulse on press
        }

        private void PointerReleased(object sender, PointerRoutedEventArgs e)
        {
            PressScale.ScaleX = 1;
            PressScale.ScaleY = 1;

            // Raise Click event
            Click?.Invoke(this, new RoutedEventArgs());

            // Execute command if available
            if (Command != null && Command.CanExecute(CommandParameter))
            {
                Command.Execute(CommandParameter);
            }
        }
    }
}