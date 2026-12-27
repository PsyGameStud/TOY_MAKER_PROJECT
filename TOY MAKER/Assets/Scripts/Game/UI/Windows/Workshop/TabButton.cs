using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Workshop
{
    public class TabButton : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _normal = Color.white;
        [SerializeField] private Color _active = Color.yellow;

        public event Action Clicked;

        private void Awake() => _button.onClick.AddListener(() => Clicked?.Invoke());

        public void Show(string label, bool active)
        {
            _label.text = label;
            _background.color = active ? _active : _normal;
        }
    }
}
