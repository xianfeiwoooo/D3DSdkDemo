using System;
using System.Runtime.InteropServices;

namespace D3DSdkDemo.Services
{
    /// <summary>
    /// 播放器实例封装
    /// </summary>
    public class CorePlayer : IDisposable
    {
        private IntPtr _handle;
        private bool _disposed;

        // 保持委托引用防止 GC 回收
        private CorePlayerStateCallback _stateCallback;
        private CoreFrameCallback _frameCallback;
        private CoreSharedTextureCallback _sharedTextureCallback;

        /// <summary>
        /// 原生句柄
        /// </summary>
        public IntPtr Handle => _handle;

        /// <summary>
        /// 是否有效
        /// </summary>
        public bool IsValid => _handle != IntPtr.Zero && !_disposed;

        /// <summary>
        /// 播放器 ID（用于多屏管理）
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// 当前播放的 URL
        /// </summary>
        public string CurrentUrl { get; private set; }

        /// <summary>
        /// 是否正在播放
        /// </summary>
        public bool IsPlaying => IsValid && CoreSdkNative.CorePlayer_IsPlaying(_handle) == 1;

        /// <summary>
        /// 是否暂停
        /// </summary>
        public bool IsPaused => IsValid && CoreSdkNative.CorePlayer_IsPaused(_handle) == 1;

        /// <summary>
        /// 是否正在录制
        /// </summary>
        public bool IsRecording => IsValid && CoreSdkNative.CorePlayer_IsRecording(_handle) == 1;

        /// <summary>
        /// 是否可跳转
        /// </summary>
        public bool IsSeekable => IsValid && CoreSdkNative.CorePlayer_IsSeekable(_handle) == 1;

        /// <summary>
        /// 总时长（毫秒）
        /// </summary>
        public long Duration => IsValid ? CoreSdkNative.CorePlayer_GetDuration(_handle) : 0;

        /// <summary>
        /// 当前位置（毫秒）
        /// </summary>
        public long Position => IsValid ? CoreSdkNative.CorePlayer_GetPosition(_handle) : 0;

        /// <summary>
        /// 当前倍速
        /// </summary>
        public CorePlaybackSpeed PlaybackSpeed
        {
            get => IsValid ? (CorePlaybackSpeed)CoreSdkNative.CorePlayer_GetPlaybackSpeed(_handle) : CorePlaybackSpeed.Speed1X;
            set { if (IsValid) CoreSdkNative.CorePlayer_SetPlaybackSpeed(_handle, (int)value); }
        }

        #region 事件

        /// <summary>
        /// 状态变化事件（供上层订阅）
        /// </summary>
        public event Action<CorePlayer, CorePlayerState> StateChanged;

        /// <summary>
        /// 帧渲染事件
        /// </summary>
        public event Action<CorePlayer, int, int, ulong> FrameRendered;

        /// <summary>
        /// 共享纹理就绪事件
        /// </summary>
        public event Action<CorePlayer, IntPtr, int, int, ulong> SharedTextureReady;

        #endregion

        /// <summary>
        /// 创建播放器实例
        /// </summary>
        internal CorePlayer(IntPtr handle, string id)
        {
            _handle = handle;
            Id = id;
            SetupCallbacks();
        }

        private void SetupCallbacks()
        {
            // 状态回调
            _stateCallback = OnStateChanged;
            CoreSdkNative.CorePlayer_SetStateCallback(_handle, _stateCallback, IntPtr.Zero);

            // 帧回调
            _frameCallback = OnFrameRendered;
            CoreSdkNative.CorePlayer_SetFrameCallback(_handle, _frameCallback, IntPtr.Zero);
        }

        #region 回调处理

        private void OnStateChanged(IntPtr player, int state, IntPtr userData)
        {
            // 通知事件订阅者
            StateChanged?.Invoke(this, (CorePlayerState)state);
        }

        private void OnFrameRendered(IntPtr player, int width, int height, ulong timestamp, IntPtr userData)
        {
            FrameRendered?.Invoke(this, width, height, timestamp);
        }

        private void OnSharedTextureReady(IntPtr player, IntPtr sharedHandle, int width, int height, ulong timestamp, IntPtr userData)
        {
            SharedTextureReady?.Invoke(this, sharedHandle, width, height, timestamp);
        }

        #endregion

        #region 流操作

        /// <summary>
        /// 打开 URL 流
        /// </summary>
        public bool OpenUrl(string url, string transport = "tcp")
        {
            if (!IsValid) return false;

            var result = CoreSdkNative.CorePlayer_OpenURLEx(_handle, url, transport) == 1;
            if (result) CurrentUrl = url;
            return result;
        }

        /// <summary>
        /// 打开 RTP 流（被动模式）
        /// </summary>
        public bool OpenRtp(ref CoreRTPConfig config, IntPtr hwnd)
        {
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_OpenRTP(_handle, ref config, hwnd) == 1;
        }

        /// <summary>
        /// 打开 RTP 流（主动模式）
        /// </summary>
        public bool OpenRtpActive(string serverHost, int serverPort, int localPort, IntPtr hwnd, string transport, CoreVideoCodec codec)
        {
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_OpenRTPActive(_handle, serverHost, serverPort, localPort, hwnd, transport, (int)codec) == 1;
        }

        #endregion

        #region 播放控制

        public bool Play()
        {
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_Play(_handle) == 1;
        }

        public void Pause()
        {
            if (IsValid) CoreSdkNative.CorePlayer_Pause(_handle);
        }

        public void Stop()
        {
            if (IsValid)
            {
                CoreSdkNative.CorePlayer_Stop(_handle);
                CurrentUrl = null;
            }
        }

        public bool Seek(long timestampMs)
        {
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_Seek(_handle, timestampMs) == 1;
        }

        public bool StepFrame()
        {
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_StepFrame(_handle) == 1;
        }

        #endregion

        #region 窗口

        public void ResizeWindow(int width, int height)
        {
            if (IsValid) CoreSdkNative.CorePlayer_ResizeWindow(_handle, width, height);
        }

        #endregion

        #region 截图 / 录制

        public bool CaptureSnapshot(string filePath, CoreImageFormat format = CoreImageFormat.JPEG, int quality = 90)
        {
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_CaptureSnapshot(_handle, filePath, (int)format, quality) == 1;
        }

        public bool StartRecording(string filePath, CoreVideoFormat format = CoreVideoFormat.MP4)
        {
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_StartRecording(_handle, filePath, (int)format, IntPtr.Zero) == 1;
        }

        public bool StartRecording(string filePath, CoreVideoFormat format, ref CoreRecordConfig config)
        {
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_StartRecording(_handle, filePath, (int)format, ref config) == 1;
        }

        public bool StopRecording()
        {
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_StopRecording(_handle) == 1;
        }

        #endregion

        #region 信息获取

        public bool GetStreamInfo(out CoreStreamInfo info)
        {
            info = default;
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_GetStreamInfo(_handle, out info) == 1;
        }

        public bool GetStatistics(out CoreStreamStatistics stats)
        {
            stats = default;
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_GetStatistics(_handle, out stats) == 1;
        }

        public void ResetStatistics()
        {
            if (IsValid) CoreSdkNative.CorePlayer_ResetStatistics(_handle);
        }

        public bool GetRecordStatistics(out CoreRecordStatistics stats)
        {
            stats = default;
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_GetRecordStatistics(_handle, out stats) == 1;
        }

        public bool GetPlaybackState(out CorePlaybackState state)
        {
            state = default;
            if (!IsValid) return false;
            return CoreSdkNative.CorePlayer_GetPlaybackState(_handle, out state) == 1;
        }

        #endregion

        #region 共享纹理

        /// <summary>
        /// 启用共享纹理模式
        /// </summary>
        public void EnableSharedTexture()
        {
            if (!IsValid) return;

            _sharedTextureCallback = OnSharedTextureReady;
            CoreSdkNative.CorePlayer_SetSharedTextureCallback(_handle, _sharedTextureCallback, IntPtr.Zero);
        }

        /// <summary>
        /// 禁用共享纹理模式
        /// </summary>
        public void DisableSharedTexture()
        {
            if (!IsValid) return;

            CoreSdkNative.CorePlayer_SetSharedTextureCallback(_handle, null, IntPtr.Zero);
            _sharedTextureCallback = null;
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

            if (_handle != IntPtr.Zero)
            {
                // 清除回调
                CoreSdkNative.CorePlayer_SetStateCallback(_handle, null, IntPtr.Zero);
                CoreSdkNative.CorePlayer_SetFrameCallback(_handle, null, IntPtr.Zero);
                CoreSdkNative.CorePlayer_SetSharedTextureCallback(_handle, null, IntPtr.Zero);

                CoreSdkNative.CorePlayer_Destroy(_handle);
                _handle = IntPtr.Zero;
            }

            _stateCallback = null;
            _frameCallback = null;
            _sharedTextureCallback = null;

            _disposed = true;
        }

        ~CorePlayer()
        {
            Dispose(false);
        }

        #endregion
    }
}