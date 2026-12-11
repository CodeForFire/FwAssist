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

    /// <summary>The result when no camera can be opened: none on the device, or binding it failed.</summary>
    public const Result ResultNoCamera = Result.FirstUser;

    // Big enough to read a laminated code at arm's length, small enough to decode several times a second.
    private static readonly Size AnalysisSize = new(1280, 720);

    private readonly FrameAnalyzer _analyzer;
    private IExecutorService? _analysis;
    private IExecutor? _main;
    private ProcessCameraProvider? _provider;
    private TexturePreview? _preview;

    public ScanActivity()
    {
        _analyzer = new FrameAnalyzer(this);
    }

    protected override void OnCreate(global::Android.OS.Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        EdgeToEdge.Enable(this);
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

        if (FindViewById<TextureView>(Resource.Id.scan_preview) is not { } texture)
        {
            FinishNoCamera();
            return;
        }

        if (ContextCompat.GetMainExecutor(this) is not { } main || ProcessCameraProvider.GetInstance(this) is not { } future)
        {
            FinishNoCamera();
            return;
        }

        _main = main;
        _preview = new TexturePreview(texture, main);
        _analysis = Executors.NewSingleThreadExecutor();
        future.AddListener(new Runnable(() => Bind(future)), main);
    }

    protected override void OnDestroy()
    {
        // The lifecycle unbinds the use cases on its own; this also stops a frame still queued.
        _provider?.UnbindAll();
        _analysis?.Shutdown();
        _analysis?.Dispose();
        _analysis = null;
        base.OnDestroy();
    }

    // Called on the analysis thread with the first code read; the rest of the frames are dropped.
    private void Found(string text) =>
        RunOnUiThread(() =>
        {
            if (IsFinishing)
            {
                return;
            }

            using var data = new Intent();
            data.PutExtra(ExtraText, text);
            SetResult(Result.Ok, data);
            Finish();
        });

    private void FinishNoCamera()
    {
        SetResult(ResultNoCamera);
        Finish();
    }

    [SuppressMessage("Design", "CA1031", Justification = "A camera that is missing, busy or refuses the use cases ends the screen with ResultNoCamera, which the Dokumente helper shows as its German message.")]
    private void Bind(Google.Common.Util.Concurrent.IListenableFuture future)
    {
        if (IsFinishing || IsDestroyed || _preview is not { } preview || _analysis is not { } analysis || _main is not { } main)
        {
            return;
        }

        try
        {
            var provider = future.Get().JavaCast<ProcessCameraProvider>();
            if (provider is null || Camera(provider) is not { } camera)
            {
                FinishNoCamera();
                return;
            }

            using var strategy = new CameraResolution.ResolutionStrategy(AnalysisSize, CameraResolution.ResolutionStrategy.FallbackRuleClosestHigherThenLower);
            using var resolutionBuilder = new CameraResolution.ResolutionSelector.Builder();
            using var previewBuilder = new Preview.Builder();
            using var analysisBuilder = new ImageAnalysis.Builder();
            using var resolution = resolutionBuilder.SetResolutionStrategy(strategy)?.Build();
            using var previewUseCase = previewBuilder.Build();
            using var analysisUseCase = analysisBuilder
                .SetBackpressureStrategy(ImageAnalysis.StrategyKeepOnlyLatest)?
                .SetOutputImageFormat(ImageAnalysis.OutputImageFormatYuv420888)?
                .SetResolutionSelector(resolution)?
                .Build();
            if (resolution is null || previewUseCase is null || analysisUseCase is null)
            {
                FinishNoCamera();
                return;
            }

            previewUseCase.SetSurfaceProvider(main, preview);
            analysisUseCase.SetAnalyzer(analysis, _analyzer);

            provider.UnbindAll();
            provider.BindToLifecycle(this, camera, previewUseCase, analysisUseCase);
            _provider = provider;
        }
        catch (Exception)
        {
            FinishNoCamera();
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
                if (!_view.IsAvailable)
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

        public WindowInsetsCompat? OnApplyWindowInsets(View? v, WindowInsetsCompat? insets)
        {
            if (insets?.GetInsets(WindowInsetsCompat.Type.SystemBars() | WindowInsetsCompat.Type.DisplayCutout()) is not { } bars)
            {
                return insets;
            }

            using (bars)
            {
                top.SetPadding(top.PaddingLeft, _topPadding + bars.Top, top.PaddingRight, top.PaddingBottom);
                bottom.SetPadding(bottom.PaddingLeft, bottom.PaddingTop, bottom.PaddingRight, _bottomPadding + bars.Bottom);
            }

            return insets;
        }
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
