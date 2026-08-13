using System;
using System.Threading.Tasks;
using WilliAIEditorPro.Core.Models;

namespace WilliAIEditorPro.Core.Services;

public interface IProjectService
{
    Project CreateProject(string name, ProjectSettings? settings = null);
    Task<Project?> LoadProjectAsync(string filePath);
    Task SaveProjectAsync(Project project, string filePath);
    Task<MediaItem> ImportMediaAsync(string filePath);
    void AddTrack(Project project, Track track);
    void AddClip(Project project, Clip clip, int trackIndex);
    void AddTransition(Project project, Transition transition, int trackIndex);
    void RemoveTransition(Project project, Guid transitionId, int trackIndex);
    void Undo(Project project);
    void Redo(Project project);
    void RecordChange(Project project, object target, string propertyName, object oldValue);
    void TrimStart(Project project, Clip clip, TimeSpan newStart);
    void TrimEnd(Project project, Clip clip, TimeSpan newEnd);
    void SplitClip(Project project, Clip clip, TimeSpan splitPosition);
    void RippleDelete(Project project, Clip clip);
    void RollEdit(Project project, Clip leftClip, Clip rightClip, TimeSpan newLeftEnd, TimeSpan newRightStart);
}