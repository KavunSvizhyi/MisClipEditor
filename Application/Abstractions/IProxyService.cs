using MisClipEditor.Domain.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public enum ProxyMode { Off, Auto, All }

    public enum ProxyState { None, Queued, Building, Ready, Failed }

    public sealed record ProxyStatus(ProxyState State, double Percent = 0, string? Error = null);
    
    public interface IProxyService
    {
        ProxyMode Mode { get; set; }

        string? Resolve(MediaAsset asset);

        ProxyStatus GetStatus(MediaAsset asset);

        void Ensure(MediaAsset asset);

        void Retry(MediaAsset asset);

        long GetCacheSize();

        void ClearCache();

        event Action<string, ProxyState>? StatusChanged;
    }
}
