// Controls/D3DImagePlayer.cs
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using D3DSdkDemo.Services;

namespace D3DSdkDemo.Controls
{
    /// <summary>
    /// 基于 D3DImage 的视频播放控件
    /// </summary>
    public class D3DImagePlayer : Image, IDisposable
    {
        private D3DImage _d3dImage;
        private CorePlayer _player;
        private IntPtr _currentSurface;
        private int _surfaceWidth;
        private int _surfaceHeight;
        private bool _disposed;
        private readonly object _surfaceLock = new object();

        #region 依赖属性

        public static readonly DependencyProperty UrlProperty =
            DependencyProperty.Register(nameof(Url), typeof(string), typeof(D3DImagePlayer),
                new PropertyMetadata(null));

        public static readonly DependencyProperty TransportProperty =
            DependencyProperty.Register(nameof(Transport), typeof(string), typeof(D3DImagePlayer),
                new PropertyMetadata("tcp"));

        public static readonly DependencyProperty AutoPlayProperty =
            DependencyProperty.Register(nameof(AutoPlay), typeof(bool), typeof(D3DImagePlayer),
                new PropertyMetadata(false));

        public static readonly DependencyProperty IsPlayingProperty =
            DependencyProperty.Register(nameof(IsPlaying), typeof(bool), typeof(D3DImagePlayer),
                new PropertyMetadata(false));

        public static readonly DependencyProperty FpsProperty =
            DependencyProperty.Register(nameof(Fps), typeof(int), typeof(D3DImagePlayer),
                new PropertyMetadata(0));

        /// <summary>
        /// 流 URL
        /// </summary>
        public string Url
        {
            get => (string)GetValue(UrlProperty);
            set => SetValue(UrlProperty, value);
        }

        /// <summary>
        /// 传输协议（tcp/udp）
        /// </summary>
        public string Transport
        {
            get => (string)GetValue(TransportProperty);
            set => SetValue(TransportProperty, value);
        }

        /// <summary>
        /// 自动播放
        /// </summary>
        public bool AutoPlay
        {
            get => (bool)GetValue(AutoPlayProperty);
            set => SetValue(AutoPlayProperty, value);
        }

        /// <summary>
        /// 是否正在播放
        /// </summary>
        public bool IsPlaying
        {
            get => (bool)GetValue(IsPlayingProperty);
            private set => SetValue(IsPlayingProperty, value);
        }

        /// <summary>
        /// 当前帧率
        /// </summary>
        public int Fps
        {
            get => (int)GetValue(FpsProperty);
            private set => SetValue(FpsProperty, value);
        }

        #endregion

        #region 事件

        /// <summary>
        /// 播放状态变化
        /// </summary>
        public event EventHandler<CorePlayerState> StateChanged;

        /// <summary>
        /// 发生错误
        /// </summary>
        public event EventHandler<string> Error;

        #endregion

        /// <summary>
        /// 内部播放器实例
        /// </summary>
        public CorePlayer Player => _player;

        public D3DImagePlayer()
        {
            InitializeD3DImage();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            // 调试日志
            Loaded += (s, e) =>
            {
                System.Diagnostics.Debug.WriteLine($"[D3DImagePlayer] Loaded: {ActualWidth} x {ActualHeight}");
            };
            SizeChanged += (s, e) =>
            {
                System.Diagnostics.Debug.WriteLine($"[D3DImagePlayer] SizeChanged: {e.NewSize.Width} x {e.NewSize.Height}");
            };
        }

        private void InitializeD3DImage()
        {
            _d3dImage = new D3DImage();
            _d3dImage.IsFrontBufferAvailableChanged += OnIsFrontBufferAvailableChanged;
            Source = _d3dImage;
            Stretch = Stretch.Uniform;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine($"[D3DImagePlayer] Loaded: {ActualWidth} x {ActualHeight}");
            if (AutoPlay && !string.IsNullOrEmpty(Url))
            {
                Play(Url);
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            Stop();
        }

        private void OnIsFrontBufferAvailableChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_d3dImage.IsFrontBufferAvailable)
            {
                // 前缓冲恢复可用，重新设置后缓冲
                if (_currentSurface != IntPtr.Zero)
                {
                    SetBackBuffer(_currentSurface, _surfaceWidth, _surfaceHeight);
                }
            }
        }

        #region 播放控制

        /// <summary>
        /// 开始播放
        /// </summary>
        public bool Play(string url = null)
        {
            if (_disposed) return false;

            url = url ?? Url;
            if (string.IsNullOrEmpty(url))
            {
                RaiseError("URL is empty");
                return false;
            }

            try
            {
                // 创建播放器
                if (_player == null)
                {
                    _player = CoreSdkManager.Instance.CreatePlayer();
                    if (_player == null)
                    {
                        RaiseError("Failed to create player: " + CoreSdkManager.Instance.GetLastError());
                        return false;
                    }

                    // 绑定事件
                    _player.StateChanged += OnPlayerStateChanged;
                    _player.SharedTextureReady += OnSharedTextureReady;
                    _player.EnableSharedTexture();
                }

                // 如果正在播放，先停止
                if (_player.IsPlaying)
                {
                    _player.Stop();
                }

                // 共享纹理模式不需要 HWND
                if (!_player.OpenUrl(url, Transport))
                {
                    RaiseError("Failed to open URL: " + CoreSdkManager.Instance.GetLastError());
                    return false;
                }

                if (!_player.Play())
                {
                    RaiseError("Failed to start playback: " + CoreSdkManager.Instance.GetLastError());
                    return false;
                }

                Url = url;
                return true;
            }
            catch (Exception ex)
            {
                RaiseError(ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 暂停播放
        /// </summary>
        public void Pause()
        {
            _player?.Pause();
        }

        /// <summary>
        /// 恢复播放
        /// </summary>
        public void Resume()
        {
            _player?.Play();
        }

        /// <summary>
        /// 停止播放
        /// </summary>
        public void Stop()
        {
            _player?.Stop();
            ReleaseSurface();
            ClearBackBuffer();
        }

        /// <summary>
        /// 截图
        /// </summary>
        public bool CaptureSnapshot(string filePath, CoreImageFormat format = CoreImageFormat.JPEG, int quality = 90)
        {
            return _player?.CaptureSnapshot(filePath, format, quality) ?? false;
        }

        /// <summary>
        /// 开始录制
        /// </summary>
        public bool StartRecording(string filePath, CoreVideoFormat format = CoreVideoFormat.MP4)
        {
            return _player?.StartRecording(filePath, format) ?? false;
        }

        /// <summary>
        /// 停止录制
        /// </summary>
        public bool StopRecording()
        {
            return _player?.StopRecording() ?? false;
        }

        /// <summary>
        /// 获取统计信息
        /// </summary>
        public bool GetStatistics(out CoreStreamStatistics stats)
        {
            stats = default;
            return _player?.GetStatistics(out stats) ?? false;
        }

        #endregion

        #region 回调处理

        private void OnPlayerStateChanged(CorePlayer player, CorePlayerState state)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                IsPlaying = state == CorePlayerState.Playing;
                StateChanged?.Invoke(this, state);
            }));
        }

        private void OnSharedTextureReady(CorePlayer player, IntPtr sharedHandle, int width, int height, ulong timestamp)
        {
            if (_disposed || sharedHandle == IntPtr.Zero) return;

            // 检查尺寸是否变化
            bool sizeChanged = width != _surfaceWidth || height != _surfaceHeight;

            lock (_surfaceLock)
            {
                if (sizeChanged)
                {
                    // 释放旧 Surface
                    ReleaseSurfaceInternal();

                    // 创建新 D3D9 Surface
                    _currentSurface = CoreSdkManager.Instance.CreateD3D9Surface(sharedHandle, width, height);
                    if (_currentSurface == IntPtr.Zero)
                    {
                        return;
                    }

                    _surfaceWidth = width;
                    _surfaceHeight = height;
                }
            }

            // UI 线程更新 D3DImage
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_disposed) return;

                lock (_surfaceLock)
                {
                    if (_currentSurface == IntPtr.Zero) return;

                    if (sizeChanged)
                    {
                        SetBackBuffer(_currentSurface, _surfaceWidth, _surfaceHeight);
                    }

                    InvalidateD3DImage();
                }
            }));
        }

        #endregion

        #region D3DImage 操作

        private void SetBackBuffer(IntPtr surface, int width, int height)
        {
            if (!_d3dImage.IsFrontBufferAvailable) return;

            try
            {
                _d3dImage.Lock();
                _d3dImage.SetBackBuffer(D3DResourceType.IDirect3DSurface9, surface);
                _d3dImage.Unlock();
            }
            catch (Exception)
            {
                // D3D 设备丢失等异常
            }
        }

        private void InvalidateD3DImage()
        {
            if (!_d3dImage.IsFrontBufferAvailable) return;
            if (_surfaceWidth <= 0 || _surfaceHeight <= 0) return;

            try
            {
                _d3dImage.Lock();
                _d3dImage.AddDirtyRect(new Int32Rect(0, 0, _surfaceWidth, _surfaceHeight));
                _d3dImage.Unlock();
            }
            catch (Exception)
            {
                // D3D 设备丢失等异常
            }
        }

        private void ClearBackBuffer()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    _d3dImage.Lock();
                    _d3dImage.SetBackBuffer(D3DResourceType.IDirect3DSurface9, IntPtr.Zero);
                    _d3dImage.Unlock();
                }
                catch (Exception)
                {
                }
            }));
        }

        #endregion

        #region Surface 管理

        private void ReleaseSurface()
        {
            lock (_surfaceLock)
            {
                ReleaseSurfaceInternal();
            }
        }

        private void ReleaseSurfaceInternal()
        {
            if (_currentSurface != IntPtr.Zero)
            {
                CoreSdkManager.Instance.ReleaseD3D9Surface(_currentSurface);
                _currentSurface = IntPtr.Zero;
                _surfaceWidth = 0;
                _surfaceHeight = 0;
            }
        }

        #endregion

        #region 错误处理

        private void RaiseError(string message)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                Error?.Invoke(this, message);
            }));
        }

        #endregion

        #region IDisposable

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            _disposed = true;

            if (disposing)
            {
                Loaded -= OnLoaded;
                Unloaded -= OnUnloaded;

                if (_d3dImage != null)
                {
                    _d3dImage.IsFrontBufferAvailableChanged -= OnIsFrontBufferAvailableChanged;
                }
            }

            // 停止播放
            if (_player != null)
            {
                _player.StateChanged -= OnPlayerStateChanged;
                _player.SharedTextureReady -= OnSharedTextureReady;
                _player.Stop();
                CoreSdkManager.Instance.DestroyPlayer(_player);
                _player = null;
            }

            ReleaseSurface();
        }

        ~D3DImagePlayer()
        {
            Dispose(false);
        }

        #endregion
    }
}