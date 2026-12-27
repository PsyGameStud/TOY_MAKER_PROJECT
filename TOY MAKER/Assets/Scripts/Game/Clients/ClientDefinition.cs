using System;
using System.Collections.Generic;
using Toys.Model;
using UnityEngine;

namespace Game.Clients
{
    public enum Mood
    {
        Neutral,
        Happy,
        Sad,
    }

    /// <summary>
    /// Клиент: портреты и заказы по порядку. Реплики лежат в таблице текстов под ключами client.{id}.…:
    /// good, miss, rough — отзыв о работе; {визит}.hello, .wish, .w1…, .none — разговор и пожелание;
    /// {визит}.choice, .a, .b, .ans.a, .ans.b — главный вопрос. После ответа визиты начинаются с .hello.a или .hello.b,
    /// последний заканчивается .end.a или .end.b.
    /// </summary>
    [CreateAssetMenu(menuName = "Toys / Client", fileName = "Client_")]
    public class ClientDefinition : ScriptableObject
    {
        [Tooltip("Хранится в сохранениях и входит в ключи текстов — не менять.")]
        [SerializeField] private string _id;
        [SerializeField] private Sprite _neutral;
        [SerializeField] private Sprite _happy;
        [SerializeField] private Sprite _sad;
        [Tooltip("Приходит, когда закончились истории всех остальных. Выкройку выбирает игрок, игрушка остаётся у него.")]
        [SerializeField] private bool _finale;
        [SerializeField] private List<VisitDefinition> _visits = new();

        public string Id => _id;
        public string NameKey => Key("name");
        public bool IsFinale => _finale;
        public IReadOnlyList<VisitDefinition> Visits => _visits;

        public string Key(string line) => $"client.{_id}.{line}";

        public Sprite GetPortrait(Mood mood) => mood switch
        {
            Mood.Happy when _happy != null => _happy,
            Mood.Sad when _sad != null => _sad,
            _ => _neutral,
        };
    }

    [Serializable]
    public class VisitDefinition
    {
        public ToyBlueprint Blueprint;
        [Min(0)] public int Pay = 60;
        [Tooltip("Чёткие условия: их проверяет игра.")]
        public List<OrderCondition> Conditions = new();
        [Tooltip("Чем можно угадать размытое пожелание; каждому — своя реплика .w1, .w2…")]
        public List<OrderCondition> Wishes = new();
        [Tooltip("В конце визита клиент задаёт вопрос, от которого зависит его финал.")]
        public bool AsksChoice;
    }

    public enum OrderConditionType
    {
        /// <summary>Кожа выкройки Pattern; пусто — всей игрушки.</summary>
        Leather = 0,
        /// <summary>Нить хотя бы одной части.</summary>
        Thread = 1,
        /// <summary>Не меньше Count таких деталей.</summary>
        Accessory = 2,
        /// <summary>Все края одной краской.</summary>
        EdgeDye = 3,
        /// <summary>Ровные швы.</summary>
        NeatSeams = 4,
    }

    [Serializable]
    public class OrderCondition
    {
        public OrderConditionType Type;
        public SupplyDefinition Supply;
        public string Pattern;
        [Min(1)] public int Count = 1;
    }
}
