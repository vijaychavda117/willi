using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WilliAIEditorPro.Core.Models;

namespace WilliAIEditorPro.App.Controls;

public sealed class TimelineControl : Control
{
    private Project? _project;
    private TimeSpan _duration = TimeSpan.FromMinutes(5);
    private TimeSpan _playheadPosition = TimeSpan.Zero;
    private float _pixelsPerSecond = 100f;
    private int _trackHeight = 80;
    private int _headerWidth = 180;
    private int _rulerHeight = 40;
    private bool _isDraggingPlayhead;
    private bool _isDraggingClip;
    private Clip? _draggedClip;
    private Point _dragOffset;
    private float _zoom = 1.0f;
    private int _scrollX;
    private readonly VScrollBar _vScrollBar;
    private readonly HScrollBar _hScrollBar;

    public event EventHandler<TimeSpan>? PlayheadPositionChanged;
    public event EventHandler<Clip>? ClipSelected;
    public event EventHandler<Clip>? ClipMoved;
    public event EventHandler<Clip>? ClipDurationChanged;
    public event EventHandler<ClipTrimmedEventArgs>? ClipTrimmed;
    public event EventHandler<Clip>? ClipSplit;

    private bool _isTrimmingClip;
    private TrimHandle _trimHandle;

    public TimelineControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.ResizeRedraw, true);
        
        _vScrollBar = new VScrollBar { Dock = DockStyle.Right, Visible = false };
        _hScrollBar = new HScrollBar { Dock = DockStyle.Bottom, Visible = false, SmallChange = 50, LargeChange = 200 };
        
        _vScrollBar.Scroll += (_, _) => Invalidate();
        _hScrollBar.Scroll += (_, _) => Invalidate();
        
        Controls.Add(_vScrollBar);
        Controls.Add(_hScrollBar);
        
        MouseWheel += OnMouseWheel;
        DoubleClick += OnDoubleClick;
    }

    public Project? Project
    {
        get => _project;
        set
        {
            _project = value;
            UpdateScrollBars();
            Invalidate();
        }
    }

    public TimeSpan Duration
    {
        get => _duration;
        set
        {
            _duration = value;
            UpdateScrollBars();
            Invalidate();
        }
    }

    public TimeSpan PlayheadPosition
    {
        get => _playheadPosition;
        set
        {
            _playheadPosition = value > _duration ? _duration : value < TimeSpan.Zero ? TimeSpan.Zero : value;
            Invalidate();
        }
    }

    public float PixelsPerSecond
    {
        get => _pixelsPerSecond;
        set
        {
            _pixelsPerSecond = Math.Clamp(value, 10f, 500f);
            UpdateScrollBars();
            Invalidate();
        }
    }

    public float Zoom
    {
        get => _zoom;
        set
        {
            _zoom = Math.Clamp(value, 0.1f, 10f);
            UpdateScrollBars();
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var clipRect = ClientRectangle;
        clipRect.Width -= _vScrollBar.Visible ? _vScrollBar.Width : 0;
        clipRect.Height -= _hScrollBar.Visible ? _hScrollBar.Height : 0;
        g.SetClip(clipRect);

        g.Clear(Color.FromArgb(30, 30, 35));

        DrawRuler(g, clipRect);
        DrawTracks(g, clipRect);
        DrawPlayhead(g, clipRect);

        g.ResetClip();
    }

    private void DrawRuler(Graphics g, Rectangle bounds)
    {
        var rulerRect = new Rectangle(bounds.X + _headerWidth, bounds.Y, bounds.Width - _headerWidth, _rulerHeight);
        using var brush = new SolidBrush(Color.FromArgb(40, 40, 45));
        g.FillRectangle(brush, rulerRect);

        using var pen = new Pen(Color.FromArgb(80, 80, 90));
        g.DrawLine(pen, rulerRect.Left, rulerRect.Bottom, rulerRect.Right, rulerRect.Bottom);

        var totalSeconds = (float)_duration.TotalSeconds;
        var visibleStartSec = _scrollX / (_pixelsPerSecond * _zoom);
        var visibleEndSec = visibleStartSec + (rulerRect.Width / (_pixelsPerSecond * _zoom));

        var majorInterval = GetMajorInterval(totalSeconds);
        var startTick = (float)Math.Floor(visibleStartSec / majorInterval) * majorInterval;

        using var font = new Font("Segoe UI", 8f);
        using var textBrush = new SolidBrush(Color.FromArgb(200, 200, 210));

        for (float sec = startTick; sec <= visibleEndSec && sec <= totalSeconds; sec += majorInterval)
        {
            var x = rulerRect.X + (sec - visibleStartSec) * _pixelsPerSecond * _zoom;
            if (x < rulerRect.X || x > rulerRect.Right) continue;

            g.DrawLine(pen, x, rulerRect.Bottom - 15, x, rulerRect.Bottom);
            
            var timeStr = FormatTime(sec);
            var textSize = g.MeasureString(timeStr, font);
            g.DrawString(timeStr, font, textBrush, x - textSize.Width / 2, rulerRect.Y + 2);
        }
    }

    private void DrawTracks(Graphics g, Rectangle bounds)
    {
        if (_project == null) return;

        var trackAreaY = bounds.Y + _rulerHeight;
        var trackAreaHeight = bounds.Height - _rulerHeight;
        var visibleStartSec = _scrollX / (_pixelsPerSecond * _zoom);

        for (int i = 0; i < _project.Tracks.Count; i++)
        {
            var track = _project.Tracks[i];
            var trackY = trackAreaY + i * _trackHeight - _vScrollBar.Value;
            
            if (trackY + _trackHeight < trackAreaY || trackY > bounds.Bottom) continue;

            var trackRect = new Rectangle(bounds.X, trackY, bounds.Width, _trackHeight);
            var trackContentRect = new Rectangle(trackRect.X + _headerWidth, trackRect.Y, trackRect.Width - _headerWidth, _trackHeight);

            using (var brush = new SolidBrush(i % 2 == 0 ? Color.FromArgb(35, 35, 40) : Color.FromArgb(30, 30, 35)))
            {
                g.FillRectangle(brush, trackRect);
            }

            using (var pen = new Pen(Color.FromArgb(60, 60, 70)))
            {
                g.DrawLine(pen, trackRect.X, trackRect.Bottom, trackRect.Right, trackRect.Bottom);
                g.DrawLine(pen, trackRect.X + _headerWidth, trackRect.Y, trackRect.X + _headerWidth, trackRect.Bottom);
            }

            DrawTrackHeader(g, track, trackRect);
            DrawClips(g, track, trackContentRect, visibleStartSec);
        }
    }

    private void DrawTrackHeader(Graphics g, Track track, Rectangle trackRect)
    {
        var headerRect = new Rectangle(trackRect.X + 4, trackRect.Y + 4, _headerWidth - 8, _trackHeight - 8);
        
        using var bgBrush = new SolidBrush(track.IsLocked ? Color.FromArgb(60, 50, 50) : Color.FromArgb(50, 50, 60));
        g.FillRoundedRectangle(bgBrush, headerRect, 4);

        using var textBrush = new SolidBrush(track.IsEnabled ? Color.White : Color.FromArgb(120, 120, 130));
        using var font = new Font("Segoe UI", 9f, FontStyle.Bold);
        using var smallFont = new Font("Segoe UI", 7f);
        
        g.DrawString(track.Name, font, textBrush, headerRect.X + 4, headerRect.Y + 2);
        
        var typeText = track.Type.ToString();
        var typeSize = g.MeasureString(typeText, smallFont);
        g.DrawString(typeText, smallFont, new SolidBrush(Color.FromArgb(150, 150, 170)), 
            headerRect.Right - typeSize.Width - 4, headerRect.Y + 4);

        if (track.IsLocked)
        {
            using var lockBrush = new SolidBrush(Color.FromArgb(200, 180, 60));
            g.DrawString("🔒", font, lockBrush, headerRect.Right - 24, headerRect.Y + 2);
        }
    }

    private void DrawClips(Graphics g, Track track, Rectangle trackContentRect, float visibleStartSec)
    {
        foreach (var clip in track.Clips)
        {
            var clipStartPx = (float)clip.TimelineStart.TotalSeconds * _pixelsPerSecond * _zoom;
            var clipWidthPx = (float)clip.Duration.TotalSeconds * _pixelsPerSecond * _zoom;
            
            var clipX = trackContentRect.X + clipStartPx - _scrollX;
            if (clipX + clipWidthPx < trackContentRect.X || clipX > trackContentRect.Right) continue;

            var clipRect = new Rectangle(
                (int)clipX, 
                trackContentRect.Y + 4, 
                Math.Max(1, (int)clipWidthPx), 
                trackContentRect.Height - 8);

            var isSelected = _draggedClip == clip;
            var baseColor = track.Type switch
            {
                TrackType.Video => Color.FromArgb(60, 100, 180),
                TrackType.Audio => Color.FromArgb(180, 100, 60),
                TrackType.Text => Color.FromArgb(100, 180, 100),
                TrackType.Effect => Color.FromArgb(180, 60, 180),
                _ => Color.FromArgb(100, 100, 100)
            };

            using (var brush = new SolidBrush(isSelected ? Color.FromArgb(100, 140, 220) : baseColor))
            {
                g.FillRoundedRectangle(brush, clipRect, 3);
            }

            using (var pen = new Pen(Color.FromArgb(255, 255, 255, 80)))
            {
                g.DrawRoundedRectangle(pen, clipRect, 3);
            }

            if (clipRect.Width > 40)
            {
                using var font = new Font("Segoe UI", 8f);
                using var textBrush = new SolidBrush(Color.White);
                var textRect = new RectangleF(clipRect.X + 4, clipRect.Y + 2, clipRect.Width - 8, clipRect.Height - 4);
                var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                g.DrawString(clip.Name, font, textBrush, textRect, format);
            }

            if (clipRect.Width > 20)
            {
                var handleWidth = 6;
                var leftHandle = new Rectangle(clipRect.X - handleWidth / 2, clipRect.Y, handleWidth, clipRect.Height);
                var rightHandle = new Rectangle(clipRect.Right - handleWidth / 2, clipRect.Y, handleWidth, clipRect.Height);
                
                using var handleBrush = new SolidBrush(Color.FromArgb(200, 200, 220));
                g.FillRectangle(handleBrush, leftHandle);
                g.FillRectangle(handleBrush, rightHandle);
            }
        }
    }

    private void DrawPlayhead(Graphics g, Rectangle bounds)
    {
        var playheadX = bounds.X + _headerWidth + (float)_playheadPosition.TotalSeconds * _pixelsPerSecond * _zoom - _scrollX;
        if (playheadX < bounds.X + _headerWidth || playheadX > bounds.Right) return;

        using var pen = new Pen(Color.FromArgb(255, 80, 80), 2f);
        g.DrawLine(pen, playheadX, bounds.Y + _rulerHeight, playheadX, bounds.Bottom);

        var triangleSize = 8;
        var trianglePoints = new[]
        {
            new PointF(playheadX, bounds.Y + _rulerHeight),
            new PointF(playheadX - triangleSize / 2, bounds.Y + _rulerHeight + triangleSize),
            new PointF(playheadX + triangleSize / 2, bounds.Y + _rulerHeight + triangleSize)
        };
        using var brush = new SolidBrush(Color.FromArgb(255, 80, 80));
        g.FillPolygon(brush, trianglePoints);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (e.Button != MouseButtons.Left) return;

        var trackAreaY = _rulerHeight;
        var trackContentX = _headerWidth;
        
        if (e.X >= _headerWidth && e.Y >= _rulerHeight && _project != null)
        {
            var visibleStartSec = _scrollX / (_pixelsPerSecond * _zoom);
            var clickTimeSec = visibleStartSec + (e.X - _headerWidth + _scrollX) / (_pixelsPerSecond * _zoom);
            var clickTime = TimeSpan.FromSeconds(clickTimeSec);

            var trackIndex = (e.Y - trackAreaY + _vScrollBar.Value) / _trackHeight;
            if (trackIndex >= 0 && trackIndex < _project.Tracks.Count)
            {
                var track = _project.Tracks[trackIndex];
                
                foreach (var clip in track.Clips)
                {
                    var clipStartPx = (float)clip.TimelineStart.TotalSeconds * _pixelsPerSecond * _zoom;
                    var clipWidthPx = (float)clip.Duration.TotalSeconds * _pixelsPerSecond * _zoom;
                    var clipX = trackContentX + clipStartPx - _scrollX;
                    var clipRect = new Rectangle((int)clipX, trackAreaY + trackIndex * _trackHeight - _vScrollBar.Value + 4, 
                        Math.Max(1, (int)clipWidthPx), _trackHeight - 8);

                    if (clipRect.Contains(e.Location))
                    {
                        var handleWidth = 6;
                        var leftHandle = new Rectangle(clipRect.X - handleWidth / 2, clipRect.Y, handleWidth, clipRect.Height);
                        var rightHandle = new Rectangle(clipRect.Right - handleWidth / 2, clipRect.Y, handleWidth, clipRect.Height);

                        if (leftHandle.Contains(e.Location))
                        {
                            _isTrimmingClip = true;
                            _trimHandle = TrimHandle.Left;
                            _draggedClip = clip;
                            _dragOffset = new Point(e.X, 0);
                            return;
                        }
                        else if (rightHandle.Contains(e.Location))
                        {
                            _isTrimmingClip = true;
                            _trimHandle = TrimHandle.Right;
                            _draggedClip = clip;
                            _dragOffset = new Point(e.X, 0);
                            return;
                        }
                        else
                        {
                            _isDraggingClip = true;
                            _draggedClip = clip;
                            _dragOffset = new Point(e.X - clipRect.X, 0);
                            ClipSelected?.Invoke(this, clip);
                            return;
                        }
                    }
                }

                PlayheadPosition = clickTime;
                PlayheadPositionChanged?.Invoke(this, PlayheadPosition);
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_isDraggingPlayhead)
        {
            var visibleStartSec = _scrollX / (_pixelsPerSecond * _zoom);
            var timeSec = visibleStartSec + (e.X - _headerWidth + _scrollX) / (_pixelsPerSecond * _zoom);
            var newTime = TimeSpan.FromSeconds(Math.Max(0, timeSec));
            PlayheadPosition = newTime;
            PlayheadPositionChanged?.Invoke(this, PlayheadPosition);
            Invalidate();
        }
        else if (_isDraggingClip && _draggedClip != null)
        {
            var visibleStartSec = _scrollX / (_pixelsPerSecond * _zoom);
            var timeSec = visibleStartSec + (e.X - _headerWidth + _scrollX - _dragOffset.X) / (_pixelsPerSecond * _zoom);
            var newTime = TimeSpan.FromSeconds(Math.Max(0, timeSec));

            var maxStart = _duration - _draggedClip.Duration;
            var clampedStart = newTime > maxStart ? maxStart : newTime;
            clampedStart = clampedStart < TimeSpan.Zero ? TimeSpan.Zero : clampedStart;
            
            if (_draggedClip.TimelineStart != clampedStart)
            {
                _draggedClip.TimelineStart = clampedStart;
                ClipMoved?.Invoke(this, _draggedClip);
            }
            Invalidate();
        }
        else if (_isTrimmingClip && _draggedClip != null)
        {
            var visibleStartSec = _scrollX / (_pixelsPerSecond * _zoom);
            var timeSec = visibleStartSec + (e.X - _headerWidth + _scrollX - _dragOffset.X) / (_pixelsPerSecond * _zoom);
            var newTime = TimeSpan.FromSeconds(Math.Max(0, timeSec));

            if (_trimHandle == TrimHandle.Left)
            {
                var maxStart = _draggedClip.TimelineStart + _draggedClip.Duration - TimeSpan.FromSeconds(0.1);
                var clampedStart = newTime > maxStart ? maxStart : newTime;
                clampedStart = clampedStart < TimeSpan.Zero ? TimeSpan.Zero : clampedStart;
                
                var newDuration = _draggedClip.TimelineStart + _draggedClip.Duration - clampedStart;
                if (newDuration > TimeSpan.FromSeconds(0.1))
                {
                    _draggedClip.TimelineStart = clampedStart;
                    _draggedClip.Duration = newDuration;
                    ClipTrimmed?.Invoke(this, new ClipTrimmedEventArgs(_draggedClip, TrimHandle.Left));
                }
            }
            else if (_trimHandle == TrimHandle.Right)
            {
                var minEnd = _draggedClip.TimelineStart + TimeSpan.FromSeconds(0.1);
                var clampedEnd = newTime < minEnd ? minEnd : newTime;
                clampedEnd = clampedEnd > _duration ? _duration : clampedEnd;
                
                var newDuration = clampedEnd - _draggedClip.TimelineStart;
                if (newDuration > TimeSpan.FromSeconds(0.1))
                {
                    _draggedClip.Duration = newDuration;
                    ClipTrimmed?.Invoke(this, new ClipTrimmedEventArgs(_draggedClip, TrimHandle.Right));
                }
            }
            Invalidate();
        }
        else if (e.Button == MouseButtons.Middle)
        {
            _scrollX -= (e.X - _dragOffset.X) * 2;
            _scrollX = Math.Clamp(_scrollX, 0, Math.Max(0, (int)(_duration.TotalSeconds * _pixelsPerSecond * _zoom) - Width + _headerWidth));
            _hScrollBar.Value = _scrollX;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _isDraggingPlayhead = false;
        _isDraggingClip = false;
        _isTrimmingClip = false;
        _draggedClip = null;
    }

    private void OnMouseWheel(object? sender, MouseEventArgs e)
    {
        if ((ModifierKeys & Keys.Control) == Keys.Control)
        {
            var zoomFactor = e.Delta > 0 ? 1.2f : 1f / 1.2f;
            Zoom *= zoomFactor;
        }
        else
        {
            _scrollX -= e.Delta * 2;
            _scrollX = Math.Clamp(_scrollX, 0, Math.Max(0, (int)(_duration.TotalSeconds * _pixelsPerSecond * _zoom) - Width + _headerWidth));
            _hScrollBar.Value = _scrollX;
            Invalidate();
        }
    }

    private void OnDoubleClick(object? sender, EventArgs e)
    {
        if (_project == null) return;
        
        var mousePos = PointToClient(Cursor.Position);
        if (mousePos.X >= _headerWidth && mousePos.Y >= _rulerHeight)
        {
            var visibleStartSec = _scrollX / (_pixelsPerSecond * _zoom);
            var clickTimeSec = visibleStartSec + (mousePos.X - _headerWidth + _scrollX) / (_pixelsPerSecond * _zoom);
            var clickTime = TimeSpan.FromSeconds(clickTimeSec);

            var trackIndex = (mousePos.Y - _rulerHeight + _vScrollBar.Value) / _trackHeight;
            if (trackIndex >= 0 && trackIndex < _project.Tracks.Count)
            {
                var track = _project.Tracks[trackIndex];
                
                // Check if clicking on an existing clip to split it
                var clickedClip = track.Clips.FirstOrDefault(c => 
                    c.TimelineStart <= clickTime && c.TimelineStart + c.Duration >= clickTime);
                
                if (clickedClip != null && clickedClip.Duration > TimeSpan.FromSeconds(0.5))
                {
                    // Split the clip at click position
                    var splitTime = clickTime - clickedClip.TimelineStart;
                    
                    if (splitTime > TimeSpan.FromSeconds(0.1) && splitTime < clickedClip.Duration - TimeSpan.FromSeconds(0.1))
                    {
                        var secondClip = new Clip
                        {
                            MediaItemId = clickedClip.MediaItemId,
                            Name = clickedClip.Name + " (2)",
                            TimelineStart = clickTime,
                            Duration = clickedClip.TimelineStart + clickedClip.Duration - clickTime,
                            TrackIndex = trackIndex
                        };
                        
                        clickedClip.Duration = splitTime;
                        
                        track.Clips.Add(secondClip);
                        ClipSplit?.Invoke(this, clickedClip);
                        Invalidate();
                        return;
                    }
                }
                
                // Otherwise add new clip
                var mediaItem = new MediaItem { Name = "New Clip", Type = TrackTypeToMediaType(track.Type) };
                var clip = new Clip
                {
                    MediaItemId = mediaItem.Id,
                    Name = "New Clip",
                    TimelineStart = clickTime,
                    Duration = TimeSpan.FromSeconds(5),
                    TrackIndex = trackIndex
                };
                _project.Tracks[trackIndex].Clips.Add(clip);
                Invalidate();
            }
        }
    }

    private void UpdateScrollBars()
    {
        var contentWidth = (int)(_duration.TotalSeconds * _pixelsPerSecond * _zoom) + _headerWidth;
        var contentHeight = _rulerHeight + (_project?.Tracks.Count ?? 0) * _trackHeight;

        _hScrollBar.Visible = contentWidth > Width;
        _hScrollBar.Maximum = Math.Max(0, contentWidth - Width);
        _hScrollBar.LargeChange = Width;
        _hScrollBar.Value = Math.Min(_scrollX, _hScrollBar.Maximum);

        _vScrollBar.Visible = contentHeight > Height;
        _vScrollBar.Maximum = Math.Max(0, contentHeight - Height);
        _vScrollBar.LargeChange = Height;
    }

    private static float GetMajorInterval(float totalSeconds)
    {
        if (totalSeconds <= 30) return 1f;
        if (totalSeconds <= 120) return 5f;
        if (totalSeconds <= 300) return 10f;
        if (totalSeconds <= 600) return 30f;
        if (totalSeconds <= 1800) return 60f;
        return 300f;
    }

    private static string FormatTime(float seconds)
    {
        var ts = TimeSpan.FromSeconds(seconds);
        if (ts.TotalHours >= 1)
            return $"{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
        return $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScrollBars();
    }

    private static MediaType TrackTypeToMediaType(TrackType trackType)
    {
        return trackType switch
        {
            TrackType.Video => MediaType.Video,
            TrackType.Audio => MediaType.Audio,
            TrackType.Text => MediaType.Image,
            TrackType.Effect => MediaType.Video,
            _ => MediaType.Video
        };
    }
}

internal static class GraphicsExtensions
{
    public static void FillRoundedRectangle(this Graphics g, Brush brush, Rectangle rect, int radius)
    {
        using var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        g.FillPath(brush, path);
    }

    public static void DrawRoundedRectangle(this Graphics g, Pen pen, Rectangle rect, int radius)
    {
        using var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        g.DrawPath(pen, path);
    }
}