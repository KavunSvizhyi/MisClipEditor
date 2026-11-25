using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels;
using MisClipEditor.Desktop.ViewModels.Export;
using MisClipEditor.Desktop.ViewModels.Help;
using MisClipEditor.Desktop.ViewModels.Settings;
using MisClipEditor.Desktop.ViewModels.Shell;
using MisClipEditor.Desktop.ViewModels.Start;
using MisClipEditor.Desktop.ViewModels.Workspace;
using MisClipEditor.Desktop.ViewModels.Workspace.Inspector;
using MisClipEditor.Desktop.ViewModels.Workspace.Panels;
using MisClipEditor.Desktop.ViewModels.Workspace.Player;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.Composition
{
    public static class ViewModelRegistration
    {
        public static IServiceCollection AddPresentation(this IServiceCollection services)
        {
            // UI-сервіси
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<IFilePickerService, FilePickerService>();
            services.AddSingleton<IUnsavedChangesGuard, UnsavedChangesGuard>();
            services.AddSingleton<IShellService, ShellService>();
            services.AddSingleton<IExportDialogService, ExportDialogService>();
            services.AddSingleton<IRecentProjectsService>(_ => new JsonRecentProjectsService());
            services.AddSingleton<IProjectFileService, ProjectFileService>();
            services.AddSingleton<IHelpWindowService, HelpWindowService>();
            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<ISettingsWindowService, SettingsWindowService>();
            services.AddSingleton<ProxyCoordinator>();
            services.AddSingleton<IAutosaveService, AutosaveService>();
            services.AddSingleton<IProjectThumbnailService, ProjectThumbnailService>();

            // Providers
            services.AddSingleton<IObjectImageProvider, ObjectImageProvider>();

            // ViewModel
            services.AddSingleton<MainWindowViewModel>();
            services.AddSingleton<HeaderViewModel>();
            services.AddSingleton<StartViewModel>();

            services.AddSingleton<WorkspaceViewModel>();
            services.AddSingleton<NavigationRailViewModel>();
            services.AddSingleton<MediaPanelViewModel>();
            services.AddSingleton<EffectsPanelViewModel>();
            services.AddSingleton<TransitionsPanelViewModel>();
            services.AddSingleton<ObjectsPanelViewModel>();
            services.AddSingleton<PlayerViewModel>();
            services.AddSingleton<TimelineViewModel>();
            services.AddSingleton<ClipTransformViewModel>();
            services.AddSingleton<ObjectInspectorViewModel>();

            //UI-елементи
            services.AddSingleton<IThumbnailCache, ThumbnailCache>();
            services.AddSingleton<InspectorViewModel>();

            // Інші вікна
            services.AddTransient<ExportViewModel>();
            services.AddTransient<HelpViewModel>();
            services.AddTransient<SettingsViewModel>();

            return services;
        }
    }
}
