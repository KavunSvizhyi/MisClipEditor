using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Rendering;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Services
{
    public sealed class ProjectService(
        IProjectRepository repository,
        IVideoRenderer renderer,
        ProjectSession session)
    {
        public async Task RecoverAsync(string recoveryFilePath, string? originalPath, CancellationToken ct = default)
        {
            var project = await repository.LoadAsync(recoveryFilePath, ct);
            session.Open(project, originalPath, isDirty: true);
        }

        public VideoProject Create(string name, ProjectSettings? settings = null)
        {
            var project = new VideoProject(name, settings ?? ProjectSettings.Default);
            session.Open(project);
            return project;
        }

        public void Rename(string name)
        {
            session.Require().Rename(name);
            session.NotifyChanged(description: "Rename project");
        }

        public async Task SaveAsync(string? filePath = null, CancellationToken ct = default)
        {
            var project = session.Require();
            var path = filePath ?? session.FilePath
                ?? throw new InvalidOperationException("A file path was not found.");

            await repository.SaveAsync(project, path, ct);
            session.MarkSaved(path);
        }

        public async Task LoadAsync(string filePath, CancellationToken ct = default)
        {
            var project = await repository.LoadAsync(filePath, ct);
            session.Open(project, filePath);
        }

        public Task RenderAsync(
            string outputPath,
            RenderSettings settings,
            IProgress<RenderProgress>? progress = null,
            CancellationToken ct = default)
        {
            var project = session.Require();
            if (project.Timeline.Duration == TimeSpan.Zero)
                throw new InvalidOperationException("Timeline is empty.");

            return renderer.RenderAsync(new RenderRequest(project, outputPath, settings), progress, ct);
        }

        public void Close() => session.Close();
    }
}
