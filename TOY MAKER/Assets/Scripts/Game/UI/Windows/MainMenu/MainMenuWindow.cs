using Core.UI.Windows.Base;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.MainMenu
{
    public class MainMenuWindow : Window
    {
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _exitButton;


        public override void Setup()
        {
            _startButton.onClick.AddListener(StartGame);
            _settingsButton.onClick.AddListener(OpenSettings);
            _exitButton.onClick.AddListener(ExitGame);
        }

        private void StartGame()
        {
        }

        private void OpenSettings()
        {
            
        }

        private void ExitGame()
        {
            
        }
    }
}
