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
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace SkyneT
{
    public sealed partial class SmartPromt : UserControl
    {
        public event Action<string> OnConfirm;
        public event Action<string> OnCancel;
        public SmartPromt()
        {
            this.InitializeComponent();
        }
        //public void Show(string title)
        //{
        //    PromptTitle.Text = title;
        //    InputTextBox.Text = string.Empty;

        //    Overlay.Visibility = Visibility.Visible;
        //    PromptCard.Visibility = Visibility.Visible;

        //    // Animation
        //    var fadeIn = new DoubleAnimation
        //    {
        //        From = 0,
        //        To = 1,
        //        Duration = TimeSpan.FromMilliseconds(300)
        //    };

        //    Storyboard.SetTarget(fadeIn, PromptCard);
        //    Storyboard.SetTargetProperty(fadeIn, "Opacity");

        //    var storyboard = new Storyboard();
        //    storyboard.Children.Add(fadeIn);
        //    storyboard.Begin();
        //}

        public void Show(string title, int duration = 3000)
        {
            PromptTitle.Text = title;
            InputTextBox.Text = string.Empty;

            Overlay.Visibility = Visibility.Visible;
            PromptCard.Visibility = Visibility.Visible;

            // Animation
            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(300)
            };

            Storyboard.SetTarget(fadeIn, PromptCard);
            Storyboard.SetTargetProperty(fadeIn, "Opacity");

            var storyboard = new Storyboard();
            storyboard.Children.Add(fadeIn);
            storyboard.Begin();

            // Auto-dismiss only if no input after duration
            _ = AutoDismiss(duration);
        }

        private async Task AutoDismiss(int duration)
        {
            await Task.Delay(duration);

            // Check if user started typing
            if (string.IsNullOrWhiteSpace(InputTextBox.Text))
            {
                Hide();
            }
        }




        public void Hide()
        {
            var fadeOut = new DoubleAnimation
            {
                From = 1,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(300)
            };

            Storyboard.SetTarget(fadeOut, PromptCard);
            Storyboard.SetTargetProperty(fadeOut, "Opacity");

            var storyboard = new Storyboard();
            storyboard.Children.Add(fadeOut);
            storyboard.Completed += (s, e) =>
            {
                PromptCard.Visibility = Visibility.Collapsed;
                Overlay.Visibility = Visibility.Collapsed;
            };
            storyboard.Begin();
        }

        private void OkButton_click(object sender, RoutedEventArgs e)
        {
            OnConfirm?.Invoke(InputTextBox.Text);
            Hide();
        }

        private void CancelButton_click(object sender, RoutedEventArgs e)
        {
            OnCancel?.Invoke(InputTextBox.Text);
            Hide();
        }
    }
}
