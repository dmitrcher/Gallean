using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Platform;

namespace Gallean.Client;

internal sealed partial class GameView : Window
{
    private const int MinAssetPixelScale = 3;
    private const double SceneHeight = 600.0;

    private readonly Size minSize;
    private Task? exitSaveTask;

    public GameView()
    {
        InitializeComponent();

        minSize = new Size(MinWidth, MinHeight);

        ScalingChanged += OnScalingChanged;
        PositionChanged += OnPositionChanged;
        Resized += OnResized;
    }

    private GameViewModel? ViewModel => (GameViewModel?)DataContext;

    internal ItemsControl ScreenHost => Surface.ScreenHost;

    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsWindowed { get; set; }
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        FitToScreen();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        GameViewModel? game = ViewModel;

        if (e.IsProgrammatic || game is null)
        {
            return;
        }

        e.Cancel = true;

        if (e.CloseReason == WindowCloseReason.WindowClosing)
        {
            if (game.TopScreen is not ExitPromptViewModel)
            {
                game.OpenExitPromptCommand.Execute(null);
            }
        }
        else if (exitSaveTask is null)
        {
            exitSaveTask = SaveAndCloseAsync(game);
            exitSaveTask.FileAndForget();
        }
    }

    private async Task SaveAndCloseAsync(GameViewModel game)
    {
        await game.WriteExitSaveAsync();

        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        ScalingChanged -= OnScalingChanged;
        PositionChanged -= OnPositionChanged;
        Resized -= OnResized;

        base.OnClosed(e);
    }
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.Property == IsWindowedProperty)
        {
            bool windowed = WindowState != WindowState.FullScreen;

            if (IsWindowed != windowed)
            {
                WindowState = IsWindowed ? WindowState.Normal : WindowState.FullScreen;
            }
        }
        else if (e.Property == WindowStateProperty)
        {
            bool windowed = WindowState != WindowState.FullScreen;

            if (WindowState != WindowState.Minimized)
            {
                SetCurrentValue(IsWindowedProperty, windowed);
            }

            FitToScreen();
        }
    }

    private void OnScalingChanged(object? sender, EventArgs e)
    {
        FitToScreen();
    }

    private void OnPositionChanged(object? sender, PixelPointEventArgs e)
    {
        FitToScreen();
    }

    private void OnResized(object? sender, WindowResizedEventArgs e)
    {
        FitToScreen();
    }

    private void FitToScreen()
    {
        Screen? screen = Screens.ScreenFromWindow(this);

        if (screen is not null)
        {
            if (WindowState != WindowState.FullScreen)
            {
                FitToWorkingArea(screen.WorkingArea);
            }
            else
            {
                MinWidth = 0;
                MinHeight = 0;
            }

            UpdateAssetPixelScale(screen);
        }
    }

    private void FitToWorkingArea(PixelRect area)
    {
        PixelSize areaPixels = area.Size;
        Size areaSize = areaPixels.ToSize(DesktopScaling);
        Size frameSize = FrameSize ?? ClientSize;
        Size decorationSize = frameSize - ClientSize;
        Size maxClientSize = areaSize - decorationSize;

        MinWidth = Math.Min(minSize.Width, maxClientSize.Width);
        MinHeight = Math.Min(minSize.Height, maxClientSize.Height);
        Surface.MinContentWidth = MinWidth;
        Surface.MinContentHeight = MinHeight;

        if (WindowState == WindowState.Normal)
        {
            Size requestedSize = new(Width, Height);

            if (requestedSize.Width > maxClientSize.Width || requestedSize.Height > maxClientSize.Height)
            {
                Size clientSize = requestedSize.Constrain(maxClientSize);
                PixelSize pixelSize = PixelSize.FromSize(clientSize + decorationSize, DesktopScaling);

                Width = clientSize.Width;
                Height = clientSize.Height;
                Position = new PixelPoint(
                    Math.Max(area.X, Math.Min(Position.X, area.Right - pixelSize.Width)),
                    Math.Max(area.Y, Math.Min(Position.Y, area.Bottom - pixelSize.Height)));
            }
        }
    }

    private void UpdateAssetPixelScale(Screen screen)
    {
        IAssetProvider? assets = AssetScope.GetAssets(this);

        if (assets is not null)
        {
            int pixelScale = (int)Math.Ceiling(screen.Bounds.Height / SceneHeight);
            pixelScale = Math.Max(pixelScale, MinAssetPixelScale);

            assets.SetMaxPixelScale(pixelScale);
        }
    }
}
