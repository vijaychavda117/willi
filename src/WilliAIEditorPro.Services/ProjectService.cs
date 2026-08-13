using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using WilliAIEditorPro.Core.Models;
using WilliAIEditorPro.Core.Services;

namespace WilliAIEditorPro.Services;

public sealed class ProjectService : IProjectService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly Stack<IUndoCommand> _undoStack = new();
    private readonly Stack<IUndoCommand> _redoStack = new();

    private interface IUndoCommand
    {
        void Undo();
        void Redo();
    }

    private sealed class AddClipCommand : IUndoCommand
    {
        private readonly Project _project;
        private readonly Clip _clip;
        private readonly int _trackIndex;

        public AddClipCommand(Project project, Clip clip, int trackIndex)
        {
            _project = project;
            _clip = clip;
            _trackIndex = trackIndex;
        }

        public void Undo()
        {
            _project.Tracks[_trackIndex].Clips.Remove(_clip);
        }

        public void Redo()
        {
            _project.Tracks[_trackIndex].Clips.Add(_clip);
        }
    }

    private sealed class AddTransitionCommand : IUndoCommand
    {
        private readonly Clip _fromClip;
        private readonly Clip _toClip;
        private readonly Transition _transition;

        public AddTransitionCommand(Clip fromClip, Clip toClip, Transition transition)
        {
            _fromClip = fromClip;
            _toClip = toClip;
            _transition = transition;
        }

        public void Undo()
        {
            _fromClip.OutgoingTransition = null;
            _toClip.IncomingTransition = null;
        }

        public void Redo()
        {
            _fromClip.OutgoingTransition = _transition;
            _toClip.IncomingTransition = _transition;
        }
    }

     private sealed class PropertyChangeCommand : IUndoCommand
     {
         private readonly object _target;
         private readonly string _propertyName;
         private readonly object _oldValue;
         private object? _newValue;

         public PropertyChangeCommand(object target, string propertyName, object oldValue)
         {
             _target = target;
             _propertyName = propertyName;
             _oldValue = oldValue;
         }

         public void Undo()
         {
             var property = _target.GetType().GetProperty(_propertyName);
             if (property != null && property.CanWrite)
             {
                 _newValue = property.GetValue(_target);
                 property.SetValue(_target, _oldValue);
             }
         }

         public void Redo()
         {
             var property = _target.GetType().GetProperty(_propertyName);
             if (property != null && property.CanWrite && _newValue != null)
             {
                 property.SetValue(_target, _newValue);
             }
         }
     }

      private sealed class TrimStartCommand : IUndoCommand
      {
          private readonly Clip _clip;
          private readonly TimeSpan _originalStart;
          private TimeSpan _newStart;

          public TrimStartCommand(Clip clip, TimeSpan newStart)
          {
              _clip = clip;
              _originalStart = clip.TimelineStart;
              _newStart = newStart;
          }

          public void Undo()
          {
              _clip.TimelineStart = _originalStart;
          }

          public void Redo()
          {
              _clip.TimelineStart = _newStart;
          }
      }

      private sealed class TrimEndCommand : IUndoCommand
      {
          private readonly Clip _clip;
          private readonly TimeSpan _originalEnd;
          private TimeSpan _newEnd;

          public TrimEndCommand(Clip clip, TimeSpan newEnd)
          {
              _clip = clip;
              _originalEnd = clip.TimelineStart + clip.Duration;
              _newEnd = newEnd;
          }

          public void Undo()
          {
              _clip.Duration = _originalEnd - _clip.TimelineStart;
          }

          public void Redo()
          {
              _clip.Duration = _newEnd - _clip.TimelineStart;
          }
      }

      private sealed class SplitClipCommand : IUndoCommand
      {
          private readonly Project _project;
          private readonly Clip _originalClip;
          private readonly Clip _rightClip;
          private readonly int _trackIndex;
          private readonly TimeSpan _splitPosition;

          public SplitClipCommand(Project project, Clip originalClip, Clip rightClip, int trackIndex, TimeSpan splitPosition)
          {
              _project = project;
              _originalClip = originalClip;
              _rightClip = rightClip;
              _trackIndex = trackIndex;
              _splitPosition = splitPosition;
          }

          public void Undo()
          {
              // Remove the right clip and restore the original clip's duration
              _project.Tracks[_trackIndex].Clips.Remove(_rightClip);
              _originalClip.Duration = _originalClip.Duration + (_originalClip.Duration - _splitPosition);
          }

          public void Redo()
          {
              // Add the right clip and adjust the original clip's duration
              _project.Tracks[_trackIndex].Clips.Add(_rightClip);
              _originalClip.Duration = _splitPosition - _originalClip.TimelineStart;
          }
      }

      private sealed class RippleDeleteCommand : IUndoCommand
      {
          private readonly Project _project;
          private readonly Clip _clip;
          private readonly int _trackIndex;
          private readonly TimeSpan _originalStart;
          private readonly TimeSpan _originalDuration;
          private readonly List<Clip> _followingClips;
          private readonly double _totalShift;

          public RippleDeleteCommand(Project project, Clip clip, int trackIndex, List<Clip> followingClips, double totalShift)
          {
              _project = project;
              _clip = clip;
              _trackIndex = trackIndex;
              _originalStart = clip.TimelineStart;
              _originalDuration = clip.Duration;
              _followingClips = new List<Clip>(followingClips);
              _totalShift = totalShift;
          }

          public void Undo()
          {
              // Re-insert the deleted clip
              _project.Tracks[_trackIndex].Clips.Insert(_trackIndex, _clip);
              
              // Shift all following clips back
              foreach (var followedClip in _followingClips)
              {
                  followedClip.TimelineStart -= TimeSpan.FromSeconds(_totalShift);
              }
          }

          public void Redo()
          {
              // Remove the clip
              _project.Tracks[_trackIndex].Clips.Remove(_clip);
              
              // Shift all following clips left by the duration of the deleted clip
              foreach (var followedClip in _followingClips)
              {
                  followedClip.TimelineStart -= TimeSpan.FromSeconds(_totalShift);
              }
          }
      }

      private sealed class RollEditCommand : IUndoCommand
      {
          private readonly Clip _leftClip;
          private readonly Clip _rightClip;
          private readonly TimeSpan _originalLeftEnd;
          private readonly TimeSpan _originalRightStart;
          private TimeSpan _newLeftEnd;
          private TimeSpan _newRightStart;

          public RollEditCommand(Clip leftClip, Clip rightClip, TimeSpan newLeftEnd, TimeSpan newRightStart)
          {
              _leftClip = leftClip;
              _rightClip = rightClip;
              _originalLeftEnd = leftClip.TimelineStart + leftClip.Duration;
              _originalRightStart = rightClip.TimelineStart;
              _newLeftEnd = newLeftEnd;
              _newRightStart = newRightStart;
          }

          public void Undo()
          {
              _leftClip.Duration = _originalLeftEnd - _leftClip.TimelineStart;
              _rightClip.TimelineStart = _originalRightStart;
          }

          public void Redo()
          {
              _leftClip.Duration = _newLeftEnd - _leftClip.TimelineStart;
              _rightClip.TimelineStart = _newRightStart;
          }
      }

    public Project CreateProject(string name, ProjectSettings? settings = null)
    {
        var project = new Project
        {
            Name = name,
            Settings = settings ?? new ProjectSettings()
        };

        var videoTrack = new Track { Name = "Video 1", Index = 0, Type = TrackType.Video };
        var audioTrack = new Track { Name = "Audio 1", Index = 1, Type = TrackType.Audio };
        
        project.Tracks.Add(videoTrack);
        project.Tracks.Add(audioTrack);

        ClearUndoRedoStacks(project);
        return project;
    }

    public async Task<Project?> LoadProjectAsync(string filePath)
    {
        if (!File.Exists(filePath))
            return null;

        var json = await File.ReadAllTextAsync(filePath);
        var project = JsonSerializer.Deserialize<Project>(json, JsonOptions);
        
        if (project != null)
        {
            project.FilePath = filePath;
            project.ModifiedAt = DateTime.UtcNow;
            ClearUndoRedoStacks(project);
        }

        return project;
    }

    public async Task SaveProjectAsync(Project project, string filePath)
    {
        project.FilePath = filePath;
        project.ModifiedAt = DateTime.UtcNow;
        
        var json = JsonSerializer.Serialize(project, JsonOptions);
        await File.WriteAllTextAsync(filePath, json);
    }

    public async Task<MediaItem> ImportMediaAsync(string filePath)
    {
        var fileInfo = new FileInfo(filePath);
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        
        var mediaType = extension switch
        {
            ".mp4" or ".mov" or ".avi" or ".mkv" or ".webm" => MediaType.Video,
            ".mp3" or ".wav" or ".aac" or ".flac" or ".ogg" => MediaType.Audio,
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".webp" => MediaType.Image,
            _ => MediaType.Video
        };

        var mediaItem = new MediaItem
        {
            Name = Path.GetFileNameWithoutExtension(filePath),
            FilePath = filePath,
            Type = mediaType,
            FileSize = fileInfo.Length,
            Duration = TimeSpan.Zero
        };

        return await Task.FromResult(mediaItem);
    }

    public void AddTrack(Project project, Track track)
    {
        track.Index = project.Tracks.Count;
        project.Tracks.Add(track);
    }

    public void AddClip(Project project, Clip clip, int trackIndex)
    {
        if (trackIndex >= 0 && trackIndex < project.Tracks.Count)
        {
            clip.TrackIndex = trackIndex;
            var command = new AddClipCommand(project, clip, trackIndex);
            command.Redo();
            _undoStack.Push(command);
            _redoStack.Clear();
        }
    }

    public void Undo(Project project)
    {
        if (_undoStack.Count == 0) return;

        var command = _undoStack.Pop();
        command.Undo();
        _redoStack.Push(command);
    }

    public void Redo(Project project)
    {
        if (_redoStack.Count == 0) return;

        var command = _redoStack.Pop();
        command.Redo();
        _undoStack.Push(command);
    }

    public void RecordChange(Project project, object target, string propertyName, object oldValue)
    {
        var command = new PropertyChangeCommand(target, propertyName, oldValue);
        _undoStack.Push(command);
        _redoStack.Clear();
    }

    public void AddTransition(Project project, Transition transition, int trackIndex)
    {
        if (trackIndex < 0 || trackIndex >= project.Tracks.Count) return;

        var track = project.Tracks[trackIndex];
        var fromClip = track.Clips.FirstOrDefault(c => c.Id == transition.FromClipId);
        var toClip = track.Clips.FirstOrDefault(c => c.Id == transition.ToClipId);

        if (fromClip == null || toClip == null) return;

        var command = new AddTransitionCommand(fromClip, toClip, transition);
        command.Redo();
        _undoStack.Push(command);
        _redoStack.Clear();
    }

      public void RemoveTransition(Project project, Guid transitionId, int trackIndex)
      {
          if (trackIndex < 0 || trackIndex >= project.Tracks.Count) return;

          var track = project.Tracks[trackIndex];
          var fromClip = track.Clips.FirstOrDefault(c => c.OutgoingTransition?.Id == transitionId);
          var toClip = track.Clips.FirstOrDefault(c => c.IncomingTransition?.Id == transitionId);

          if (fromClip == null || toClip == null) return;

          // Create a command to undo this removal
          var removedTransition = fromClip.OutgoingTransition;
          var command = new AddTransitionCommand(fromClip, toClip, removedTransition!);
          command.Undo(); // Actually remove it
          _undoStack.Push(command);
          _redoStack.Clear();
      }

       public void TrimStart(Project project, Clip clip, TimeSpan newStart)
       {
           if (clip == null) return;
           if (!project.Tracks.Any(t => t.Clips.Contains(clip))) return;

           var command = new TrimStartCommand(clip, newStart);
           command.Redo();
           _undoStack.Push(command);
           _redoStack.Clear();
       }

       public void TrimEnd(Project project, Clip clip, TimeSpan newEnd)
       {
           if (clip == null) return;
           if (!project.Tracks.Any(t => t.Clips.Contains(clip))) return;

           var command = new TrimEndCommand(clip, newEnd);
           command.Redo();
           _undoStack.Push(command);
           _redoStack.Clear();
       }

       public void SplitClip(Project project, Clip clip, TimeSpan splitPosition)
       {
           if (clip == null) return;
           if (!project.Tracks.Any(t => t.Clips.Contains(clip))) return;
           if (splitPosition <= clip.TimelineStart || splitPosition >= clip.TimelineStart + clip.Duration) return;

           var trackIndex = clip.TrackIndex;
           var track = project.Tracks[trackIndex];
           
           // Create the right clip
           var rightClip = new Clip
           {
               MediaItemId = clip.MediaItemId,
               Name = clip.Name + " (split)",
               TimelineStart = splitPosition,
               Duration = (clip.TimelineStart + clip.Duration) - splitPosition,
               TrackIndex = trackIndex
           };

           // Adjust the original clip's duration
           var originalDuration = clip.Duration;
           clip.Duration = splitPosition - clip.TimelineStart;

           var command = new SplitClipCommand(project, clip, rightClip, trackIndex, splitPosition);
           command.Redo();
           _undoStack.Push(command);
           _redoStack.Clear();
       }

       public void RippleDelete(Project project, Clip clip)
       {
           if (clip == null) return;
           if (!project.Tracks.Any(t => t.Clips.Contains(clip))) return;

           var trackIndex = clip.TrackIndex;
           var track = project.Tracks[trackIndex];
           var clipIndex = track.Clips.IndexOf(clip);
           
           // Get all clips that come after this one in the same track
           var followingClips = new List<Clip>();
           for (int i = clipIndex + 1; i < track.Clips.Count; i++)
           {
               followingClips.Add(track.Clips[i]);
           }
           
           // Calculate total shift (duration of deleted clip in seconds)
           var totalShift = clip.Duration.TotalSeconds;

           var command = new RippleDeleteCommand(project, clip, trackIndex, followingClips, totalShift);
           command.Redo();
           _undoStack.Push(command);
           _redoStack.Clear();
       }

       public void RollEdit(Project project, Clip leftClip, Clip rightClip, TimeSpan newLeftEnd, TimeSpan newRightStart)
       {
           if (leftClip == null || rightClip == null) return;
           if (!project.Tracks.Any(t => t.Clips.Contains(leftClip)) || !project.Tracks.Any(t => t.Clips.Contains(rightClip))) return;
           if (leftClip.TrackIndex != rightClip.TrackIndex) return;
           if (newLeftEnd <= leftClip.TimelineStart || newRightStart >= rightClip.TimelineStart + rightClip.Duration) return;
           if (newLeftEnd > newRightStart) return; // Prevent overlap

           var command = new RollEditCommand(leftClip, rightClip, newLeftEnd, newRightStart);
           command.Redo();
           _undoStack.Push(command);
           _redoStack.Clear();
       }

       private void ClearUndoRedoStacks(Project project)
       {
           _undoStack.Clear();
           _redoStack.Clear();
       }
}