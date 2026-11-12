using MisClipEditor.Application.Projects;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Tests
{
    public class ProjectSessionTests
    {
        private static VideoProject NewProject(string name = "P") => new(name, ProjectSettings.Default);

        [Fact]
        public void NewSession_NoProject()
        {
            var session = new ProjectSession();

            Assert.Null(session.Current);
            Assert.Null(session.FilePath);
            Assert.False(session.IsDirty);
        }

        [Fact]
        public void Require_NoProject() =>
            Assert.Throws<InvalidOperationException>(() => new ProjectSession().Require());

        [Fact]
        public void Open_CorrectWorkflow()
        {
            var session = new ProjectSession();
            var project = NewProject();
            var raised = 0;
            session.Changed += () => raised++;

            session.Open(project, @"C:\p.vep");

            Assert.Same(project, session.Current);
            Assert.Same(project, session.Require());
            Assert.Equal(@"C:\p.vep", session.FilePath);
            Assert.False(session.IsDirty);
            Assert.Equal(1, raised);
        }

        [Fact]
        public void Open_ResetsFlags()
        {
            var session = new ProjectSession();
            session.Open(NewProject(), @"C:\old.vep");
            session.NotifyChanged();
            Assert.True(session.IsDirty);

            session.Open(NewProject("Other"));

            Assert.False(session.IsDirty);
            Assert.Null(session.FilePath);
        }

        [Fact]
        public void NotifyChanged_MarksDirty()
        {
            var session = new ProjectSession();
            session.Open(NewProject());
            var raised = 0;
            session.Changed += () => raised++;

            session.NotifyChanged();

            Assert.True(session.IsDirty);
            Assert.Equal(1, raised);
        }

        [Fact]
        public void MarkSaved_UnMarksDirty()
        {
            var session = new ProjectSession();
            session.Open(NewProject());
            session.NotifyChanged();
            var raised = 0;
            session.Changed += () => raised++;

            session.MarkSaved(@"C:\saved.vep");

            Assert.Equal(@"C:\saved.vep", session.FilePath);
            Assert.False(session.IsDirty);
            Assert.Equal(1, raised);
        }
    }
}
