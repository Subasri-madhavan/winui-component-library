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

namespace SkyneT;

public sealed partial class SmartConfirm : UserControl
{
    private Action _okAction;
    private Action _cancelAction;
    private Action<string> _showToastHandler;
    public SmartConfirm()
    {
        this.InitializeComponent();
    }
    public void Initialize(Action<string> showToastHandler)
    {
        _showToastHandler = showToastHandler;
    }


    public void ShowConfirm(string message, Action okAction, Action cancelAction, int duration = 3000)
    {
        ActionText.Text = message;
        _okAction = okAction;
        _cancelAction = cancelAction;
        ShowConfirmCard();

        // Always auto-dismiss after duration
        _ = AutoDismiss(duration);
    }

    private async Task AutoDismiss(int duration)
    {
        await Task.Delay(duration);
        HideConfirmCard();
    }



    private void ShowConfirmCard()
    {
        Overlay.Visibility = Visibility.Visible;
        ConfirmCard.Visibility = Visibility.Visible;

        var fadeIn = new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = new Duration(TimeSpan.FromMilliseconds(300))
        };

        var fadeInStoryboard = new Storyboard();
        fadeInStoryboard.Children.Add(fadeIn);
        Storyboard.SetTarget(fadeIn, ConfirmCard);
        Storyboard.SetTargetProperty(fadeIn, "Opacity");
        fadeInStoryboard.Begin();
    }

    private void ConfirmYesButton_click(object sender, RoutedEventArgs e)
    {

        //_okAction?.Invoke();
        //HideConfirmCard();
        ExecuteWithToast(_okAction);
    }

    private void ConfirmNoButton_click(object sender, RoutedEventArgs e)
    {
        //_cancelAction?.Invoke();
        //HideConfirmCard();
        ExecuteWithToast(_cancelAction);
    }


    private void HideConfirmCard()
    {
        var fadeOut = new DoubleAnimation
        {
            From = 1,
            To = 0,
            Duration = new Duration(TimeSpan.FromMilliseconds(300))
        };

        var fadeOutStoryboard = new Storyboard();
        fadeOutStoryboard.Children.Add(fadeOut);
        Storyboard.SetTarget(fadeOut, ConfirmCard);
        Storyboard.SetTargetProperty(fadeOut, "Opacity");

        fadeOutStoryboard.Completed += (s, e) =>
        {
            ConfirmCard.Visibility = Visibility.Collapsed;
            Overlay.Visibility = Visibility.Collapsed;
        };

        fadeOutStoryboard.Begin();
    }

    private async void ExecuteWithToast(Action action)
    {
        try
        {
            action?.Invoke();
            HideConfirmCard();
        }
        catch (Exception ex)
        {
            _showToastHandler?.Invoke($"Error: {ex.Message}");
        }
    }
}
