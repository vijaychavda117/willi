using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using WilliAIEditorPro.Core.Models;

namespace WilliAIEditorPro.App.Controls;

public sealed class PreviewControl : Panel
{
    private MediaItem? _currentMedia;
    private PictureBox? _pictureBox;
    private Label? _placeholderLabel;
    private Label? _infoLabel;
    private Panel? _videoPlaceholder;
    private bool _isPlaying;
    private TimeSpan _position;
    private TimeSpan _duration;
    private System.Windows.Forms.Timer? _positionTimer;

    public event EventHandler<TimeSpan>? PositionChanged;
    public event EventHandler<TimeSpan>? DurationChanged;
    public event EventHandler? PlayStateChanged;

    public PreviewControl()
    {
        BackColor = Color.FromArgb(20, 20, 25);
        
        _placeholderLabel = new Label
        {
            Text = "Preview Area\nDrag media here or select from timeline",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(120, 120, 130),
            Font = new Font("Segoe UI", 12f),
            TextAlign = ContentAlignment.MiddleCenter
        };
        Controls.Add(_placeholderLabel);

        _pictureBox = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            Visible = false,
            BackColor = Color.Black
        };
        Controls.Add(_pictureBox);

        _infoLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            ForeColor = Color.FromArgb(180, 180, 190),
            Font = new Font("Segoe UI", 9f),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 10, 10),
            BackColor = Color.FromArgb(30, 30, 35),
            Visible = false
        };
        Controls.Add(_infoLabel);

        _videoPlaceholder = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(15, 15, 20),
            Visible = false
        };
        
        var playButton = new Button
        {
            Text = "▶ Play",
            Size = new Size(100, 40),
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            BackColor = Color.FromArgb(60, 140, 80),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        playButton.FlatAppearance.BorderSize = 0;
        playButton.Click += (_, _) => TogglePlay();
        playButton.Anchor = AnchorStyles.None;
        
        var stopButton = new Button
        {
            Text = "■ Stop",
            Size = new Size(100, 40),
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            BackColor = Color.FromArgb(200, 80, 80),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        stopButton.FlatAppearance.BorderSize = 0;
        stopButton.Click += (_, _) => Stop();
        stopButton.Anchor = AnchorStyles.None;

        _videoPlaceholder.Controls.Add(playButton);
        _videoPlaceholder.Controls.Add(stopButton);
        
        _videoPlaceholder.Resize += (_, _) =>
        {
            playButton.Location = new Point(
                (_videoPlaceholder.Width - 220) / 2,
                (_videoPlaceholder.Height - 40) / 2);
            stopButton.Location = new Point(
                (_videoPlaceholder.Width + 20) / 2,
                (_videoPlaceholder.Height - 40) / 2);
        };
        
        Controls.Add(_videoPlaceholder);

        _positionTimer = new System.Windows.Forms.Timer { Interval = 100 };
        _positionTimer.Tick += (_, _) => UpdatePosition();
    }

    public MediaItem? CurrentMedia
    {
        get => _currentMedia;
        set
        {
            _currentMedia = value;
            LoadMedia(value);
        }
    }

    public bool IsPlaying => _isPlaying;

    public TimeSpan Position
    {
        get => _position;
        private set
        {
            _position = value;
            PositionChanged?.Invoke(this, _position);
        }
    }

    public TimeSpan Duration
    {
        get => _duration;
        private set
        {
            _duration = value;
            DurationChanged?.Invoke(this, _duration);
        }
    }

    private void LoadMedia(MediaItem? media)
    {
        Stop();
        
        _placeholderLabel.Visible = media == null;
        _pictureBox.Visible = false;
        _videoPlaceholder.Visible = false;
        _infoLabel.Visible = false;

        if (media == null) return;

        try
        {
            switch (media.Type)
            {
                case MediaType.Image:
                    LoadImage(media.FilePath);
                    break;
                case MediaType.Video:
                    LoadVideoPlaceholder(media);
                    break;
                case MediaType.Audio:
                    LoadAudioPlaceholder(media);
                    break;
            }
        }
        catch (Exception ex)
        {
            _placeholderLabel.Text = $"Failed to load: {media.Name}\n{ex.Message}";
            _placeholderLabel.Visible = true;
        }
    }

    private void LoadImage(string filePath)
    {
        if (!File.Exists(filePath)) return;

        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        var image = Image.FromStream(fs);
        _pictureBox.Image = new Bitmap(image);
        _pictureBox.Visible = true;
        _pictureBox.BringToFront();
        
        ShowMediaInfo(_currentMedia!);
    }

    private void LoadVideoPlaceholder(MediaItem media)
    {
        _videoPlaceholder.Visible = true;
        _videoPlaceholder.BringToFront();
        
        var label = new Label
        {
            Text = $"📹 {media.Name}\nVideo Preview\n(Requires media framework integration)",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(180, 180, 190),
            Font = new Font("Segoe UI", 11f),
            TextAlign = ContentAlignment.MiddleCenter
        };
        _videoPlaceholder.Controls.Clear();
        _videoPlaceholder.Controls.Add(label);
        
        ShowMediaInfo(media);
    }

    private void LoadAudioPlaceholder(MediaItem media)
    {
        _videoPlaceholder.Visible = true;
        _videoPlaceholder.BringToFront();
        
        var label = new Label
        {
            Text = $"🔊 {media.Name}\nAudio Preview\n(Requires media framework integration)",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(180, 180, 190),
            Font = new Font("Segoe UI", 11f),
            TextAlign = ContentAlignment.MiddleCenter
        };
        _videoPlaceholder.Controls.Clear();
        _videoPlaceholder.Controls.Add(label);
        
        ShowMediaInfo(media);
    }

    private void ShowMediaInfo(MediaItem media)
    {
        var info = $"File: {media.Name}\n";
        info += $"Type: {media.Type}\n";
        info += $"Path: {media.FilePath}\n";
        info += $"Size: {FormatFileSize(media.FileSize)}\n";
        if (media.Metadata != null)
        {
            if (media.Metadata.Width > 0 || media.Metadata.Height > 0)
                info += $"Resolution: {media.Metadata.Width}x{media.Metadata.Height}\n";
            if (media.Metadata.FrameRate > 0)
                info += $"Frame Rate: {media.Metadata.FrameRate} fps\n";
        }
        if (media.Duration > TimeSpan.Zero)
            info += $"Duration: {media.Duration:mm\\:ss\\.ff}\n";
        
        _infoLabel.Text = info.TrimEnd();
        _infoLabel.Visible = true;
        _infoLabel.BringToFront();
    }

    private static string FormatFileSize(long bytes)
    {
        string[] suffixes = { "B", "KB", "MB", "GB" };
        int i = 0;
        double size = bytes;
        while (size >= 1024 && i < suffixes.Length - 1)
        {
            size /= 1024;
            i++;
        }
        return $"{size:F1} {suffixes[i]}";
    }

    public void Play()
    {
        _isPlaying = true;
        _positionTimer?.Start();
        PlayStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Pause()
    {
        _isPlaying = false;
        _positionTimer?.Stop();
        PlayStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void TogglePlay()
    {
        if (_isPlaying) Pause(); else Play();
    }

    public void Stop()
    {
        _isPlaying = false;
        _positionTimer?.Stop();
        Position = TimeSpan.Zero;
        PlayStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetPosition(TimeSpan position)
    {
        Position = position;
    }

    private void UpdatePosition()
    {
        if (_isPlaying && _duration > TimeSpan.Zero)
        {
            Position += TimeSpan.FromMilliseconds(100);
            if (Position >= _duration)
            {
                Position = _duration;
                Stop();
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Stop();
            _positionTimer?.Dispose();
            _pictureBox?.Image?.Dispose();
        }
        base.Dispose(disposing);
    }
}