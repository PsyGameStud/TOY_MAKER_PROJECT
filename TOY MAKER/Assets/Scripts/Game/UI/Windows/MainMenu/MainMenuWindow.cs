using Core.DI.Dependency;
using Core.Services.SceneLoader;
using Core.UI.Windows.Base;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.MainMenu
{
    public class MainMenuWindow : Window
    {
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _exitButton;

        [Inject] private SceneLoadService _sceneLoader;

        public override void Setup()
        {
            _startButton.onClick.AddListener(StartGame);
            _settingsButton.onClick.AddListener(OpenSettings);
            _exitButton.onClick.AddListener(ExitGame);
        }

        private void StartGame() => _sceneLoader.LoadScene(SceneName.Workshop).Forget();

        private void OpenSettings()
        {
            
        }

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
