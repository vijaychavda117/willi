using System;
using System.IO;
using System.Windows.Forms;
using WilliAIEditorPro.App.Controls;
using WilliAIEditorPro.Core.Models;
using WilliAIEditorPro.Core.Services;
using WilliAIEditorPro.Services;

namespace WilliAIEditorPro.App;

public partial class Form1 : Form
{
    private IProjectService? _projectService;
    public Project? CurrentProject { get; private set; }
    
    private TimelineControl _timelineControl = null!;
    private Panel _toolbarPanel = null!;
    private Panel _mediaBinPanel = null!;
    private ListBox _mediaBinListBox = null!;
    private PreviewControl _previewControl = null!;

    public event EventHandler<MediaRequestedEventArgs>? MediaRequested;

    public Form1()
    {
        InitializeComponent();
        Text = "WilliAI Editor Pro";
        ClientSize = new Size(1400, 800);
        
        _projectService = new WilliAIEditorPro.Services.ProjectService();
        CurrentProject = _projectService.CreateProject("Untitled Project");
        
        SetupUI();
        Load += OnFormLoad;
    }

    private void SetupUI()
    {
        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(0)
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(mainLayout);

        _toolbarPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(45, 45, 50) };
        mainLayout.SetColumnSpan(_toolbarPanel, 2);
        mainLayout.Controls.Add(_toolbarPanel, 0, 0);
        SetupToolbar();

        _mediaBinPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(35, 35, 40) };
        mainLayout.Controls.Add(_mediaBinPanel, 0, 1);
        SetupMediaBin();

        var rightPanel = new Panel { Dock = DockStyle.Fill };
        mainLayout.Controls.Add(rightPanel, 1, 1);
        SetupTimelineAndPreview(rightPanel);
    }

    private void SetupToolbar()
    {
        var btnAddMedia = new Button
        {
            Name = "btnAddMedia",
            Text = "Add Media",
            Location = new Point(12, 12),
            Size = new Size(100, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 120, 200),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        };
        btnAddMedia.FlatAppearance.BorderSize = 0;
        btnAddMedia.Click += OnAddMediaClick;
        _toolbarPanel.Controls.Add(btnAddMedia);

        var btnPlay = new Button
        {
            Name = "btnPlay",
            Text = "▶ Play",
            Location = new Point(120, 12),
            Size = new Size(80, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(80, 160, 80),
            ForeColor = Color.White
        };
        btnPlay.FlatAppearance.BorderSize = 0;
        _toolbarPanel.Controls.Add(btnPlay);

        var btnStop = new Button
        {
            Name = "btnStop",
            Text = "■ Stop",
            Location = new Point(210, 12),
            Size = new Size(80, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(200, 80, 80),
            ForeColor = Color.White
        };
        btnStop.FlatAppearance.BorderSize = 0;
        _toolbarPanel.Controls.Add(btnStop);

        var btnUndo = new Button
        {
            Name = "btnUndo",
            Text = "↶ Undo",
            Location = new Point(300, 12),
            Size = new Size(80, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(100, 100, 180),
            ForeColor = Color.White,
            Enabled = false
        };
        btnUndo.FlatAppearance.BorderSize = 0;
        btnUndo.Click += OnUndoClick;
        _toolbarPanel.Controls.Add(btnUndo);

        var btnRedo = new Button
        {
            Name = "btnRedo",
            Text = "↷ Redo",
            Location = new Point(390, 12),
            Size = new Size(80, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(100, 100, 180),
            ForeColor = Color.White,
            Enabled = false
        };
        btnRedo.FlatAppearance.BorderSize = 0;
        btnRedo.Click += OnRedoClick;
        _toolbarPanel.Controls.Add(btnRedo);

        var btnExport = new Button
        {
            Name = "btnExport",
            Text = "Export",
            Location = new Point(480, 12),
            Size = new Size(80, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(160, 100, 200),
            ForeColor = Color.White
        };
        btnExport.FlatAppearance.BorderSize = 0;
        btnExport.Click += OnExportClick;
        _toolbarPanel.Controls.Add(btnExport);

        var lblTimecode = new Label
        {
            Name = "lblTimecode",
            Text = "00:00:00",
            Location = new Point(310, 18),
            Size = new Size(100, 24),
            ForeColor = Color.White,
            Font = new Font("Consolas", 11f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
        _toolbarPanel.Controls.Add(lblTimecode);

        var zoomLabel = new Label
        {
            Text = "Zoom:",
            Location = new Point(600, 18),
            Size = new Size(50, 24),
            ForeColor = Color.White
        };
        _toolbarPanel.Controls.Add(zoomLabel);

        var trackBarZoom = new TrackBar
        {
            Name = "trackBarZoom",
            Location = new Point(650, 12),
            Size = new Size(200, 36),
            Minimum = 10,
            Maximum = 500,
            Value = 100,
            TickFrequency = 50
        };
        trackBarZoom.Scroll += (_, _) => _timelineControl.PixelsPerSecond = trackBarZoom.Value;
        _toolbarPanel.Controls.Add(trackBarZoom);
    }

    private void SetupMediaBin()
    {
        var lblMediaBin = new Label
        {
            Text = "Media Bin",
            Dock = DockStyle.Top,
            Height = 30,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0),
            BackColor = Color.FromArgb(50, 50, 60)
        };
        _mediaBinPanel.Controls.Add(lblMediaBin);

        _mediaBinListBox = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(30, 30, 35),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9f),
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 32
        };
        _mediaBinListBox.DrawItem += OnMediaBinDrawItem;
        _mediaBinListBox.MouseDoubleClick += OnMediaBinDoubleClick;
        _mediaBinPanel.Controls.Add(_mediaBinListBox);
    }

    private void SetupTimelineAndPreview(Panel parent)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            RowStyles =
            {
                new RowStyle(SizeType.Percent, 70),
                new RowStyle(SizeType.Percent, 30)
            }
        };
        parent.Controls.Add(layout);

        _timelineControl = new TimelineControl { Dock = DockStyle.Fill };
        _timelineControl.Project = CurrentProject;
        _timelineControl.PlayheadPositionChanged += OnPlayheadPositionChanged;
        _timelineControl.ClipSelected += OnClipSelected;
        _timelineControl.ClipMoved += OnClipMoved;
        _timelineControl.ClipTrimmed += OnClipTrimmed;
        _timelineControl.ClipSplit += OnClipSplit;
        layout.Controls.Add(_timelineControl, 0, 0);

        _previewControl = new PreviewControl { Dock = DockStyle.Fill };
        layout.Controls.Add(_previewControl, 0, 1);
    }

    private void OnFormLoad(object? sender, EventArgs e)
    {
        UpdateMediaBin();
    }

    private async void OnAddMediaClick(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select Media File",
            Filter = "Media Files|*.mp4;*.mov;*.avi;*.mkv;*.webm;*.mp3;*.wav;*.aac;*.flac;*.ogg;*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.webp|All Files|*.*",
            Multiselect = true
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            foreach (var file in dialog.FileNames)
            {
                var mediaItem = await _projectService!.ImportMediaAsync(file);
                var args = new MediaRequestedEventArgs(mediaItem);
                MediaRequested?.Invoke(this, args);
                
                if (CurrentProject != null)
                {
                    var track = CurrentProject.Tracks.Find(t => t.Type == (TrackType)mediaItem.Type);
                    if (track != null)
                    {
                        var clip = new Clip
                        {
                            MediaItemId = mediaItem.Id,
                            Name = mediaItem.Name,
                            TimelineStart = _timelineControl.PlayheadPosition,
                            Duration = mediaItem.Duration > TimeSpan.Zero ? mediaItem.Duration : TimeSpan.FromSeconds(5),
                            TrackIndex = track.Index
                        };
                        _projectService.AddClip(CurrentProject, clip, track.Index);
                        
                        _previewControl.CurrentMedia = mediaItem;
                    }
                }
            }
            UpdateMediaBin();
            _timelineControl.Invalidate();
        }
    }

    private void UpdateMediaBin()
    {
        _mediaBinListBox.Items.Clear();
        if (CurrentProject != null)
        {
            var mediaIds = new HashSet<Guid>();
            foreach (var track in CurrentProject.Tracks)
            {
                foreach (var clip in track.Clips)
                {
                    mediaIds.Add(clip.MediaItemId);
                }
            }
            // In a real app, we'd have a media pool in the project
            // For now, just show clips
            foreach (var track in CurrentProject.Tracks)
            {
                foreach (var clip in track.Clips)
                {
                    _mediaBinListBox.Items.Add(clip);
                }
            }
        }
    }

    private void OnMediaBinDrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        
        e.DrawBackground();
        var clip = (Clip)_mediaBinListBox.Items[e.Index]!;
        
        var color = clip.TrackIndex switch
        {
            0 => Color.FromArgb(60, 100, 180),
            1 => Color.FromArgb(180, 100, 60),
            _ => Color.FromArgb(100, 100, 100)
        };
        
        using var brush = new SolidBrush(color);
        e.Graphics.FillRectangle(brush, e.Bounds.X, e.Bounds.Y + 4, 4, e.Bounds.Height - 8);
        
        using var textBrush = new SolidBrush(e.ForeColor);
        e.Graphics.DrawString(clip.Name, e.Font!, textBrush, e.Bounds.X + 12, e.Bounds.Y + 6);
        e.DrawFocusRectangle();
    }

    private void OnMediaBinDoubleClick(object? sender, MouseEventArgs e)
    {
        if (_mediaBinListBox.SelectedItem is Clip clip)
        {
            _timelineControl.PlayheadPosition = clip.TimelineStart;
            _timelineControl.Invalidate();
        }
    }

    private void OnPlayheadPositionChanged(object? sender, TimeSpan position)
    {
        var lblTimecode = _toolbarPanel.Controls["lblTimecode"] as Label;
        if (lblTimecode != null)
        {
            lblTimecode.Text = $"{position.Hours:D2}:{position.Minutes:D2}:{position.Seconds:D2}.{position.Milliseconds / 10:D2}";
        }
    }

    private void OnClipSelected(object? sender, Clip clip)
    {
        _mediaBinListBox.SelectedItem = clip;
        if (CurrentProject != null)
        {
            var mediaItem = new MediaItem 
            { 
                Id = clip.MediaItemId,
                Name = clip.Name,
                Type = (MediaType)clip.TrackIndex == 0 ? MediaType.Video : MediaType.Audio,
                FilePath = string.Empty
            };
            _previewControl.CurrentMedia = mediaItem;
        }
    }

     private void OnClipMoved(object? sender, Clip clip)
     {
         // Clip moved on timeline
         _timelineControl.Invalidate();
         UpdateUndoRedoButtons();
     }

      private void OnClipTrimmed(object? sender, ClipTrimmedEventArgs e)
      {
          if (CurrentProject == null || _projectService == null) return;

          if (e.Handle == TrimHandle.Left)
          {
              _projectService.TrimStart(CurrentProject, e.Clip, e.Clip.TimelineStart);
          }
          else if (e.Handle == TrimHandle.Right)
          {
              _projectService.TrimEnd(CurrentProject, e.Clip, e.Clip.TimelineStart + e.Clip.Duration);
          }

          _timelineControl.Invalidate();
          UpdateUndoRedoButtons();
      }

     private void OnClipSplit(object? sender, Clip clip)
     {
         if (CurrentProject == null || _projectService == null) return;
         
         // For split, we need to split at the current playhead position
         // The TimelineControl already created the second clip, so we just need to
         // adjust the original clip's duration to match the split point
         var splitPosition = _timelineControl.PlayheadPosition;
         if (splitPosition > clip.TimelineStart && splitPosition < clip.TimelineStart + clip.Duration)
         {
             _projectService.SplitClip(CurrentProject, clip, splitPosition);
             _timelineControl.Invalidate();
             UpdateUndoRedoButtons();
         }
     }

    private void OnUndoClick(object? sender, EventArgs e)
    {
        if (CurrentProject == null || _projectService == null) return;
        _projectService.Undo(CurrentProject);
        _timelineControl.Invalidate();
        UpdateUndoRedoButtons();
    }

    private void OnRedoClick(object? sender, EventArgs e)
    {
        if (CurrentProject == null || _projectService == null) return;
        _projectService.Redo(CurrentProject);
        _timelineControl.Invalidate();
        UpdateUndoRedoButtons();
    }

    private void UpdateUndoRedoButtons()
    {
        var btnUndo = _toolbarPanel.Controls["btnUndo"] as Button;
        var btnRedo = _toolbarPanel.Controls["btnRedo"] as Button;
        
        if (btnUndo != null && btnRedo != null && _projectService is ProjectService ps)
        {
            // Use reflection to check stack counts since they're private
            var undoStackField = typeof(ProjectService).GetField("_undoStack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var redoStackField = typeof(ProjectService).GetField("_redoStack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (undoStackField != null && redoStackField != null)
            {
                var undoStack = undoStackField.GetValue(ps) as System.Collections.ICollection;
                var redoStack = redoStackField.GetValue(ps) as System.Collections.ICollection;
                
                btnUndo.Enabled = undoStack?.Count > 0;
                btnRedo.Enabled = redoStack?.Count > 0;
            }
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        return ProcessCmdKeyInternal(ref msg, keyData);
    }

    // Internal for testing
    internal bool ProcessCmdKeyInternal(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Z))
        {
            OnUndoClick(this, EventArgs.Empty);
            return true;
        }
        if (keyData == (Keys.Control | Keys.Y))
        {
            OnRedoClick(this, EventArgs.Empty);
            return true;
        }
        if (keyData == (Keys.Control | Keys.B))
        {
            // Razor Blade tool
            return true;
        }
        if (keyData == Keys.Delete)
        {
            DeleteSelectedClip();
            return true;
        }
        if (keyData == Keys.Space)
        {
            TogglePlayPause();
            return true;
        }
        if (keyData == (Keys.Control | Keys.S))
        {
            // Save project
            return true;
        }
        if (keyData == (Keys.Control | Keys.O))
        {
            // Open project
            return true;
        }
        if (keyData == Keys.Left)
        {
            // Move playhead left (1 frame)
            _timelineControl.PlayheadPosition = _timelineControl.PlayheadPosition.Subtract(TimeSpan.FromSeconds(1.0 / CurrentProject!.Settings.FrameRate));
            return true;
        }
        if (keyData == Keys.Right)
        {
            // Move playhead right (1 frame)
            _timelineControl.PlayheadPosition = _timelineControl.PlayheadPosition.Add(TimeSpan.FromSeconds(1.0 / CurrentProject!.Settings.FrameRate));
            return true;
        }
        if (keyData == (Keys.Shift | Keys.Left))
        {
            // Move playhead left (1 second)
            _timelineControl.PlayheadPosition = _timelineControl.PlayheadPosition.Subtract(TimeSpan.FromSeconds(1));
            return true;
        }
        if (keyData == (Keys.Shift | Keys.Right))
        {
            // Move playhead right (1 second)
            _timelineControl.PlayheadPosition = _timelineControl.PlayheadPosition.Add(TimeSpan.FromSeconds(1));
            return true;
        }
        if (keyData == Keys.Home)
        {
            // Move playhead to start
            _timelineControl.PlayheadPosition = TimeSpan.Zero;
            return true;
        }
        if (keyData == Keys.End)
        {
            // Move playhead to end
            _timelineControl.PlayheadPosition = CurrentProject!.Settings.Duration;
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void DeleteSelectedClip()
    {
        if (CurrentProject == null || _projectService == null) return;
        // Selection would be managed by timeline control
        // For now, just handle the key
    }

    private void TogglePlayPause()
    {
        // Play/Pause toggle would be implemented here
    }

    private async void OnExportClick(object? sender, EventArgs e)
    {
        if (CurrentProject == null) return;

        using var dialog = new SaveFileDialog
        {
            Title = "Export Project",
            Filter = "MP4 Video|*.mp4|All Files|*.*",
            FileName = $"{CurrentProject.Name}.mp4"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            var btnExport = _toolbarPanel.Controls["btnExport"] as Button;
            if (btnExport != null)
            {
                btnExport.Enabled = false;
                btnExport.Text = "Exporting...";
            }

            try
            {
                var ffmpegService = new FfmpegService();
                var available = await ffmpegService.CheckAvailabilityAsync();
                
                if (!available)
                {
                    MessageBox.Show(this, "FFmpeg not found. Please install FFmpeg and ensure it's in your PATH.", 
                        "Export Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var settings = new RenderSettings
                {
                    Width = CurrentProject.Settings.Width,
                    Height = CurrentProject.Settings.Height,
                    FrameRate = CurrentProject.Settings.FrameRate
                };

                var progress = new Progress<double>(p =>
                {
                    if (btnExport != null)
                    {
                        btnExport.Text = $"Exporting... {(int)(p * 100)}%";
                    }
                });

                await ffmpegService.RenderProjectAsync(CurrentProject, dialog.FileName, settings, progress);
                
                MessageBox.Show(this, $"Export completed: {dialog.FileName}", "Export Successful", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Export failed: {ex.Message}", "Export Failed", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (btnExport != null)
                {
                    btnExport.Enabled = true;
                    btnExport.Text = "Export";
                }
            }
        }
    }

    public void SetProjectService(IProjectService service)
    {
        _projectService = service;
    }

    private static TrackType MediaTypeToTrackType(MediaType mediaType)
    {
        return mediaType switch
        {
            MediaType.Video => TrackType.Video,
            MediaType.Audio => TrackType.Audio,
            MediaType.Image => TrackType.Video,
            _ => TrackType.Video
        };
    }
}

public sealed class MediaRequestedEventArgs : EventArgs
{
    public MediaItem MediaItem { get; }

    public MediaRequestedEventArgs(MediaItem mediaItem)
    {
        MediaItem = mediaItem;
    }
}
