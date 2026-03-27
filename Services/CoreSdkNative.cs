using System;
using System.Runtime.InteropServices;

namespace D3DSdkDemo.Services
{
    #region 枚举

    public enum CoreVideoCodec
    {
        H264 = 0,
        H265 = 1,
        VP8 = 2,
        VP9 = 3,
        AV1 = 4
    }

    public enum CoreAudioCodec
    {
        AAC = 0,
        MP3 = 1,
        Opus = 2,
        G711A = 3,
        G711U = 4
    }

    public enum CoreRtpTransport
    {
        UDP = 0,
        TCP = 1
    }

    public enum CoreImageFormat
    {
        JPEG = 0,
        PNG = 1,
        BMP = 2
    }

    public enum CoreVideoFormat
    {
        MP4 = 0,
        AVI = 1,
        MKV = 2,
        FLV = 3
    }

    public enum CorePlaybackSpeed
    {
        Speed0_25X = 25,
        Speed0_5X = 50,
        Speed1X = 100,
        Speed2X = 200,
        Speed4X = 400,
        Speed8X = 800,
        Speed16X = 1600
    }

    public enum CoreLogLevel
    {
        Trace = 0,
        Debug = 1,
        Info = 2,
        Warn = 3,
        Error = 4,
        None = 5
    }

    public enum CorePlayerState
    {
        Stopped = 0,
        Playing = 1,
        Paused = 2,
        Error = 3
    }

    #endregion

    #region 结构体

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    public struct CoreSDKConfig
    {
        public uint RingBufferCapacity;
        public int RingBufferDropOnFull;
        public uint RingBufferWarningThreshold;

        public int TargetFps;
        public int EnableVSync;

        public int DecoderThreadCount;
        public int PreferHardwareDecode;

        public uint RecordQueueSize;

        public int NetworkTimeoutMs;
        public int ReconnectIntervalMs;
        public int EnableAutoReconnect;

        public int LogLevel;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public uint[] Reserved;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    public struct CorePlayerConfig
    {
        public uint RingBufferCapacity;
        public int TargetFps;
        public int DecoderThreadCount;
        public int PreferHardwareDecode;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
        public uint[] Reserved;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    public struct CoreStreamStatistics
    {
        public ulong TotalFrames;
        public ulong DroppedFrames;
        public ulong ReceivedPackets;
        public ulong DecodedFrames;
        public int CurrentFps;
        public int IsPlaying;
        public int IsHardwareDecoding;
        public int BufferUsagePercent;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    public struct CoreRTPConfig
    {
        public int TransportType;
        public int LocalPort;
        public IntPtr RemoteHost;  // const char*
        public int RemotePort;
        public int VideoCodec;
        public int VideoPayloadType;
        public int Width;
        public int Height;
        public int KeepAliveIntervalSec;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
        public int[] Reserved;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    public struct CoreStreamInfo
    {
        public int HasVideo;
        public int VideoCodec;
        public int VideoWidth;
        public int VideoHeight;
        public int VideoFps;
        public int HasAudio;
        public int AudioCodec;
        public int AudioSampleRate;
        public int AudioChannels;
        public int Reserved;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    public struct CoreRecordConfig
    {
        public int Width;
        public int Height;
        public int Fps;
        public int Bitrate;
        public int Quality;
        public int UseHardwareEncode;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public int[] Reserved;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    public struct CoreRecordStatistics
    {
        public ulong TotalFrames;
        public ulong DroppedFrames;
        public ulong FileSize;
        public double Duration;
        public int CurrentFps;
        public int State;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    public struct CorePlaybackState
    {
        public int Mode;
        public int Speed;
        public long DurationMs;
        public long PositionMs;
        public int Seekable;
        public int Seeking;
    }

    #endregion

    #region 委托

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    public delegate void CorePlayerStateCallback(IntPtr player, int state, IntPtr userData);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    public delegate void CoreFrameCallback(IntPtr player, int width, int height, ulong timestamp, IntPtr userData);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    public delegate void CoreSharedTextureCallback(IntPtr player, IntPtr sharedHandle, int width, int height, ulong timestamp, IntPtr userData);

    #endregion

    /// <summary>
    /// Core SDK P/Invoke 封装
    /// </summary>
    public static class CoreSdkNative
    {
        private const string DllName = @"NativeLibs\Core.dll";

        #region SDK 初始化

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CoreSDK_GetDefaultConfig(out CoreSDKConfig config);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CoreSDK_Initialize(ref CoreSDKConfig config);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CoreSDK_Initialize(IntPtr config);  // 传 NULL 用默认配置

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CoreSDK_InitializeRenderer(IntPtr mainWindowHandle);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CoreSDK_Cleanup();

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CoreSDK_GetVersion();

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CoreSDK_GetConfig(out CoreSDKConfig config);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CoreSDK_SetLogLevel(int level);

        #endregion

        #region 播放器管理

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CorePlayer_Create();

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CorePlayer_CreateWithConfig(ref CorePlayerConfig config);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CorePlayer_Destroy(IntPtr player);

        #endregion

        #region 打开流

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int CorePlayer_OpenURLEx(IntPtr player, string url, string transport);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int CorePlayer_OpenURL(
            IntPtr player,
            [MarshalAs(UnmanagedType.LPStr)] string url,
            int hwnd,
            [MarshalAs(UnmanagedType.LPStr)] string transport);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_OpenRTP(IntPtr player, ref CoreRTPConfig config, IntPtr hwnd);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int CorePlayer_OpenRTPActive(
            IntPtr player,
            [MarshalAs(UnmanagedType.LPStr)] string serverHost,
            int serverPort,
            int localPort,
            IntPtr hwnd,
            [MarshalAs(UnmanagedType.LPStr)] string transport,
            int videoCodec);

        #endregion

        #region 播放控制

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_Play(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CorePlayer_Pause(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CorePlayer_Stop(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_IsPlaying(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_IsPaused(IntPtr player);

        #endregion

        #region 流信息与统计

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_GetStreamInfo(IntPtr player, out CoreStreamInfo info);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_GetStatistics(IntPtr player, out CoreStreamStatistics stats);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CorePlayer_ResetStatistics(IntPtr player);

        #endregion

        #region 窗口管理

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CorePlayer_ResizeWindow(IntPtr player, int width, int height);

        #endregion

        #region 截图

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int CorePlayer_CaptureSnapshot(
            IntPtr player,
            [MarshalAs(UnmanagedType.LPStr)] string filePath,
            int format,
            int quality);

        #endregion

        #region 录制

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int CorePlayer_StartRecording(
            IntPtr player,
            [MarshalAs(UnmanagedType.LPStr)] string filePath,
            int format,
            ref CoreRecordConfig config);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int CorePlayer_StartRecording(
            IntPtr player,
            [MarshalAs(UnmanagedType.LPStr)] string filePath,
            int format,
            IntPtr config);  // 传 NULL 用默认配置

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_StopRecording(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_IsRecording(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_GetRecordStatistics(IntPtr player, out CoreRecordStatistics stats);

        #endregion

        #region 录像回放

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_Seek(IntPtr player, long timestampMs);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_SetPlaybackSpeed(IntPtr player, int speed);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_GetPlaybackSpeed(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern long CorePlayer_GetDuration(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern long CorePlayer_GetPosition(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_IsSeekable(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_GetPlaybackState(IntPtr player, out CorePlaybackState state);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CorePlayer_StepFrame(IntPtr player);

        #endregion

        #region 回调

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CorePlayer_SetStateCallback(IntPtr player, CorePlayerStateCallback callback, IntPtr userData);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CorePlayer_SetFrameCallback(IntPtr player, CoreFrameCallback callback, IntPtr userData);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CorePlayer_SetSharedTextureCallback(IntPtr player, CoreSharedTextureCallback callback, IntPtr userData);

        #endregion

        #region 共享纹理 / D3D9 互操作

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CoreSDK_InitializeSharedDevice();

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CoreSDK_GetSharedD3D11Device();

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CoreSDK_InitializeD3D9Ex();

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CoreSDK_CreateD3D9Surface(IntPtr sharedHandle, int width, int height);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CoreSDK_ReleaseD3D9Surface(IntPtr surface);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CoreSDK_CleanupD3D9Ex();

        #endregion

        #region 错误处理

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr CoreSDK_GetLastError();

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern int CoreSDK_GetLastErrorCode();

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void CoreSDK_ClearError();

        #endregion

        #region 辅助方法

        /// <summary>
        /// 获取版本号字符串
        /// </summary>
        public static string GetVersion()
        {
            var ptr = CoreSDK_GetVersion();
            return ptr == IntPtr.Zero ? string.Empty : Marshal.PtrToStringAnsi(ptr);
        }

        /// <summary>
        /// 获取最后的错误消息
        /// </summary>
        public static string GetLastError()
        {
            var ptr = CoreSDK_GetLastError();
            return ptr == IntPtr.Zero ? string.Empty : Marshal.PtrToStringAnsi(ptr);
        }

        /// <summary>
        /// 使用默认配置初始化 SDK
        /// </summary>
        public static bool Initialize()
        {
            return CoreSDK_Initialize(IntPtr.Zero) == 1;
        }

        /// <summary>
        /// 使用自定义配置初始化 SDK
        /// </summary>
        public static bool Initialize(ref CoreSDKConfig config)
        {
            return CoreSDK_Initialize(ref config) == 1;
        }

        #endregion
    }
}