using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using D3DSdkDemo.Controls;
using D3DSdkDemo.Services;

namespace D3DSdkDemo
{
    public partial class MainWindow : Window
    {
        private readonly List<VideoPlayer> _videoPlayers = new List<VideoPlayer>();

        public MainWindow()
        {
            InitializeComponent();

            TxtVersion.Text = $"SDK: {CoreSdkManager.Instance.Version}";
            Loaded += OnLoaded;
            Closing += OnClosing;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // 默认1x1布局
            SetLayout(1, 1);
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // 清理所有播放器
            foreach (var player in _videoPlayers)
            {
                player.Dispose();
            }
            _videoPlayers.Clear();
        }

        private void CmbLayout_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;

            switch (CmbLayout.SelectedIndex)
            {
                case 0: SetLayout(1, 1); break;
                case 1: SetLayout(2, 2); break;
                case 2: SetLayout(3, 3); break;
                case 3: SetLayoutOnePlusFive(); break;
            }
        }

        private void SetLayout(int rows, int cols)
        {
            ClearVideoPlayers();

            VideoGrid.RowDefinitions.Clear();
            VideoGrid.ColumnDefinitions.Clear();

            // 创建网格
            for (int i = 0; i < rows; i++)
                VideoGrid.RowDefinitions.Add(new RowDefinition());

            for (int i = 0; i < cols; i++)
                VideoGrid.ColumnDefinitions.Add(new ColumnDefinition());

            // 创建播放器
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    var player = CreateVideoPlayer();
                    Grid.SetRow(player, row);
                    Grid.SetColumn(player, col);
                    VideoGrid.Children.Add(player);
                }
            }

            UpdatePlayerCount();
        }

        private void SetLayoutOnePlusFive()
        {
            ClearVideoPlayers();

            VideoGrid.RowDefinitions.Clear();
            VideoGrid.ColumnDefinitions.Clear();

            // 3行3列布局
            for (int i = 0; i < 3; i++)
                VideoGrid.RowDefinitions.Add(new RowDefinition());
            for (int i = 0; i < 3; i++)
                VideoGrid.ColumnDefinitions.Add(new ColumnDefinition());

            // 大屏占左上角2x2
            var mainPlayer = CreateVideoPlayer();
            Grid.SetRow(mainPlayer, 0);
            Grid.SetColumn(mainPlayer, 0);
            Grid.SetRowSpan(mainPlayer, 2);
            Grid.SetColumnSpan(mainPlayer, 2);
            VideoGrid.Children.Add(mainPlayer);

            // 右侧两个小屏
            var player1 = CreateVideoPlayer();
            Grid.SetRow(player1, 0);
            Grid.SetColumn(player1, 2);
            VideoGrid.Children.Add(player1);

            var player2 = CreateVideoPlayer();
            Grid.SetRow(player2, 1);
            Grid.SetColumn(player2, 2);
            VideoGrid.Children.Add(player2);

            // 底部三个小屏
            for (int i = 0; i < 3; i++)
            {
                var player = CreateVideoPlayer();
                Grid.SetRow(player, 2);
                Grid.SetColumn(player, i);
                VideoGrid.Children.Add(player);
            }

            UpdatePlayerCount();
        }

        private VideoPlayer CreateVideoPlayer()
        {
            var player = new VideoPlayer
            {
                Margin = new Thickness(2),
                ShowControls = true
            };

            player.StateChanged += OnPlayerStateChanged;
            player.Error += OnPlayerError;
            player.SnapshotTaken += OnSnapshotTaken;
            player.RecordStopped += OnRecordStopped;

            _videoPlayers.Add(player);
            return player;
        }

        private void ClearVideoPlayers()
        {
            foreach (var player in _videoPlayers)
            {
                player.StateChanged -= OnPlayerStateChanged;
                player.Error -= OnPlayerError;
                player.SnapshotTaken -= OnSnapshotTaken;
                player.RecordStopped -= OnRecordStopped;
                player.Dispose();
            }
            _videoPlayers.Clear();
            VideoGrid.Children.Clear();
        }

        private void UpdatePlayerCount()
        {
            TxtPlayerCount.Text = _videoPlayers.Count.ToString();
        }

        #region 事件处理

        private void OnPlayerStateChanged(object sender, CorePlayerState state)
        {
            var player = sender as VideoPlayer;
            TxtStatus.Text = $"[{player?.PlayerId}] 状态: {state}";
        }

        private void OnPlayerError(object sender, string message)
        {
            var player = sender as VideoPlayer;
            TxtStatus.Text = $"[{player?.PlayerId}] 错误: {message}";
        }

        private void OnSnapshotTaken(object sender, string filePath)
        {
            TxtStatus.Text = $"截图已保存: {filePath}";
        }

        private void OnRecordStopped(object sender, string folder)
        {
            TxtStatus.Text = $"录制已保存到: {folder}";
        }

        #endregion
    }
}