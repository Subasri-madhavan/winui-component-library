using DevEnvironment1;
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
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace DevEnvironment1.DeveloperScripts
{
    public sealed partial class SmartAlert : UserControl
    {
        public SmartAlert()
        {
            this.InitializeComponent();
        }

        public async void ShowAlert(string message, int duration = 2000)
        {
            AlertText.Text = message;
            ShowSmartAlert();
            await AutoDismissAlert(duration);
        }

        private void ShowSmartAlert()
        {
            Overlay.Visibility = Visibility.Visible;
            Smartalert.Visibility = Visibility.Visible;

            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = new Duration(TimeSpan.FromMilliseconds(300))
            };

            var fadeInStoryboard = new Storyboard();
            fadeInStoryboard.Children.Add(fadeIn);
            Storyboard.SetTarget(fadeIn, Smartalert);
            Storyboard.SetTargetProperty(fadeIn, "Opacity");
            fadeInStoryboard.Begin();
        }

        private async Task AutoDismissAlert(int duration)
        {
            await Task.Delay(duration);

            var fadeOut = new DoubleAnimation
            {
                From = 1,
                To = 0,
                Duration = new Duration(TimeSpan.FromMilliseconds(300))
            };

            var fadeOutStoryboard = new Storyboard();
            fadeOutStoryboard.Children.Add(fadeOut);
            Storyboard.SetTarget(fadeOut, Smartalert);
            Storyboard.SetTargetProperty(fadeOut, "Opacity");

            fadeOutStoryboard.Completed += (s, e) =>
            {
                Smartalert.Visibility = Visibility.Collapsed;
                Overlay.Visibility = Visibility.Collapsed;
            };

            fadeOutStoryboard.Begin();
        }
    }
}








