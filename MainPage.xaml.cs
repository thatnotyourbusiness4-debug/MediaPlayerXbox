using System;
using System.Collections.ObjectModel;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Pickers;
using Windows.UI.Core;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;

namespace MediaPlayerXbox
{
    public class Track
    {
        public string Number { get; set; }
        public string Title { get; set; }
        public string Length { get; set; }
    }

    public sealed partial class MainPage : Page
    {
        readonly MediaPlayer player = new MediaPlayer();
        readonly MediaPlaybackList list = new MediaPlaybackList();
        readonly ObservableCollection<Track> tracks = new ObservableCollection<Track>();
        readonly System.Collections.Generic.List<StorageFile> files = new System.Collections.Generic.List<StorageFile>();

        public MainPage()
        {
            InitializeComponent();
            TrackList.ItemsSource = tracks;
            player.Volume = 0.7;
            player.Source = list;
            list.CurrentItemChanged += async (s, e) =>
                await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => ShowCurrent());
            player.PlaybackSession.PlaybackStateChanged += async (s, e) =>
                await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                    PlayBtn.Content = player.PlaybackSession.PlaybackState == MediaPlaybackState.Playing ? "⏸" : "▶");
        }

        async void OpenBtn_Click(object sender, Windows.UI.Xaml.RoutedEventArgs e)
        {
            var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.MusicLibrary };
            foreach (var ext in new[] { ".mp3", ".wma", ".wav", ".flac", ".m4a", ".aac", ".ogg" })
                picker.FileTypeFilter.Add(ext);
            var picked = await picker.PickMultipleFilesAsync();
            if (picked == null || picked.Count == 0) return;

            list.Items.Clear(); tracks.Clear(); files.Clear();
            int n = 1;
            foreach (var f in picked)
            {
                var m = await f.Properties.GetMusicPropertiesAsync();
                tracks.Add(new Track
                {
                    Number = n++.ToString(),
                    Title = string.IsNullOrWhiteSpace(m.Title) ? f.DisplayName : m.Title,
                    Length = $"{(int)m.Duration.TotalMinutes}:{m.Duration.Seconds:00}"
                });
                files.Add(f);
                list.Items.Add(new MediaPlaybackItem(MediaSource.CreateFromStorageFile(f)));
            }
            var first = await files[0].Properties.GetMusicPropertiesAsync();
            AlbumTxt.Text = first.Album; ArtistTxt.Text = first.Artist;
            YearTxt.Text = first.Year > 0 ? first.Year.ToString() : "";
            await LoadCover(files[0]);
            player.Play();
        }

        async System.Threading.Tasks.Task LoadCover(StorageFile f)
        {
            using (var t = await f.GetThumbnailAsync(ThumbnailMode.MusicView, 300))
            {
                if (t == null) { Cover.Source = null; return; }
                var bmp = new BitmapImage();
                await bmp.SetSourceAsync(t);
                Cover.Source = bmp;
            }
        }

        async void ShowCurrent()
        {
            int i = (int)(list.CurrentItemIndex == uint.MaxValue ? -1 : list.CurrentItemIndex);
            if (i < 0 || i >= tracks.Count) return;
            TrackList.SelectedIndex = i;
            TrackList.ScrollIntoView(tracks[i]);
            NowPlaying.Text = tracks[i].Title;
            await LoadCover(files[i]);
        }

        void TrackList_ItemClick(object sender, ItemClickEventArgs e)
        {
            list.MoveTo((uint)tracks.IndexOf((Track)e.ClickedItem));
            player.Play();
        }

        void Play_Click(object s, Windows.UI.Xaml.RoutedEventArgs e)
        {
            if (player.PlaybackSession.PlaybackState == MediaPlaybackState.Playing) player.Pause();
            else player.Play();
        }
        void Stop_Click(object s, Windows.UI.Xaml.RoutedEventArgs e) { player.Pause(); player.PlaybackSession.Position = TimeSpan.Zero; }
        void Next_Click(object s, Windows.UI.Xaml.RoutedEventArgs e) { if (list.Items.Count > 0) list.MoveNext(); }
        void Prev_Click(object s, Windows.UI.Xaml.RoutedEventArgs e) { if (list.Items.Count > 0) list.MovePrevious(); }
        void ShuffleBtn_Click(object s, Windows.UI.Xaml.RoutedEventArgs e) { list.ShuffleEnabled = !list.ShuffleEnabled; ShuffleBtn.Opacity = list.ShuffleEnabled ? 1 : 0.5; }
        void RepeatBtn_Click(object s, Windows.UI.Xaml.RoutedEventArgs e)
        {
            list.AutoRepeatEnabled = !list.AutoRepeatEnabled;
            RepeatBtn.Opacity = list.AutoRepeatEnabled ? 1 : 0.5;
        }
        void Vol_Changed(object s, Windows.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            if (player != null) player.Volume = e.NewValue / 100.0;
        }
    }
}
