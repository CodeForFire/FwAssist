using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Android.Content;
using Android.Graphics;
using Android.Runtime;
using Android.Views;
using AndroidX.Activity;
using AndroidX.AppCompat.App;
using AndroidX.Camera.Core;
using AndroidX.Camera.Lifecycle;
using AndroidX.Core.Content;
using AndroidX.Core.View;
using FwAssist.AppLogic.Services.Documents;
using Java.Util.Concurrent;
using CameraResolution = AndroidX.Camera.Core.ResolutionSelector;
using Size = Android.Util.Size;

namespace FwAssist.App.Android;

/// <summary>
/// The QR scanner of the Dokumente helper: the back camera's picture over the whole screen, and every
/// frame's luminance handed to <see cref="QrFrameDecoder"/> until one holds a code. Its text goes back
/// to MainActivity as the result, and the screen closes. The frames stay in memory: none is written,
/// logged or sent. The camera is bound to this Activity's lifecycle, so it runs only while the screen
/// is in front and is let go when it closes. Declared in AndroidManifest.xml, not exported.
/// </summary>
[Register("de/codeforfire/fwassist/ScanActivity")]
public sealed class ScanActivity : AppCompatActivity
{
    /// <summary>The intent extra that carries the code's text with <see cref="Result.Ok"/>.</summary>
    public const string ExtraText = "de.codeforfire.fwassist.scan.TEXT";

    /// <summary>The result when the device has no camera at all: scanning cannot work here.</summary>
    public const Result ResultNoCamera = Result.FirstUser;

    /// <summary>
    /// The result when the camera is there but would not open this time: held by another app, too many
    /// open, switched off by a policy, or failed. The next try may work.
    /// </summary>
    public const Result ResultCameraFailed = Result.FirstUser + 1;

    // The camera errors that end this try; CameraX recovers from the others by itself.
    private static readonly int[] FailingErrors =
    [
        CameraState.ErrorCameraInUse,
        CameraState.ErrorMaxCamerasInUse,
        CameraState.ErrorCameraDisabled,
        CameraState.ErrorCameraFatalError,
        CameraState.ErrorDoNotDisturbModeEnabled,
        CameraState.ErrorStreamConfig,
        CameraState.ErrorCameraRemoved,
    ];

    // Big enough to read a laminated code at arm's length, small enough to decode several times a second.
    private static readonly Size AnalysisSize = new(1280, 720);

    private readonly FrameAnalyzer _analyzer;
    private IExecutorService? _analysis;
    private IExecutor? _main;
    private ProcessCameraProvider? _provider;
    private Preview? _previewUseCase;
    private ImageAnalysis? _analysisUseCase;
    private TexturePreview? _preview;

    public ScanActivity()
    {
        _analyzer = new FrameAnalyzer(this);
    }

    protected override void OnCreate(global::Android.OS.Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // The bars are always dark: force light icons, or a phone in light mode draws them dark on dark.
        EdgeToEdge.Enable(this, SystemBarStyle.Dark((int)Color.Transparent), SystemBarStyle.Dark((int)Color.Transparent));
        SetContentView(Resource.Layout.scan);
        SetResult(Result.Canceled);

        var root = FindViewById(Resource.Id.scan_root);
        var top = FindViewById(Resource.Id.scan_top);
        var bottom = FindViewById(Resource.Id.scan_bottom);
        if (root is not null && top is not null && bottom is not null)
        {
            ViewCompat.SetOnApplyWindowInsetsListener(root, new BarInsets(top, bottom));
        }

        FindViewById(Resource.Id.scan_back)?.SetOnClickListener(new Click(Finish));
        FindViewById(Resource.Id.scan_cancel)?.SetOnClickListener(new Click(Finish));

        if (FindViewById<TextureView>(Resource.Id.scan_preview) is not { } texture
            || ContextCompat.GetMainExecutor(this) is not { } main
            || ProcessCameraProvider.GetInstance(this) is not { } future)
        {
            FinishWith(ResultCameraFailed);
            return;
        }

        _main = main;
        _preview = new TexturePreview(texture, main);
        _analysis = Executors.NewSingleThreadExecutor();
        future.AddListener(new Runnable(() => Bind(future)), main);
    }

    protected override void OnDestroy()
    {
        // The lifecycle already detached the camera at ON_STOP. Unbind only this screen's own use cases:
        // UnbindAll would also take the camera from a scanner opened right after this one. Shutdown
        // still runs a frame already queued for the analyzer; Found's IsFinishing/IsDestroyed guard is
        // what makes such a late frame harmless.
        if (_provider is { } provider && _previewUseCase is { } preview && _analysisUseCase is { } analysis)
        {
            provider.Unbind(preview, analysis);
        }

        _previewUseCase?.Dispose();
        _previewUseCase = null;
        _analysisUseCase?.Dispose();
        _analysisUseCase = null;
        _analysis?.Shutdown();
        _analysis?.Dispose();
        _analysis = null;
        base.OnDestroy();
    }

    // Called on the analysis thread with the first code read; the rest of the frames are dropped.
    private void Found(string text) =>
        RunOnUiThread(() =>
        {
            if (IsFinishing || IsDestroyed)
            {
                return;
            }

            using var data = new Intent();
            data.PutExtra(ExtraText, text);
            SetResult(Result.Ok, data);
            Finish();
        });

    private void FinishWith(Result result)
    {
        if (IsFinishing || IsDestroyed)
        {
            return;
        }

        SetResult(result);
        Finish();
    }

    // The camera's state while it runs: an error that ends this try closes the screen with its result
    // instead of leaving a black picture, such as a camera another app holds.
    private void OnCameraState(CameraState? state)
    {
        if (state?.Error is { } error && FailingErrors.Contains(error.Code))
        {
            FinishWith(ResultCameraFailed);
        }
    }

    [SuppressMessage("Design", "CA1031", Justification = "A camera that is busy or refuses the use cases ends the screen with ResultCameraFailed, which the Dokumente helper shows as its German message and lets the member try again.")]
    private void Bind(Google.Common.Util.Concurrent.IListenableFuture future)
    {
        if (IsFinishing || IsDestroyed || _preview is not { } preview || _analysis is not { } analysis || _main is not { } main)
        {
            return;
        }

        try
        {
            if (future.Get().JavaCast<ProcessCameraProvider>() is not { } provider)
            {
                FinishWith(ResultCameraFailed);
                return;
            }

            if (Camera(provider) is not { } camera)
            {
                FinishWith(ResultNoCamera);
                return;
            }

            using var strategy = new CameraResolution.ResolutionStrategy(AnalysisSize, CameraResolution.ResolutionStrategy.FallbackRuleClosestHigherThenLower);
            using var resolutionBuilder = new CameraResolution.ResolutionSelector.Builder();
            using var previewBuilder = new Preview.Builder();
            using var analysisBuilder = new ImageAnalysis.Builder();
            using var resolution = resolutionBuilder.SetResolutionStrategy(strategy)?.Build();
            var previewUseCase = previewBuilder.Build();
            var analysisUseCase = analysisBuilder
                .SetBackpressureStrategy(ImageAnalysis.StrategyKeepOnlyLatest)?
                .SetOutputImageFormat(ImageAnalysis.OutputImageFormatYuv420888)?
                .SetResolutionSelector(resolution)?
                .Build();
            _previewUseCase = previewUseCase;
            _analysisUseCase = analysisUseCase;
            if (resolution is null || previewUseCase is null || analysisUseCase is null)
            {
                FinishWith(ResultCameraFailed);
                return;
            }

            previewUseCase.SetSurfaceProvider(main, preview);
            analysisUseCase.SetAnalyzer(analysis, _analyzer);

            _provider = provider;
            using var bound = provider.BindToLifecycle(this, camera, previewUseCase, analysisUseCase);
            bound?.CameraInfo?.CameraState?.Observe(this, new StateObserver(OnCameraState));
        }
        catch (Exception)
        {
            FinishWith(ResultCameraFailed);
        }
    }

    // The back camera, or a tablet's only one at the front; null without either.
    private static CameraSelector? Camera(ProcessCameraProvider provider)
    {
        if (CameraSelector.DefaultBackCamera is { } back && provider.HasCamera(back))
        {
            return back;
        }

        return CameraSelector.DefaultFrontCamera is { } front && provider.HasCamera(front) ? front : null;
    }

    /// <summary>
    /// Reads one frame's Y plane. Runs on the analysis thread; the frame is closed whatever happens,
    /// or CameraX sends no next one.
    /// </summary>
    private sealed class FrameAnalyzer(ScanActivity activity) : Java.Lang.Object, ImageAnalysis.IAnalyzer
    {
        // One copy of the plane, reused from frame to frame; only the analysis thread touches it.
        private byte[] _plane = [];
        private int _found;

        [SuppressMessage("Design", "CA1031", Justification = "A frame that cannot be read is skipped: the next one is tried, and ABBRECHEN is always there.")]
        public void Analyze(IImageProxy? p0)
        {
            if (p0 is not { } image)
            {
                return;
            }

            // Close hands the frame back to CameraX; the using only frees this side's JNI reference.
            using (image)
            {
                try
                {
                    if (Volatile.Read(ref _found) == 0 && TryRead(image, out var text) && Interlocked.Exchange(ref _found, 1) == 0)
                    {
                        activity.Found(text);
                    }
                }
                catch (Exception)
                {
                    // Skipped, as the justification says: a frame without a readable code.
                }
                finally
                {
                    image.Close();
                }
            }
        }

        private bool TryRead(IImageProxy image, [NotNullWhen(true)] out string? text)
        {
            text = null;
            if (image.GetPlanes() is not [{ } y, ..])
            {
                return false;
            }

            using (y)
            using (var buffer = y.Buffer)
            {
                return buffer is not null && TryRead(image, y.RowStride, buffer, out text);
            }
        }

        private bool TryRead(IImageProxy image, int rowStride, Java.Nio.ByteBuffer buffer, [NotNullWhen(true)] out string? text)
        {
            text = null;
            var length = buffer.Remaining();
            var address = buffer.GetDirectBufferAddress();
            if (length <= 0 || address == nint.Zero)
            {
                return false;
            }

            if (_plane.Length < length)
            {
                _plane = new byte[length];
            }

            Marshal.Copy(address + buffer.Position(), _plane, 0, length);
            return QrFrameDecoder.TryDecode(_plane.AsSpan(0, length), image.Width, image.Height, rowStride, out text);
        }
    }

    /// <summary>
    /// Feeds the camera's preview into a TextureView, centre-cropped to fill it. The view stretches the
    /// buffer to its own size, so <see cref="Fit"/> undoes the stretch, turns the picture for a screen
    /// that is not in its natural orientation and scales it until it covers the view.
    /// </summary>
    private sealed class TexturePreview : Java.Lang.Object, Preview.ISurfaceProvider, TextureView.ISurfaceTextureListener, SurfaceRequest.ITransformationInfoListener
    {
        private readonly TextureView _view;
        private readonly IExecutor _main;
        private SurfaceRequest? _pending;
        private Size? _resolution;
        private SurfaceRequest.TransformationInfo? _info;
        private bool _surfaceInUse;

        public TexturePreview(TextureView view, IExecutor main)
        {
            _view = view;
            _main = main;
            _view.SurfaceTextureListener = this;
        }

        public void OnSurfaceRequested(SurfaceRequest? p0)
        {
            if (p0 is not { } request)
            {
                return;
            }

            _ = _pending?.WillNotProvideSurface();
            _pending = request;
            request.SetTransformationInfoListener(_main, this);
            if (_view.SurfaceTexture is { } texture)
            {
                Provide(texture);
            }
        }

        public void OnTransformationInfoUpdate(SurfaceRequest.TransformationInfo? p0)
        {
            _info = p0;
            Fit();
        }

        public void OnSurfaceTextureAvailable(SurfaceTexture surface, int width, int height)
        {
            if (_pending is not null)
            {
                Provide(surface);
            }

            Fit();
        }

        public void OnSurfaceTextureSizeChanged(SurfaceTexture surface, int width, int height) => Fit();

        // While the camera still draws into it, the texture is released only once CameraX says it is done.
        public bool OnSurfaceTextureDestroyed(SurfaceTexture surface) => !_surfaceInUse;

        public void OnSurfaceTextureUpdated(SurfaceTexture surface)
        {
            // Nothing to do: a new picture changes neither the buffer's size nor the view's.
        }

        private void Provide(SurfaceTexture texture)
        {
            if (_pending is not { } request)
            {
                return;
            }

            _pending = null;
            if (request.Resolution is not { } size)
            {
                _ = request.WillNotProvideSurface();
                return;
            }

            texture.SetDefaultBufferSize(size.Width, size.Height);
            var surface = new Surface(texture);
            _resolution = size;
            _surfaceInUse = true;
            request.ProvideSurface(surface, _main, new Released(() =>
            {
                _surfaceInUse = false;
                surface.Release();

                // The view has let go of this texture (OnSurfaceTextureDestroyed said not to release it yet).
                if (_view.SurfaceTexture is not { } current || !current.Equals(texture))
                {
                    texture.Release();
                }
            }));
            Fit();
        }

        // The one place the picture is placed in the view.
        private void Fit()
        {
            if (_resolution is not { } size || _info is not { } info || _view.Width == 0 || _view.Height == 0)
            {
                return;
            }

            float viewWidth = _view.Width;
            float viewHeight = _view.Height;
            var display = DisplayDegrees(info.TargetRotation);

            // With the camera's own transform the texture already turns the buffer upright for the
            // screen's natural orientation; only the screen's own turn is left. Without it, all of it.
            var sensorTurned = info.HasCameraTransform && (info.RotationDegrees + display) % 180 != 0;
            var turn = info.HasCameraTransform ? -display : info.RotationDegrees;
            float contentWidth = sensorTurned ? size.Height : size.Width;
            float contentHeight = sensorTurned ? size.Width : size.Height;
            var shownTurned = Math.Abs(turn) % 180 != 0;
            var shownWidth = shownTurned ? contentHeight : contentWidth;
            var shownHeight = shownTurned ? contentWidth : contentHeight;
            var cover = Math.Max(viewWidth / shownWidth, viewHeight / shownHeight);

            using var matrix = new Matrix();
            matrix.SetScale(contentWidth / viewWidth, contentHeight / viewHeight, viewWidth / 2, viewHeight / 2);
            matrix.PostRotate(turn, viewWidth / 2, viewHeight / 2);
            matrix.PostScale(cover, cover, viewWidth / 2, viewHeight / 2);
            _view.SetTransform(matrix);
        }

        private static int DisplayDegrees(int rotation) => rotation switch
        {
            (int)SurfaceOrientation.Rotation90 => 90,
            (int)SurfaceOrientation.Rotation180 => 180,
            (int)SurfaceOrientation.Rotation270 => 270,
            _ => 0,
        };
    }

    // Pads the title bar and the bottom bar by the status and navigation bars they lie under.
    private sealed class BarInsets(View top, View bottom) : Java.Lang.Object, IOnApplyWindowInsetsListener
    {
        private readonly int _topPadding = top.PaddingTop;
        private readonly int _bottomPadding = bottom.PaddingBottom;
        private readonly (int Left, int Right) _topSides = (top.PaddingLeft, top.PaddingRight);
        private readonly (int Left, int Right) _bottomSides = (bottom.PaddingLeft, bottom.PaddingRight);

        public WindowInsetsCompat? OnApplyWindowInsets(View? v, WindowInsetsCompat? insets)
        {
            if (insets?.GetInsets(WindowInsetsCompat.Type.SystemBars() | WindowInsetsCompat.Type.DisplayCutout()) is not { } bars)
            {
                return insets;
            }

            using (bars)
            {
                top.SetPadding(_topSides.Left + bars.Left, _topPadding + bars.Top, _topSides.Right + bars.Right, top.PaddingBottom);
                bottom.SetPadding(_bottomSides.Left + bars.Left, bottom.PaddingTop, _bottomSides.Right + bars.Right, _bottomPadding + bars.Bottom);
            }

            return insets;
        }
    }

    private sealed class StateObserver(Action<CameraState?> changed) : Java.Lang.Object, AndroidX.Lifecycle.IObserver
    {
        public void OnChanged(Java.Lang.Object? value) => changed(value?.JavaCast<CameraState>());
    }

    private sealed class Click(Action action) : Java.Lang.Object, View.IOnClickListener
    {
        public void OnClick(View? v) => action();
    }

    private sealed class Runnable(Action action) : Java.Lang.Object, Java.Lang.IRunnable
    {
        public void Run() => action();
    }

    private sealed class Released(Action action) : Java.Lang.Object, AndroidX.Core.Util.IConsumer
    {
        public void Accept(Java.Lang.Object? t) => action();
    }
}
