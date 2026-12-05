using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Projects;
using MisClipEditor.Desktop.Services.Contracts;

namespace MisClipEditor.Desktop.Services
{
    public sealed class ProxyCoordinator(IProxyService proxies, ProjectSession session, ISettingsService settings)
    {
        private readonly HashSet<(Guid Id, string Path)> _known = [];
        private Guid? _projectId;
        private bool _started;

        public void Start()
        {
            if (_started) return;
            _started = true;

            proxies.Mode = settings.Current.ProxyMode;

            settings.Changed += OnSettingsChanged;
            session.Changed += CheckAssets;
            CheckAssets();
        }

        private void OnSettingsChanged()
        {
            if (proxies.Mode == settings.Current.ProxyMode) 
                return;

            proxies.Mode = settings.Current.ProxyMode;
            _known.Clear(); 
            CheckAssets();
        }

        private void CheckAssets()
        {
            if (session.Current is not { } project)
            {
                _projectId = null;
                _known.Clear();
                return;
            }

            if (_projectId != project.Id)
            {
                _projectId = project.Id;
                _known.Clear();
            }

            foreach (var asset in project.Assets)
            {
                if (_known.Add((asset.Id, asset.FilePath)))
                    proxies.Ensure(asset);
            }
        }
    }
}
