using Core.DI.DependencyRegistrators;
using Core.Services.Configurations.Audio;
using Core.Services.Configurations.Windows;
using UnityEngine;

namespace Game.Registrators
{
    public class GlobalConfigsRegistrator : ConfigRegistrator
    {
        [SerializeField] private WindowConfig _windowConfig;
        [SerializeField] private AudioConfig _audioConfig;
        
        protected override void RegisterDependency()
        {
            RegisterConfig<WindowConfig>(_windowConfig);
            RegisterConfig<AudioConfig>(_audioConfig);
        }
    }
}
