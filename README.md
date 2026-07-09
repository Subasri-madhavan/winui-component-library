# UI Component Library (WinUI 3)

A collection of reusable custom UI controls built in a .NET WinUI 3 developer environment, including smart buttons, notification/dialog components, a custom line graph control, and a video upload carousel widget.

## Components

### SmartButtons
Custom animated buttons with shine/glow hover effects and a gold gradient label, available in three color variants:
- **SmartBlackButton** — black background variant
- **SmartRedButton** — red background variant
- **SmartGreenButton** — green background variant

### SmartNotify
A set of custom in-app notification/dialog controls with fade animations:
- **SmartAlert** — auto-dismissing alert toast
- **SmartPromt** — text input prompt dialog with confirm/cancel
- **SmartConfirm** — yes/no confirmation dialog with auto-dismiss and error toast handling

### LineGraph
A custom-drawn line graph/chart control for plotting data points.

### VideoUploader
A video upload widget with thumbnail carousel, zoom-to-play, and add/remove controls. Includes both versions used across environments:
- **VideoUploaderDev** — development version
- **VideoUploaderProduction** — production version
- **App.xaml.cs** — application entry point referenced by the production video uploader (`App.MainWindow`)

## Tech Stack

- WinUI 3 (Windows App SDK)
- C# / XAML

## Structure

```
SmartButtons/
  SmartBlackButton.xaml / .xaml.cs
  SmartRedButton.xaml / .xaml.cs
  SmartGreenButton.xaml / .xaml.cs
SmartNotify/
  SmartAlert.xaml / .xaml.cs
  SmartPromt.xaml / .xaml.cs
  SmartConfirm.xaml / .xaml.cs
LineGraph/
  LineGraph.xaml / .xaml.cs
VideoUploader/
  VideoUploaderDev.xaml / .xaml.cs
  VideoUploaderProduction.xaml / .xaml.cs
  App.xaml.cs
```

*Note: These components were extracted from a larger internal codebase for portfolio purposes. Some project-level references (project file, shared resources/styles, App.xaml markup) are not included here.*
