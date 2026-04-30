using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using GeCi.ViewModels;

namespace GeCi;

public partial class MainWindow : Window
{
    private MainViewModel? _viewModel;
    private int _lastLyricIndex = -1;
    private Storyboard? _loadingRotation;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
        StartLoadingAnimation();
    }

    private void StartLoadingAnimation()
    {
        var storyboard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };
        var animation = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1));
        Storyboard.SetTarget(animation, SpinRotation);
        Storyboard.SetTargetProperty(animation, new PropertyPath(RotateTransform.AngleProperty));
        storyboard.Children.Add(animation);
        _loadingRotation = storyboard;
        storyboard.Begin();
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _viewModel = DataContext as MainViewModel;
        if (_viewModel != null)
        {
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        }
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _loadingRotation?.Stop();
        _viewModel?.Dispose();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentDisplayIndex) && _viewModel != null)
        {
            var newIndex = _viewModel.CurrentDisplayIndex;
            if (newIndex != _lastLyricIndex && newIndex >= 0)
            {
                _lastLyricIndex = newIndex;
                ScrollToLyric(newIndex);
                UpdateLyricVisuals(newIndex);
            }
        }

    }

    private void ScrollToLyric(int index)
    {
        if (LyricsListBox.Items.Count == 0 || index < 0 || index >= LyricsListBox.Items.Count)
            return;

        LyricsListBox.SelectedIndex = index;

        Dispatcher.BeginInvoke(() =>
        {
            var container = LyricsListBox.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem;
            if (container == null) return;

            var transform = container.TransformToAncestor(LyricsListBox);
            var itemPosition = transform.Transform(new Point(0, 0));
            var scrollViewer = FindVisualChild<ScrollViewer>(LyricsListBox);
            if (scrollViewer == null) return;

            var targetOffset = scrollViewer.VerticalOffset + itemPosition.Y
                              - (scrollViewer.ViewportHeight / 2) + (container.ActualHeight / 2);

            targetOffset = Math.Max(0, Math.Min(targetOffset, scrollViewer.ScrollableHeight));

            var animation = new DoubleAnimation
            {
                From = scrollViewer.VerticalOffset,
                To = targetOffset,
                Duration = TimeSpan.FromMilliseconds(500),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            scrollViewer.BeginAnimation(ScrollViewerBehavior.VerticalOffsetProperty, animation);
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private void UpdateLyricVisuals(int currentIndex)
    {
        for (var i = 0; i < LyricsListBox.Items.Count; i++)
        {
            var container = LyricsListBox.ItemContainerGenerator.ContainerFromIndex(i) as ListBoxItem;
            if (container == null) continue;

            var border = FindVisualChild<Border>(container);
            var stackPanel = border != null ? FindVisualChild<StackPanel>(border) : FindVisualChild<StackPanel>(container);
            if (stackPanel == null) continue;

            var mainText = stackPanel.Children.OfType<TextBlock>().FirstOrDefault();
            if (mainText == null) continue;

            var diff = Math.Abs(i - currentIndex);

            var targetFontSize = diff switch
            {
                0 => 34.0,
                1 => 28.0,
                2 => 24.0,
                _ => 22.0
            };

            var targetOpacity = diff switch
            {
                0 => 1.0,
                1 => 0.75,
                2 => 0.55,
                _ => 0.35
            };

            var duration = TimeSpan.FromMilliseconds(400);
            var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

            var fontSizeAnim = new DoubleAnimation(targetFontSize, duration) { EasingFunction = easing };
            var opacityAnim = new DoubleAnimation(targetOpacity, duration) { EasingFunction = easing };

            mainText.BeginAnimation(TextBlock.FontSizeProperty, fontSizeAnim);
            mainText.BeginAnimation(UIElement.OpacityProperty, opacityAnim);

            mainText.FontWeight = i == currentIndex ? FontWeights.Bold : FontWeights.Normal;

            var color = i == currentIndex
                ? Color.FromRgb(255, 255, 255)
                : Color.FromArgb(180, 255, 255, 255);

            var brush = new SolidColorBrush(color);
            brush.Freeze();
            mainText.Foreground = brush;

            var translationBlock = stackPanel.Children.OfType<TextBlock>().ElementAtOrDefault(1);
            if (translationBlock != null)
            {
                var transOpacity = diff switch
                {
                    0 => 0.85,
                    1 => 0.55,
                    _ => 0.3
                };
                var transAnim = new DoubleAnimation(transOpacity, duration) { EasingFunction = easing };
                translationBlock.BeginAnimation(UIElement.OpacityProperty, transAnim);

                var transFontSize = diff switch
                {
                    0 => 19.0,
                    1 => 17.0,
                    _ => 15.0
                };
                var transFontAnim = new DoubleAnimation(transFontSize, duration) { EasingFunction = easing };
                translationBlock.BeginAnimation(TextBlock.FontSizeProperty, transFontAnim);
            }
        }
    }

    private void ProgressCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_viewModel == null) return;
        var canvas = (Canvas)sender;
        var pos = e.GetPosition(canvas);
        var ratio = pos.X / canvas.ActualWidth;
        ratio = Math.Max(0, Math.Min(1, ratio));
        _viewModel.Progress = ratio;
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typed)
                return typed;
            var result = FindVisualChild<T>(child);
            if (result != null)
                return result;
        }
        return null;
    }
}

public static class ScrollViewerBehavior
{
    public static readonly DependencyProperty VerticalOffsetProperty =
        DependencyProperty.RegisterAttached("VerticalOffset", typeof(double),
            typeof(ScrollViewerBehavior), new PropertyMetadata(0.0, OnVerticalOffsetChanged));

    public static double GetVerticalOffset(DependencyObject obj) =>
        (double)obj.GetValue(VerticalOffsetProperty);

    public static void SetVerticalOffset(DependencyObject obj, double value) =>
        obj.SetValue(VerticalOffsetProperty, value);

    private static void OnVerticalOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ScrollViewer sv)
            sv.ScrollToVerticalOffset((double)e.NewValue);
    }
}
