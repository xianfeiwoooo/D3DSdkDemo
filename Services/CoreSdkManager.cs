using System;
using System.Collections.Concurrent;
using System.Threading;

namespace D3DSdkDemo.Services
{
    /// <summary>
    /// SDK 全局管理器（单例）
    /// </summary>
    public sealed class CoreSdkManager : IDisposable
    {
        private static readonly Lazy<CoreSdkManager> _instance = new Lazy<CoreSdkManager>(() => new CoreSdkManager());
        public static CoreSdkManager Instance => _instance.Value;

        private bool _initialized;
        private bool _d3d9Initialized;
        private bool _sharedDeviceInitialized;
        private bool _disposed;

        private int _playerIdCounter;
        private readonly ConcurrentDictionary<string, CorePlayer> _players = new ConcurrentDictionary<string, CorePlayer>();
        private readonly object _initLock = new object();

        /// <summary>
        /// SDK 是否已初始化
        /// </summary>
        public bool IsInitialized => _initialized;

        /// <summary>
        /// SDK 版本号
        /// </summary>
        public string Version => CoreSdkNative.GetVersion();

        /// <summary>
        /// 当前活跃播放器数量
        /// </summary>
        public int PlayerCount => _players.Count;

        private CoreSdkManager() { }

        #region 初始化

        /// <summary>
        /// 初始化 SDK（使用默认配置）
        /// </summary>
        public bool Initialize()
        {
            lock (_initLock)
            {
                if (_initialized) return true;

                if (!CoreSdkNative.Initialize())
                {
                    return false;
                }

                _initialized = true;
                return true;
            }
        }

        /// <summary>
        /// 初始化 SDK（使用自定义配置）
        /// </summary>
        public bool Initialize(ref CoreSDKConfig config)
        {
            lock (_initLock)
            {
                if (_initialized) return true;

                if (!CoreSdkNative.Initialize(ref config))
                {
                    return false;
                }

                _initialized = true;
                return true;
            }
        }

        /// <summary>
        /// 初始化共享 D3D11 设备
        /// </summary>
        public bool InitializeSharedDevice()
        {
            lock (_initLock)
            {
                if (_sharedDeviceInitialized) return true;
                if (!_initialized) return false;

                if (CoreSdkNative.CoreSDK_InitializeSharedDevice() != 1)
                {
                    return false;
                }

                _sharedDeviceInitialized = true;
                return true;
            }
        }

        /// <summary>
        /// 初始化 D3D9Ex（用于 WPF D3DImage 互操作）
        /// </summary>
        public bool InitializeD3D9Ex()
        {
            lock (_initLock)
            {
                if (_d3d9Initialized) return true;
                if (!_initialized) return false;

                if (CoreSdkNative.CoreSDK_InitializeD3D9Ex() != 1)
                {
                    return false;
                }

                _d3d9Initialized = true;
                return true;
            }
        }

        /// <summary>
        /// 完整初始化（SDK + 共享设备 + D3D9Ex）
        /// </summary>
        public bool InitializeAll()
        {
            return Initialize() && InitializeSharedDevice() && InitializeD3D9Ex();
        }

        #endregion

        #region 播放器管理

        /// <summary>
        /// 创建播放器
        /// </summary>
        public CorePlayer CreatePlayer()
        {
            if (!_initialized)
                throw new InvalidOperationException("SDK not initialized");

            var handle = CoreSdkNative.CorePlayer_Create();
            if (handle == IntPtr.Zero)
                return null;

            var id = $"player_{Interlocked.Increment(ref _playerIdCounter)}";
            var player = new CorePlayer(handle, id);
            _players.TryAdd(id, player);

            return player;
        }

        /// <summary>
        /// 创建播放器（自定义配置）
        /// </summary>
        public CorePlayer CreatePlayer(ref CorePlayerConfig config)
        {
            if (!_initialized)
                throw new InvalidOperationException("SDK not initialized");

            var handle = CoreSdkNative.CorePlayer_CreateWithConfig(ref config);
            if (handle == IntPtr.Zero)
                return null;

            var id = $"player_{Interlocked.Increment(ref _playerIdCounter)}";
            var player = new CorePlayer(handle, id);
            _players.TryAdd(id, player);

            return player;
        }

        /// <summary>
        /// 销毁播放器
        /// </summary>
        public void DestroyPlayer(CorePlayer player)
        {
            if (player == null) return;

            _players.TryRemove(player.Id, out _);
            player.Dispose();
        }

        /// <summary>
        /// 销毁播放器（按 ID）
        /// </summary>
        public void DestroyPlayer(string playerId)
        {
            if (_players.TryRemove(playerId, out var player))
            {
                player.Dispose();
            }
        }

        /// <summary>
        /// 获取播放器
        /// </summary>
        public CorePlayer GetPlayer(string playerId)
        {
            _players.TryGetValue(playerId, out var player);
            return player;
        }

        /// <summary>
        /// 停止所有播放器
        /// </summary>
        public void StopAllPlayers()
        {
            foreach (var player in _players.Values)
            {
                player.Stop();
            }
        }

        /// <summary>
        /// 销毁所有播放器
        /// </summary>
        public void DestroyAllPlayers()
        {
            foreach (var player in _players.Values)
            {
                player.Dispose();
            }
            _players.Clear();
        }

        #endregion

        #region D3D9 互操作

        /// <summary>
        /// 从 D3D11 共享句柄创建 D3D9 表面
        /// </summary>
        public IntPtr CreateD3D9Surface(IntPtr sharedHandle, int width, int height)
        {
            if (!_d3d9Initialized) return IntPtr.Zero;
            return CoreSdkNative.CoreSDK_CreateD3D9Surface(sharedHandle, width, height);
        }

        /// <summary>
        /// 释放 D3D9 表面
        /// </summary>
        public void ReleaseD3D9Surface(IntPtr surface)
        {
            if (surface != IntPtr.Zero)
            {
                CoreSdkNative.CoreSDK_ReleaseD3D9Surface(surface);
            }
        }

        /// <summary>
        /// 获取共享 D3D11 设备指针
        /// </summary>
        public IntPtr GetSharedD3D11Device()
        {
            return _sharedDeviceInitialized ? CoreSdkNative.CoreSDK_GetSharedD3D11Device() : IntPtr.Zero;
        }

        #endregion

        #region 配置与日志

        /// <summary>
        /// 设置日志级别
        /// </summary>
        public void SetLogLevel(CoreLogLevel level)
        {
            CoreSdkNative.CoreSDK_SetLogLevel((int)level);
        }

        /// <summary>
        /// 获取当前配置
        /// </summary>
        public bool GetConfig(out CoreSDKConfig config)
        {
            config = default;
            if (!_initialized) return false;
            return CoreSdkNative.CoreSDK_GetConfig(out config) == 1;
        }

        /// <summary>
        /// 获取默认配置
        /// </summary>
        public static CoreSDKConfig GetDefaultConfig()
        {
            CoreSdkNative.CoreSDK_GetDefaultConfig(out var config);
            return config;
        }

        #endregion

        #region 错误处理

        /// <summary>
        /// 获取最后的错误消息
        /// </summary>
        public string GetLastError() => CoreSdkNative.GetLastError();

        /// <summary>
        /// 获取最后的错误码
        /// </summary>
        public int GetLastErrorCode() => CoreSdkNative.CoreSDK_GetLastErrorCode();

        /// <summary>
        /// 清除错误状态
        /// </summary>
        public void ClearError() => CoreSdkNative.CoreSDK_ClearError();

        #endregion

        #region IDisposable

        public void Dispose()
        {
            if (_disposed) return;

            DestroyAllPlayers();

            if (_d3d9Initialized)
            {
                CoreSdkNative.CoreSDK_CleanupD3D9Ex();
                _d3d9Initialized = false;
            }

            if (_initialized)
            {
                CoreSdkNative.CoreSDK_Cleanup();
                _initialized = false;
            }

            _sharedDeviceInitialized = false;
            _disposed = true;
        }

        #endregion
    }
}