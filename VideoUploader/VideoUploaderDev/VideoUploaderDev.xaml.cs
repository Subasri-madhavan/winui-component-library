using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Numerics;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Media.Core;
using Windows.Media.Editing;
using Windows.Media.Playback;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;



namespace SkyneT
{
    public sealed partial class VideoUploader : UserControl
    {
        private bool isDialogShowing = false;
        public ObservableCollection<CardItem> DisplayedItems { get; } = new ObservableCollection<CardItem>();
        private ObservableCollection<CardItem> AllItems { get; } = new ObservableCollection<CardItem>();
        private List<(int index, CardItem item)> removedVideos = new();
        private CardItem _currentlyPlayingItem;
        private ScrollViewer _scrollViewer;
        private const double MinScale = 1.00;
        private const double MaxScale = 1.05;

        private int currentVideoIndex = 0;
        private bool isInitialized = false;
        private readonly string bucketURL = "https://www.skynetbee.com/skynetbee/api/developer-environment/download-media.php";
        private readonly string[] videoExtensions = { ".mp4", ".avi", ".mov", ".wmv" };
        private readonly StorageFolder videoCacheFolder;
        private CardItem _zoomedVideoItem;
        private bool _isZoomMode = false;
        private Size _originalMainBorderSize;

        private MediaPlayer _zoomedMediaPlayer;
        private bool _isCloudAnimating = false;

        private int minCount = 0;
        private int maxCount = int.MaxValue;
        private string location = "videos";
        private string id = "";

        private bool isUserScrolling = false;
        private double scrollStartOffset = 0;

        public static Dictionary<string, List<string>> UploadedVideos { get; } = new Dictionary<string, List<string>>();
        private List<string> currentVideoIds = new List<string>();

        private string _mutableVariable = "";
        public string MutableVariable
        {
            get => _mutableVariable;
            set
            {
                if (_mutableVariable != value)
                {
                    _mutableVariable = value;
                    OnMutableVariableChanged?.Invoke(this, value);
                }
            }
        }

        public event EventHandler<string> OnMutableVariableChanged;

        public int MinCount
        {
            get => minCount;
            set
            {
                if (minCount != value)
                {
                    minCount = value;
                    ValidateParameters();
                }
            }
        }

        public int MaxCount
        {
            get => maxCount;
            set
            {
                if (maxCount != value)
                {
                    maxCount = value;
                    ValidateParameters();
                }
            }
        }

        public string Location
        {
            get => location;
            set
            {
                if (location != value)
                {
                    location = value;
                    ValidateParameters();
                }
            }
        }

        public string Id
        {
            get => id;
            set
            {
                if (id != value)
                {
                    id = value;
                }
            }
        }

        public VideoUploader() : this(0, int.MaxValue, "videos", "") { }

        public VideoUploader(int minCount, int maxCount, string location = "videos", string id = "")
        {
            this.minCount = minCount;
            this.maxCount = maxCount;
            this.location = location;
            this.id = id;

            ValidateParameters();
            this.InitializeComponent();

            _zoomedMediaPlayer = new MediaPlayer();
            _zoomedMediaPlayer.IsLoopingEnabled = true;
            ZoomedVideoPlayer.SetMediaPlayer(_zoomedMediaPlayer);

            this.Unloaded += VideoUploader_Unloaded;
            this.Loaded += VideoUploader_Loaded;
            this.SizeChanged += (_, __) => UpdateItemScales();

            VideosListView.ItemsSource = DisplayedItems;
            videoCacheFolder = ApplicationData.Current.LocalFolder;
            UpdateContainerWidth();
        }

        public VideoUploader(int minCount, int maxCount, Action<string> mutableVariableSetter, string location = "videos")
        {
            this.minCount = minCount;
            this.maxCount = maxCount;
            this.location = location;
            this.id = "Video-Uploader//";

            ValidateParameters();
            this.InitializeComponent();

            _zoomedMediaPlayer = new MediaPlayer();
            _zoomedMediaPlayer.IsLoopingEnabled = true;
            ZoomedVideoPlayer.SetMediaPlayer(_zoomedMediaPlayer);

            this.OnMutableVariableChanged += (sender, value) =>
            {
                mutableVariableSetter?.Invoke(value);
            };

            this.Unloaded += VideoUploader_Unloaded;
            this.Loaded += VideoUploader_Loaded;
            this.SizeChanged += (_, __) => UpdateItemScales();

            VideosListView.ItemsSource = DisplayedItems;
            videoCacheFolder = ApplicationData.Current.LocalFolder;
            UpdateContainerWidth();
        }

        private void ValidateParameters()
        {
            if (minCount < 0)
                throw new ArgumentException("minCount cannot be negative");

            if (maxCount < 0)
                throw new ArgumentException("maxCount cannot be negative");

            if (maxCount < minCount)
                throw new ArgumentException($"maxCount ({maxCount}) cannot be less than minCount ({minCount})");

            if (minCount > maxCount)
                throw new ArgumentException($"minCount ({minCount}) cannot be greater than maxCount ({maxCount})");

            if (location != null && location.Length < 3)
                throw new ArgumentException("location must contain at least 3 characters.");
        }

        private void UpdateGlobalList(string id, List<string> videoIds, string location)
        {
            var formatted = string.Join("[s~t]", videoIds.Select(uri =>
            {
                try
                {
                    var videoUri = new Uri(uri);
                    var fileName = System.IO.Path.GetFileName(videoUri.LocalPath);
                    return $"{location}/{fileName}";
                }
                catch
                {
                    return $"{location}/{uri}";
                }
            }));

            if (!string.IsNullOrEmpty(id))
        {
            if (UploadedVideos.ContainsKey(id))
            {
                UploadedVideos[id] = videoIds;
            }
            else
            {
                UploadedVideos.Add(id, videoIds);
            }
            
            Debug.WriteLine($"For the ID {id}: {formatted}");
        }

        MutableVariable = formatted;
        }

        private void VideoUploader_Unloaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_zoomedMediaPlayer != null)
                {
                    _zoomedMediaPlayer.Pause();
                    _zoomedMediaPlayer.Source = null;
                }
                if (_currentlyPlayingItem != null)
                {
                    StopVideo(_currentlyPlayingItem);
                    _currentlyPlayingItem = null;
                }

                foreach (var item in AllItems)
                {
                    if (item.IsPlaying)
                    {
                        StopVideo(item);
                    }
                    item.MediaPlayer?.Dispose();
                    item.MediaPlayer = null;
                }

                _zoomedMediaPlayer?.Dispose();
                _zoomedMediaPlayer = null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Cleanup error: {ex.Message}");
            }
        }

        private void VideoUploader_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                InitializeScrollDetection();

                if (AllItems.Count > 0)
                {
                    _zoomedMediaPlayer.Source = MediaSource.CreateFromUri(AllItems[0].VideoUrl);
                    _zoomedMediaPlayer.Pause();
                }

                UpdateContainerWidth();

                if (DisplayedItems.Count > 0)
                {
                    VideosListView.SelectedIndex = DisplayedItems.Count - 1;
                    CenterCarousel();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Loaded error: {ex.Message}");
            }
        }

        private void InitializeScrollDetection()
        {
            _scrollViewer = FindChildOfType<ScrollViewer>(VideosListView);
            if (_scrollViewer != null)
            {
                _scrollViewer.ViewChanged += OnScrollViewChanged;
                _scrollViewer.Loaded += OnScrollViewerLoaded;
            }
        }

        private void OnScrollViewerLoaded(object sender, RoutedEventArgs e)
        {
            VideosListView.AddHandler(PointerPressedEvent, new PointerEventHandler(OnPointerPressed), true);
            VideosListView.AddHandler(PointerReleasedEvent, new PointerEventHandler(OnPointerReleased), true);
        }

        private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
        {
            isUserScrolling = true;
            scrollStartOffset = _scrollViewer?.HorizontalOffset ?? 0;
            VideosListView.CapturePointer(e.Pointer);
        }

        private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
        {
            isUserScrolling = false;
            VideosListView.ReleasePointerCapture(e.Pointer);
            AutoSnapToCenter();
        }

        private void OnScrollViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            UpdateItemScales();

            if (!e.IsIntermediate && !isUserScrolling)
            {
                AutoSnapToCenter();
                UpdateCenterVideoButtons();
            }
        }

        private void AutoSnapToCenter()
        {
            if (_scrollViewer == null || DisplayedItems.Count == 0) return;

            var containerCenterX = CarouselContainer.ActualWidth / 2.0;
            var closestIndex = -1;
            var minDistance = double.MaxValue;

            for (int i = 0; i < DisplayedItems.Count; i++)
            {
                var container = VideosListView.ContainerFromIndex(i) as ListViewItem;
                if (container == null) continue;

                try
                {
                    var itemCenterPoint = container.TransformToVisual(CarouselContainer)
                                                 .TransformPoint(new Point(container.ActualWidth / 2.0, container.ActualHeight / 2.0));
                    var distance = Math.Abs(itemCenterPoint.X - containerCenterX);

                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        closestIndex = i;
                    }
                }
                catch
                {
                    continue;
                }
            }

            if (closestIndex >= 0 && closestIndex != VideosListView.SelectedIndex)
            {
                VideosListView.SelectedIndex = closestIndex;
                AnimateScrollToSelected();
            }

            UpdateItemScales();
            UpdateCenterVideoButtons();
        }

        private void UpdateContainerWidth()
        {
            if (_isZoomMode) return;

            if (DisplayedItems.Count == 0)
            {
                MainBorder.Width = 120;
                MainBorder.Height = 120;
            }
            else
            {
                MainBorder.Width = 484;
                MainBorder.Height = 180 + 52;
            }

            _originalMainBorderSize = new Size(MainBorder.Width, MainBorder.Height);
        }

        private async void CloudImageContainer_Tapped(object sender, TappedRoutedEventArgs e)
        {
            if (LoadingRing.IsActive || _isCloudAnimating) return;

            _isCloudAnimating = true;

            try
            {
                var flipAnimation = new DoubleAnimation
                {
                    To = 180,
                    Duration = TimeSpan.FromMilliseconds(400),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };

                Storyboard.SetTarget(flipAnimation, CloudImageProjection);
                Storyboard.SetTargetProperty(flipAnimation, "RotationY");

                var storyboard = new Storyboard();
                storyboard.Children.Add(flipAnimation);
                storyboard.Begin();

                await Task.Delay(400);

                LoadingRing.IsActive = true;
                LoadingRing.Visibility = Visibility.Visible;
                CloudImageContainer.Visibility = Visibility.Collapsed;

                if (DisplayedItems.Count == 0)
                {
                    ResetVideoAdditionState();
                }

                if (!isInitialized)
                {
                    await InitializeVideos();
                }

                if (AllItems.Count > 0 && currentVideoIndex < AllItems.Count)
                {
                    AddVideoToDisplayedItems();

                    DispatcherQueue.TryEnqueue(async () =>
                    {
                        await Task.Delay(150);
                        UpdateCenterVideoButtons();
                        await Task.Delay(200);
                        UpdateCenterVideoButtons();
                        await Task.Delay(100);
                        UpdateCenterVideoButtons();
                    });
                }
                else if (AllItems.Count == 0)
                {
                    ContentDialog dlg = new()
                    {
                        Title = "Information",
                        Content = "No videos available in the cloud storage.",
                        CloseButtonText = "OK",
                        XamlRoot = this.XamlRoot
                    };
                    await dlg.ShowAsync();

                    CloudImageProjection.RotationY = 0;
                    CloudImageContainer.Visibility = Visibility.Visible;
                }
                else
                {
                    await ShowAllVideosLoadedDialog();
                    CloudImageProjection.RotationY = 0;
                    CloudImageContainer.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Cloud tap error: {ex.Message}");

                CloudImageProjection.RotationY = 0;
                CloudImageContainer.Visibility = Visibility.Visible;

                ContentDialog errorDlg = new()
                {
                    Title = "Error",
                    Content = $"Failed to load videos: {ex.Message}",
                    CloseButtonText = "OK",
                    XamlRoot = this.XamlRoot
                };
                await errorDlg.ShowAsync();
            }
            finally
            {
                LoadingRing.IsActive = false;
                LoadingRing.Visibility = Visibility.Collapsed;
                _isCloudAnimating = false;
            }
        }

        private async Task InitializeVideos()
        {
            try
            {
                LoadingRing.IsActive = true;
                LoadingRing.Visibility = Visibility.Visible;

                using HttpClient client = new HttpClient();
                var response = await client.GetStringAsync(bucketURL);
                var urls = response.Split("[s~1]", StringSplitOptions.RemoveEmptyEntries).Distinct().ToList();

                AllItems.Clear();
                foreach (var url in urls)
                {
                    try
                    {
                        var uri = new Uri(url);
                        string fileName = uri.Segments[^1].Split("?")[0].ToLower();
                        string uniqueId = uri.Segments[^2].TrimEnd('/');

                        if (videoExtensions.Any(ext => fileName.EndsWith(ext)))
                        {
                            var localFile = await DownloadVideoToLocal(uri, fileName, uniqueId);
                            var thumbnail = await GenerateThumbnail(localFile, uniqueId);
                            var videoProperties = await localFile.Properties.GetVideoPropertiesAsync();

                            if (!AllItems.Any(item => item.VideoUrl.ToString() == localFile.Path))
                            {
                                AllItems.Add(new CardItem
                                {
                                    VideoUrl = new Uri(localFile.Path),
                                    ThumbnailUrl = thumbnail,
                                    IsPlaying = false,
                                    VideoWidth = (int)videoProperties.Width,
                                    VideoHeight = (int)videoProperties.Height
                                });
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Error processing URL: {ex.Message}");
                        continue;
                    }
                }

                isInitialized = true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"InitializeVideos error: {ex.Message}");
                throw;
            }
            finally
            {
                LoadingRing.IsActive = false;
                LoadingRing.Visibility = Visibility.Collapsed;
            }
        }

        private async Task<StorageFile> DownloadVideoToLocal(Uri videoUri, string fileName, string uniqueId)
        {
            string extension = System.IO.Path.GetExtension(fileName).ToLower();
            string safeFileName = $"video_{uniqueId}{extension}";

            if (await videoCacheFolder.TryGetItemAsync(safeFileName) is StorageFile existingFile)
            {
                return existingFile;
            }

            using HttpClient client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(300);
            var videoBytes = await client.GetByteArrayAsync(videoUri);
            var localFile = await videoCacheFolder.CreateFileAsync(safeFileName, CreationCollisionOption.ReplaceExisting);
            await FileIO.WriteBytesAsync(localFile, videoBytes);

            return localFile;
        }

        private async Task<Uri> GenerateThumbnail(StorageFile videoFile, string uniqueId)
        {
            try
            {
                var cacheFile = $"thumbnail_{uniqueId}.jpg";
                var cacheFolder = ApplicationData.Current.TemporaryFolder;

                if (await cacheFolder.TryGetItemAsync(cacheFile) is StorageFile file)
                {
                    return new Uri(file.Path);
                }

                var videoProperties = await videoFile.Properties.GetVideoPropertiesAsync();
                double aspectRatio = (double)videoProperties.Width / videoProperties.Height;

                int thumbnailWidth = 160;
                int thumbnailHeight = 160;

                if (videoProperties.Width > videoProperties.Height)
                {
                    thumbnailHeight = (int)(160 / aspectRatio);
                }
                else if (videoProperties.Height > videoProperties.Width)
                {
                    thumbnailWidth = (int)(160 * aspectRatio);
                }

                var clip = await MediaClip.CreateFromFileAsync(videoFile);
                var composition = new MediaComposition();
                composition.Clips.Add(clip);

                var thumbnail = await composition.GetThumbnailAsync(
                    TimeSpan.FromSeconds(0.1),
                    thumbnailWidth,
                    thumbnailHeight,
                    VideoFramePrecision.NearestFrame);

                var newFile = await cacheFolder.CreateFileAsync(cacheFile, CreationCollisionOption.ReplaceExisting);

                using (var stream = await newFile.OpenAsync(FileAccessMode.ReadWrite))
                {
                    await RandomAccessStream.CopyAsync(thumbnail, stream);
                }

                return new Uri(newFile.Path);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Thumbnail error: {ex.Message}");
                return new Uri("ms-appx:///Assets/placeholder.png");
            }
        }

        private async void AddButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInitialized)
                {
                    await InitializeVideos();
                    return;
                }

                if (currentVideoIndex < AllItems.Count)
                {
                    AddVideoToDisplayedItems();
                    return;
                }

                if (removedVideos.Count > 0)
                {
                    var (insertIndex, item) = removedVideos[^1];
                    removedVideos.RemoveAt(removedVideos.Count - 1);

                    if (!DisplayedItems.Any(d => d.VideoUrl.ToString() == item.VideoUrl.ToString()))
                    {
                        if (DisplayedItems.Count >= maxCount)
                        {
                            Debug.WriteLine($"Maximum video count ({maxCount}) reached.");
                            UpdateCenterVideoButtons();
                            return;
                        }

                        int idx = Math.Max(0, Math.Min(DisplayedItems.Count, insertIndex));
                        DisplayedItems.Insert(idx, item);
                        VideosListView.SelectedIndex = idx;

                        currentVideoIds.Add(item.VideoUrl.ToString());
                        UpdateGlobalList(id, currentVideoIds, location);

                        CloudImageContainer.Visibility = Visibility.Collapsed;
                        CarouselContainer.Visibility = Visibility.Visible;

                        UpdateContainerWidth();
                        VideosListView.UpdateLayout();
                        AnimateScrollToSelected();
                        UpdateItemScales();
                        UpdateCenterVideoButtons();
                    }
                    return;
                }

                Debug.WriteLine("No more videos to add.");
                UpdateCenterVideoButtons();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"AddButton error: {ex.Message}");
            }
        }

        private void UpdateCenterVideoButtons()
        {
            if (VideosListView == null || _scrollViewer == null || CarouselContainer.ActualWidth == 0) return;

            double containerCenterX = CarouselContainer.ActualWidth / 2.0;
            CardItem centerItem = null;
            double minDistance = double.MaxValue;
            int centerIndex = -1;

            for (int i = 0; i < DisplayedItems.Count; i++)
            {
                var container = VideosListView.ContainerFromIndex(i) as ListViewItem;
                if (container == null)
                {
                    VideosListView.UpdateLayout();
                    container = VideosListView.ContainerFromIndex(i) as ListViewItem;
                    if (container == null) continue;
                }

                try
                {
                    Point itemCenterPoint = container.TransformToVisual(CarouselContainer)
                                                   .TransformPoint(new Point(container.ActualWidth / 2.0, container.ActualHeight / 2.0));
                    double distance = Math.Abs(itemCenterPoint.X - containerCenterX);

                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        centerItem = DisplayedItems[i];
                        centerIndex = i;
                    }
                }
                catch
                {
                    continue;
                }
            }

            for (int i = 0; i < DisplayedItems.Count; i++)
            {
                var container = VideosListView.ContainerFromIndex(i) as ListViewItem;
                if (container != null)
                {
                    var root = container.ContentTemplateRoot as FrameworkElement;
                    if (root != null)
                    {
                        var addButton = root.FindName("AddButtonItem") as Button;
                        var removeButton = root.FindName("RemoveButtonItem") as Button;

                        if (addButton != null)
                        {
                            addButton.Visibility = Visibility.Collapsed;
                            addButton.Click -= AddButton_Click;
                            addButton.Click += AddButton_Click;
                        }
                        if (removeButton != null)
                        {
                            removeButton.Visibility = Visibility.Collapsed;
                            removeButton.Click -= RemoveButton_Click;
                            removeButton.Click += RemoveButton_Click;
                        }
                    }
                }
            }

            if (centerIndex >= 0)
            {
                var centerContainer = VideosListView.ContainerFromIndex(centerIndex) as ListViewItem;
                if (centerContainer != null)
                {
                    var root = centerContainer.ContentTemplateRoot as FrameworkElement;
                    if (root != null)
                    {
                        var addButton = root.FindName("AddButtonItem") as Button;
                        var removeButton = root.FindName("RemoveButtonItem") as Button;

                        if (addButton != null)
                        {
                            bool canAddMoreVideos = (currentVideoIndex < AllItems.Count) || (removedVideos.Count > 0);
                            bool reachedMaxCount = DisplayedItems.Count >= maxCount;
                            addButton.Visibility = (canAddMoreVideos && !reachedMaxCount) ? Visibility.Visible : Visibility.Collapsed;
                            addButton.Click -= AddButton_Click;
                            addButton.Click += AddButton_Click;
                        }

                        if (removeButton != null)
                        {
                            removeButton.Visibility = Visibility.Visible;
                            removeButton.Click -= RemoveButton_Click;
                            removeButton.Click += RemoveButton_Click;
                        }
                    }
                }
                else
                {
                    Debug.WriteLine("Center container not found, forcing layout update");
                    VideosListView.UpdateLayout();
                    DispatcherQueue.TryEnqueue(async () =>
                    {
                        await Task.Delay(50);
                        UpdateCenterVideoButtons();
                    });
                }
            }

            if (DisplayedItems.Count == 0)
            {
                Debug.WriteLine("No videos displayed - hiding all buttons");
            }
        }

        private void AddVideoToDisplayedItems()
        {
            if (currentVideoIndex >= AllItems.Count)
            {
                Debug.WriteLine("No more videos available in AllItems.");
                return;
            }

            if (DisplayedItems.Count >= maxCount)
            {
                Debug.WriteLine($"Maximum video count ({maxCount}) reached.");
                UpdateCenterVideoButtons();
                return;
            }

            var item = AllItems[currentVideoIndex];
            bool alreadyDisplayed = DisplayedItems.Any(d => d.VideoUrl.ToString() == item.VideoUrl.ToString());

            if (!alreadyDisplayed)
            {
                double currentScrollPosition = _scrollViewer?.HorizontalOffset ?? 0;

                DisplayedItems.Add(item);

                currentVideoIds.Add(item.VideoUrl.ToString());
                UpdateGlobalList(id, currentVideoIds, location);

                CloudImageContainer.Visibility = Visibility.Collapsed;
                CarouselContainer.Visibility = Visibility.Visible;

                UpdateContainerWidth();
                this.UpdateLayout();
                VideosListView.UpdateLayout();

                if (_scrollViewer != null)
                {
                    _scrollViewer.ChangeView(currentScrollPosition, null, null, false);
                }

                VideosListView.SelectedIndex = DisplayedItems.Count - 1;

                DispatcherQueue.TryEnqueue(async () =>
                {
                    await Task.Delay(50);
                    UpdateCenterVideoButtons();
                    await Task.Delay(100);
                    UpdateCenterVideoButtons();
                });

                UpdateItemScales();

                currentVideoIndex++;
                AutoPlayCenterVideo();
            }
            else
            {
                currentVideoIndex++;
                if (currentVideoIndex < AllItems.Count)
                {
                    AddVideoToDisplayedItems();
                }
            }
        }

        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                var container = button?.FindParent<ListViewItem>();
                if (container == null) return;

                var item = container.Content as CardItem;
                if (item == null) return;

                int selIndex = DisplayedItems.IndexOf(item);
                if (selIndex >= 0 && selIndex < DisplayedItems.Count)
                {
                    if (DisplayedItems.Count <= minCount)
                    {
                        Debug.WriteLine($"Cannot remove video - minimum count ({minCount}) required.");


                        return;
                    }

                    double currentScrollPosition = _scrollViewer?.HorizontalOffset ?? 0;

                    removedVideos.Add((selIndex, item));
                    DisplayedItems.RemoveAt(selIndex);

                    currentVideoIds.Remove(item.VideoUrl.ToString());
                    UpdateGlobalList(id, currentVideoIds, location);

                    if (_currentlyPlayingItem == item)
                    {
                        StopVideo(item);
                        _currentlyPlayingItem = null;
                    }

                    if (DisplayedItems.Count == 0)
                    {
                        CloudImageProjection.RotationY = 0;
                        CloudImageContainer.Visibility = Visibility.Visible;
                        CarouselContainer.Visibility = Visibility.Collapsed;
                        ResetVideoAdditionState();
                        UpdateContainerWidth();
                        VideosListView.SelectedIndex = -1;
                    }
                    else
                    {
                        int newIndex = Math.Min(selIndex, DisplayedItems.Count - 1);
                        VideosListView.SelectedIndex = newIndex;

                        if (_scrollViewer != null)
                        {
                            _scrollViewer.ChangeView(currentScrollPosition, null, null, false);
                        }

                        UpdateCenterVideoButtons();
                        UpdateItemScales();
                        AutoPlayCenterVideo();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Remove error: {ex.Message}");
            }
        }

        private void ResetVideoAdditionState()
        {
            currentVideoIndex = 0;
            removedVideos.Clear();
            currentVideoIds.Clear();

            if (UploadedVideos.ContainsKey(id))
            {
                UploadedVideos.Remove(id);
            }

            Debug.WriteLine("Video addition state reset. Ready to add videos from beginning.");
        }

        private async Task ShowAllVideosLoadedDialog()
        {
            if (isDialogShowing) return;

            isDialogShowing = true;
            ContentDialog dlg = new()
            {
                Title = "Information",
                Content = "All available videos have been loaded.",
                CloseButtonText = "OK",
                XamlRoot = this.XamlRoot
            };
            dlg.Closed += (s, args) => { isDialogShowing = false; };
            await dlg.ShowAsync();
        }

        private async void CenterCarousel()
        {
            if (_scrollViewer == null || DisplayedItems.Count == 0 || CarouselContainer.ActualWidth == 0)
                return;

            DispatcherQueue.TryEnqueue(async () =>
            {
                await Task.Delay(100);

                if (VideosListView.SelectedIndex >= 0)
                {
                    AnimateScrollToSelected();
                }
                else if (DisplayedItems.Count > 0)
                {
                    VideosListView.SelectedIndex = DisplayedItems.Count - 1;
                    AnimateScrollToSelected();
                }

                UpdateItemScales();

                await Task.Delay(100);
                AutoPlayCenterVideo();
            });
        }

        private void VideosListView_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
        {
            if (args.ItemContainer is ListViewItem container && args.Item is CardItem item)
            {
                if (args.Phase == 0)
                {
                    var root = container.ContentTemplateRoot as FrameworkElement;
                    if (root != null)
                    {
                        var videoPlayer = root.FindName("VideoPlayer") as MediaPlayerElement;

                        if (videoPlayer != null)
                        {
                            videoPlayer.MediaPlayer?.Dispose();
                            videoPlayer.SetMediaPlayer(new MediaPlayer());
                            videoPlayer.MediaPlayer.Source = MediaSource.CreateFromUri(item.VideoUrl);
                            videoPlayer.MediaPlayer.IsLoopingEnabled = true;
                            videoPlayer.MediaPlayer.PlaybackSession.Position = TimeSpan.Zero;
                            videoPlayer.MediaPlayer.Pause();
                            videoPlayer.Visibility = Visibility.Collapsed;
                            videoPlayer.HorizontalAlignment = HorizontalAlignment.Center;
                            videoPlayer.VerticalAlignment = VerticalAlignment.Center;
                        }

                        var addButton = root.FindName("AddButtonItem") as Button;
                        var removeButton = root.FindName("RemoveButtonItem") as Button;

                        if (addButton != null)
                        {
                            addButton.Click -= AddButton_Click;
                            addButton.Click += AddButton_Click;
                            bool canAddMoreVideos = (currentVideoIndex < AllItems.Count) || (removedVideos.Count > 0);
                            bool reachedMaxCount = DisplayedItems.Count >= maxCount;
                            addButton.Visibility = (canAddMoreVideos && !reachedMaxCount) ? Visibility.Visible : Visibility.Collapsed;
                            addButton.IsEnabled = true;
                        }

                        if (removeButton != null)
                        {
                            removeButton.Click -= RemoveButton_Click;
                            removeButton.Click += RemoveButton_Click;
                            removeButton.Visibility = Visibility.Visible;
                            removeButton.IsEnabled = true;
                        }
                    }
                }
            }
        }

        private void AutoPlayCenterVideo()
        {
            if (_scrollViewer == null || CarouselContainer.ActualWidth == 0) return;

            double containerCenterX = CarouselContainer.ActualWidth / 2.0;
            CardItem centerItem = null;
            double minDistance = double.MaxValue;

            for (int i = 0; i < DisplayedItems.Count; i++)
            {
                var container = VideosListView.ContainerFromIndex(i) as ListViewItem;
                if (container == null) continue;

                try
                {
                    Point itemCenterPoint = container.TransformToVisual(CarouselContainer)
                                                   .TransformPoint(new Point(container.ActualWidth / 2.0, container.ActualHeight / 2.0));
                    double distance = Math.Abs(itemCenterPoint.X - containerCenterX);

                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        centerItem = DisplayedItems[i];
                    }
                }
                catch
                {
                    continue;
                }
            }

            if (centerItem != null)
            {
                DispatcherQueue.TryEnqueue(async () =>
                {
                    await Task.Delay(50);
                    PlayCenterVideo(centerItem);
                });
            }
        }

        private void PlayCenterVideo(CardItem centerItem)
        {
            if (_currentlyPlayingItem != null && _currentlyPlayingItem != centerItem)
            {
                StopVideo(_currentlyPlayingItem);
            }

            if (centerItem != _currentlyPlayingItem || !centerItem.IsPlaying)
            {
                var container = VideosListView.ContainerFromItem(centerItem) as ListViewItem;
                if (container != null)
                {
                    var root = container.ContentTemplateRoot as FrameworkElement;
                    if (root != null)
                    {
                        var videoPlayer = root.FindName("VideoPlayer") as MediaPlayerElement;

                        if (videoPlayer != null)
                        {
                            if (videoPlayer.MediaPlayer == null)
                            {
                                videoPlayer.SetMediaPlayer(new MediaPlayer());
                                videoPlayer.MediaPlayer.Source = MediaSource.CreateFromUri(centerItem.VideoUrl);
                                videoPlayer.MediaPlayer.IsLoopingEnabled = true;
                            }
                            else if (videoPlayer.MediaPlayer.Source == null)
                            {
                                videoPlayer.MediaPlayer.Source = MediaSource.CreateFromUri(centerItem.VideoUrl);
                            }

                            videoPlayer.Visibility = Visibility.Visible;
                            videoPlayer.MediaPlayer.PlaybackSession.Position = TimeSpan.Zero;
                            videoPlayer.MediaPlayer.Play();

                            centerItem.IsPlaying = true;
                            _currentlyPlayingItem = centerItem;

                            UpdateCenterVideoButtons();

                            Debug.WriteLine($"Playing video: {centerItem.VideoUrl}");
                        }
                        else
                        {
                            Debug.WriteLine($"Video player not found for: {centerItem.VideoUrl}");
                        }
                    }
                }
                else
                {
                    Debug.WriteLine($"Container not found for: {centerItem.VideoUrl}");
                }
            }
        }

        private void StopVideo(CardItem item)
        {
            try
            {
                var container = VideosListView.ContainerFromItem(item) as ListViewItem;
                if (container != null)
                {
                    var root = container.ContentTemplateRoot as FrameworkElement;
                    if (root != null)
                    {
                        var videoPlayer = root.FindName("VideoPlayer") as MediaPlayerElement;
                        if (videoPlayer != null)
                        {
                            videoPlayer.MediaPlayer?.Pause();
                            videoPlayer.Visibility = Visibility.Collapsed;
                            item.IsPlaying = false;
                            Debug.WriteLine($"Stopped video: {item.VideoUrl}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error stopping video: {ex.Message}");
            }
        }

        private void UpdateItemScales()
        {
            if (_scrollViewer == null) return;
            if (CarouselContainer.ActualWidth == 0) return;

            double containerCenterX = CarouselContainer.ActualWidth / 2.0;
            double halfWidth = CarouselContainer.ActualWidth / 2.0;

            const float maxRotation = 48f;
            const float translateFactor = 48f;

            for (int i = 0; i < DisplayedItems.Count; i++)
            {
                var container = VideosListView.ContainerFromIndex(i) as ListViewItem;
                if (container == null) continue;
                if (container.ActualWidth == 0) continue;

                Point itemCenterPoint;
                try
                {
                    itemCenterPoint = container.TransformToVisual(CarouselContainer)
                                               .TransformPoint(new Point(container.ActualWidth / 2.0, container.ActualHeight / 2.0));
                }
                catch
                {
                    continue;
                }

                double itemCenterX = itemCenterPoint.X;
                double normalized = (itemCenterX - containerCenterX) / halfWidth;
                normalized = Math.Max(-1.0, Math.Min(1.0, normalized));

                float targetScale = (float)(MaxScale - (MaxScale - MinScale) * Math.Abs(normalized));
                float rotationY = (float)(-normalized * maxRotation);
                float translateX = (float)(-normalized * translateFactor);
                float opacity = (float)(0.45 + (1.0 - Math.Abs(normalized)) * 0.55);
                int z = (int)((1.0 - Math.Abs(normalized)) * 100);

                var ct = new CompositeTransform()
                {
                    ScaleX = targetScale,
                    ScaleY = targetScale,
                    TranslateX = translateX
                };
                container.RenderTransform = ct;
                container.RenderTransformOrigin = new Point(0.5, 0.5);

                var proj = container.Projection as PlaneProjection ?? new PlaneProjection();
                container.Projection = proj;
                proj.RotationY = rotationY;
                proj.CenterOfRotationX = 0.5;
                proj.CenterOfRotationY = 0.5;

                container.Opacity = opacity;
                Canvas.SetZIndex(container, z);

                var visual = ElementCompositionPreview.GetElementVisual(container);
                if (visual != null)
                {
                    visual.CenterPoint = new Vector3((float)(container.ActualWidth / 2), (float)(container.ActualHeight / 2), 0f);
                    var compositor = visual.Compositor;

                    var scaleAnim = compositor.CreateVector3KeyFrameAnimation();
                    scaleAnim.InsertKeyFrame(1.0f, new Vector3(targetScale, targetScale, 1f));
                    scaleAnim.Duration = TimeSpan.FromMilliseconds(300);

                    var opacityAnim = compositor.CreateScalarKeyFrameAnimation();
                    opacityAnim.InsertKeyFrame(1.0f, opacity);
                    opacityAnim.Duration = TimeSpan.FromMilliseconds(300);

                    visual.StartAnimation(nameof(visual.Scale), scaleAnim);
                    visual.StartAnimation(nameof(visual.Opacity), opacityAnim);
                }
            }

            UpdateCenterVideoButtons();
        }

        private void VideosListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            AnimateScrollToSelected();
            UpdateItemScales();
            AutoPlayCenterVideo();
            UpdateCenterVideoButtons();
        }

        private void AnimateScrollToSelected()
        {
            if (_scrollViewer == null) return;
            int selIndex = VideosListView.SelectedIndex;
            if (selIndex < 0 || selIndex >= DisplayedItems.Count) return;

            var container = VideosListView.ContainerFromIndex(selIndex) as ListViewItem;
            if (container == null)
            {
                DispatcherQueue.TryEnqueue(async () =>
                {
                    await Task.Delay(50);
                    AnimateScrollToSelected();
                });
                return;
            }

            try
            {
                Point itemCenterPoint = container.TransformToVisual(CarouselContainer)
                                               .TransformPoint(new Point(container.ActualWidth / 2.0, container.ActualHeight / 2.0));
                double itemCenterX = itemCenterPoint.X;
                double containerCenterX = CarouselContainer.ActualWidth / 2.0;
                double offsetChange = itemCenterX - containerCenterX;
                double targetOffset = _scrollViewer.HorizontalOffset + offsetChange;

                targetOffset = Math.Max(0, Math.Min(_scrollViewer.ScrollableWidth, targetOffset));
                _scrollViewer.ChangeView(targetOffset, null, null, true);
            }
            catch
            {
                DispatcherQueue.TryEnqueue(async () =>
                {
                    await Task.Delay(50);
                    AnimateScrollToSelected();
                });
            }
        }

        private async void ZoomButton_Click(object sender, TappedRoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;

            var container = button.FindParent<ListViewItem>();
            if (container == null) return;

            _zoomedVideoItem = container.Content as CardItem;
            if (_zoomedVideoItem == null) return;

            if (_currentlyPlayingItem != null)
            {
                StopVideo(_currentlyPlayingItem);
            }

            if (!_isZoomMode)
            {
                _originalMainBorderSize = new Size(MainBorder.Width, MainBorder.Height);
            }

            _zoomedMediaPlayer.Source = MediaSource.CreateFromUri(_zoomedVideoItem.VideoUrl);
            _zoomedMediaPlayer.Play();

            ZoomOverlay.Visibility = Visibility.Visible;
            _isZoomMode = true;

            if (_zoomedVideoItem.VideoWidth > 0 && _zoomedVideoItem.VideoHeight > 0)
            {
                double aspectRatio = (double)_zoomedVideoItem.VideoWidth / _zoomedVideoItem.VideoHeight;

                double zoomWidth = 500;
                double zoomHeight = 500;

                if (aspectRatio > 1.5)
                {
                    zoomWidth = 600;
                    zoomHeight = 400;
                }
                else if (aspectRatio > 1)
                {
                    zoomWidth = 550;
                    zoomHeight = 450;
                }
                else if (aspectRatio < 0.67)
                {
                    zoomWidth = 400;
                    zoomHeight = 600;
                }
                else if (aspectRatio < 1)
                {
                    zoomWidth = 450;
                    zoomHeight = 550;
                }

                ZoomedVideoPlayer.Width = zoomWidth;
                ZoomedVideoPlayer.Height = zoomHeight;

                MainBorder.Width = zoomWidth + 40;
                MainBorder.Height = zoomHeight + 40;
            }
        }

        private void ZoomOverlay_Tapped(object sender, TappedRoutedEventArgs e)
        {
            _zoomedMediaPlayer.Pause();
            ZoomOverlay.Visibility = Visibility.Collapsed;

            if (_isZoomMode)
            {
                MainBorder.Width = _originalMainBorderSize.Width;
                MainBorder.Height = _originalMainBorderSize.Height;
                _isZoomMode = false;
            }

            if (_currentlyPlayingItem != null)
            {
                PlayCenterVideo(_currentlyPlayingItem);
            }
        }

        private T FindChildOfType<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;
            int n = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < n; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typed) return typed;
                var result = FindChildOfType<T>(child);
                if (result != null) return result;
            }
            return null;
        }
    }

    public class CardItem : INotifyPropertyChanged
    {
        private Uri _videoUrl;
        public Uri VideoUrl
        {
            get => _videoUrl;
            set { _videoUrl = value; OnPropertyChanged(nameof(VideoUrl)); }
        }

        public bool IsPlaying { get; set; }

        private Uri _thumbnailUrl;
        public Uri ThumbnailUrl
        {
            get => _thumbnailUrl;
            set { _thumbnailUrl = value; OnPropertyChanged(nameof(ThumbnailUrl)); }
        }

        public int VideoWidth { get; set; }
        public int VideoHeight { get; set; }

        private MediaPlayer _mediaPlayer;
        public MediaPlayer MediaPlayer
        {
            get => _mediaPlayer;
            set { _mediaPlayer?.Dispose(); _mediaPlayer = value; }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            bool isVisible = value is int count ? count > 0 : (bool)value;
            bool reverse = parameter != null && parameter.ToString() == "reverse";
            if (reverse) isVisible = !isVisible;
            return isVisible ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    } 

    public static class VisualTreeHelperExtensions
    {
        public static T FindParent<T>(this DependencyObject child) where T : DependencyObject
        {
            DependencyObject parentObject = VisualTreeHelper.GetParent(child);
            if (parentObject == null) return null;
            if (parentObject is T parent) return parent;
            return FindParent<T>(parentObject);
        }
    }
}