using Core.DI.DependencyRegistrators;
using Core.Services.Audio;
using Core.Services.Coroutines;
using Core.Services.EventBus;
using Core.Services.Input;
using Core.Services.Localization;
using Core.Services.Saves;
using Core.Services.SceneLoader;
using Core.Services.Settings;
using Core.Services.Windows;
using Game.Progress;
using Game.UI.Windows.Loading;
using UnityEngine;

namespace Game.Registrators
{
    public class GlobalComponentsRegistrator : ComponentRegistrator
    {
        [Space(20)]
        [SerializeField] private InputService _inputService;
        [SerializeField] private CoroutineRunner _coroutineRunner;
        [SerializeField] private AudioService _audioService;
        
        protected override void RegisterDependency()
        {
            // Сервис ввода — ещё и источник кнопки «назад» для окон.
            RegisterMonoServiceFromPrefab(_inputService, typeof(InputService), typeof(IBackButtonSource));
            RegisterMonoServiceFromPrefab<CoroutineRunner>(_coroutineRunner);
            RegisterMonoServiceFromPrefab<AudioService>(_audioService);
            
            RegisterNonMonoService<CursorService>(new CursorService());
            RegisterNonMonoService<WindowService>(new WindowService());
            RegisterNonMonoService<SceneLoadService>(new SceneLoadService());
            RegisterNonMonoService<ILoadingScreen>(new WindowLoadingScreen<LoadingWindow>());
            RegisterNonMonoService<EventBusService>(new EventBusService());
            RegisterNonMonoService<LocalizationService>(new LocalizationService());
            RegisterNonMonoService<SettingsService>(new SettingsService());
            RegisterNonMonoService<SaveService>(new SaveService());
            RegisterNonMonoService<GameProgress>(new GameProgress());
        }
    }
}
