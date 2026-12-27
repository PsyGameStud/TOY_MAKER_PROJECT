using Core.DI.Dependency;
using Core.Services.SceneLoader;
using Core.Services.Windows;
using Core.UI.Windows.Base;
using Cysharp.Threading.Tasks;
using Game.Progress;
using Game.UI.Windows.Common;
using Game.UI.Windows.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.MainMenu
{
    public class MainMenuWindow : Window
    {
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _exitButton;

        [Inject] private SceneLoadService _sceneLoader;
        [Inject] private WindowService _windows;
        [Inject] private GameProgress _progress;

        public override void Setup()
        {
            _continueButton.onClick.AddListener(OpenWorkshop);
            _startButton.onClick.AddListener(StartNew);
            _settingsButton.onClick.AddListener(() => _windows.Show<SettingsWindow>().Forget());
            _exitButton.onClick.AddListener(ExitGame);
        }

        private void OnEnable() => _continueButton.gameObject.SetActive(_progress is { HasSave: true });

        private void StartNew()
        {
            if (_progress.HasSave)
                _windows.Show<ConfirmWindow, ConfirmArgs>(new ConfirmArgs("menu.new_question", Begin)).Forget();
            else
                Begin();
        }

        private void Begin()
        {
            _progress.StartNew();
            OpenWorkshop();
        }

        private void OpenWorkshop() => _sceneLoader.LoadScene(SceneName.Workshop).Forget();

        private void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
