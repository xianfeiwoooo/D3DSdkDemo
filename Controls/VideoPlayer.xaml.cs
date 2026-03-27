// Controls/VideoPlayer.xaml.cs
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using D3DSdkDemo.Services;

namespace D3DSdkDemo.Controls
{
    public partial class VideoPlayer : UserControl, IDisposable
    {
        private DispatcherTimer _statsTimer;
        private DispatcherTimer _recordTimer;
        private DateTime _recordStartTime;
        private bool _isRecording;
        private bool _disposed;

        /// <summary>
        /// 播放器 ID
        /// </summary>
        public string PlayerId => Player?.Player?.Id;

        /// <summary>
        /// 是否正在播放
        /// </summary>
        public bool IsPlaying => Player?.IsPlaying ?? false;

        /// <summary>
        /// 是否正在录制
        /// </summary>
        public bool IsRecording => _isRecording;

        /// <summary>
        /// 当前 URL
        /// </summary>
        public string Url
        {
            get => TxtUrl.Text;
            set => TxtUrl.Text = value;
        }

        /// <summary>
        /// 是否显示控制栏
        /// </summary>
        public bool ShowControls
        {
            get => ControlBar.Visibility == Visibility.Visible;
            set => ControlBar.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 截图保存文件夹
        /// </summary>
        public string SnapshotFolder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Snapshots");

        /// <summary>
        /// 录制保存文件夹
        /// </summary>
        public string RecordFolder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Records");

        #region 事件

        public event EventHandler<CorePlayerState> StateChanged;
        public event EventHandler<string> Error;
        public event EventHandler<string> SnapshotTaken;
        public event EventHandler<string> RecordStopped;

        #endregion

        public VideoPlayer()
        {
            InitializeComponent();
            InitializeTimers();

            Player.StateChanged += OnPlayerStateChanged;
            Player.Error += OnPlayerError;

            TxtUrl.KeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Enter)
                    Play();
            };
        }

        private void InitializeTimers()
        {
            _statsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _statsTimer.Tick += OnStatsTimerTick;

            _recordTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _recordTimer.Tick += OnRecordTimerTick;
        }

        #region 播放控制

        public bool Play(string url = null)
        {
            url = url ?? TxtUrl.Text?.Trim();
            if (string.IsNullOrEmpty(url))
            {
                RaiseError("请输入流地址");
                return false;
            }

            TxtUrl.Text = url;
            ShowLoading(true);
            return Player.Play(url);
        }

        public void Pause() => Player.Pause();

        public void Resume() => Player.Resume();

        public void Stop()
        {
            if (_isRecording) StopRecord();
            Player.Stop();
            UpdateUIState(false);
        }

        public bool Snapshot()
        {
            if (!IsPlaying) return false;

            try
            {
                if (!Directory.Exists(SnapshotFolder))
                    Directory.CreateDirectory(SnapshotFolder);

                var fileName = $"snapshot_{DateTime.Now:yyyyMMdd_HHmmss_fff}.jpg";
                var filePath = Path.Combine(SnapshotFolder, fileName);

                if (Player.CaptureSnapshot(filePath))
                {
                    SnapshotTaken?.Invoke(this, filePath);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                RaiseError($"截图失败: {ex.Message}");
                return false;
            }
        }

        public bool StartRecord()
        {
            if (!IsPlaying || _isRecording) return false;

            try
            {
                if (!Directory.Exists(RecordFolder))
                    Directory.CreateDirectory(RecordFolder);

                var fileName = $"record_{DateTime.Now:yyyyMMdd_HHmmss}.mp4";
                var filePath = Path.Combine(RecordFolder, fileName);

                if (Player.StartRecording(filePath))
                {
                    _isRecording = true;
                    _recordStartTime = DateTime.Now;
                    RecordIndicator.Visibility = Visibility.Visible;
                    BtnRecord.Background = new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28));
                    _recordTimer.Start();
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                RaiseError($"录制失败: {ex.Message}");
                return false;
            }
        }

        public bool StopRecord()
        {
            if (!_isRecording) return false;

            _recordTimer.Stop();
            var result = Player.StopRecording();
            _isRecording = false;
            RecordIndicator.Visibility = Visibility.Collapsed;
            BtnRecord.Background = new SolidColorBrush(Color.FromRgb(0x3C, 0x3C, 0x3C));

            if (result) RecordStopped?.Invoke(this, RecordFolder);
            return result;
        }

        public bool GetStatistics(out CoreStreamStatistics stats) => Player.GetStatistics(out stats);

        #endregion

        #region 事件处理

        private void BtnPlayPause_Click(object sender, RoutedEventArgs e)
        {
            if (!IsPlaying)
                Play();
            else if (Player.Player?.IsPaused == true)
                Resume();
            else
                Pause();
        }

        private void BtnStop_Click(object sender, RoutedEventArgs e) => Stop();

        private void BtnSnapshot_Click(object sender, RoutedEventArgs e) => Snapshot();

        private void BtnRecord_Click(object sender, RoutedEventArgs e)
        {
            if (_isRecording)
                StopRecord();
            else
                StartRecord();
        }

        private void OnPlayerStateChanged(object sender, CorePlayerState state)
        {
            ShowLoading(false);

            switch (state)
            {
                case CorePlayerState.Playing:
                    UpdateUIState(true);
                    break;
                case CorePlayerState.Paused:
                    UpdatePlayPauseIcon(false);
                    break;
                case CorePlayerState.Stopped:
                case CorePlayerState.Error:
                    UpdateUIState(false);
                    break;
            }

            StateChanged?.Invoke(this, state);
        }

        private void OnPlayerError(object sender, string message)
        {
            ShowLoading(false);
            RaiseError(message);
        }

        private void OnStatsTimerTick(object sender, EventArgs e)
        {
            if (!IsPlaying) return;

            if (Player.GetStatistics(out var stats))
            {
                FpsText.Text = $"{stats.CurrentFps} fps";
                HwDecText.Text = stats.IsHardwareDecoding == 1 ? "HW" : "SW";
            }

            if (Player.Player?.GetStreamInfo(out var info) == true && info.HasVideo == 1)
            {
                ResolutionText.Text = $"{info.VideoWidth}x{info.VideoHeight}";
            }
        }

        private void OnRecordTimerTick(object sender, EventArgs e)
        {
            var elapsed = DateTime.Now - _recordStartTime;
            RecordTimeText.Text = elapsed.ToString(@"hh\:mm\:ss");
        }

        #endregion

        #region UI

        private void UpdateUIState(bool playing)
        {
            BtnStop.IsEnabled = playing;
            BtnSnapshot.IsEnabled = playing;
            BtnRecord.IsEnabled = playing;
            UpdatePlayPauseIcon(playing);

            NoSignalText.Visibility = playing ? Visibility.Collapsed : Visibility.Visible;
            InfoPanel.Visibility = playing ? Visibility.Visible : Visibility.Collapsed;

            if (playing)
            {
                _statsTimer.Start();
            }
            else
            {
                _statsTimer.Stop();
                _recordTimer.Stop();
                _isRecording = false;
                RecordIndicator.Visibility = Visibility.Collapsed;
                BtnRecord.Background = new SolidColorBrush(Color.FromRgb(0x3C, 0x3C, 0x3C));
            }
        }

        private void UpdatePlayPauseIcon(bool playing)
        {
            PlayPauseIcon.Data = playing
                ? Geometry.Parse("M6,4 L10,4 L10,20 L6,20 Z M14,4 L18,4 L18,20 L14,20 Z")
                : Geometry.Parse("M8,5 L8,19 L19,12 Z");
        }

        private void ShowLoading(bool show)
        {
            LoadingText.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (show) NoSignalText.Visibility = Visibility.Collapsed;
        }

        private void RaiseError(string message) => Error?.Invoke(this, message);

        #endregion

        #region IDisposable

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _statsTimer?.Stop();
            _recordTimer?.Stop();
            Player?.Dispose();
        }

        #endregion
    }
}