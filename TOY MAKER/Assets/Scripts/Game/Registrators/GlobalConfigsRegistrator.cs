using Core.DI.DependencyRegistrators;
using Core.Services.Configurations.Audio;
using Core.Services.Configurations.Localization;
using Core.Services.Configurations.Windows;
using Game.Workshop;
using UnityEngine;

namespace Game.Registrators
{
    public class GlobalConfigsRegistrator : ConfigRegistrator
    {
        [SerializeField] private WindowConfig _windowConfig;
        [SerializeField] private AudioConfig _audioConfig;
        [SerializeField] private LocalizationConfig _localizationConfig;
        [SerializeField] private WorkshopCatalog _workshopCatalog;
        
        protected override void RegisterDependency()
        {
            RegisterConfig<WindowConfig>(_windowConfig);
            RegisterConfig<AudioConfig>(_audioConfig);
            RegisterConfig<LocalizationConfig>(_localizationConfig);
            RegisterConfig<WorkshopCatalog>(_workshopCatalog);
        }
    }
}
