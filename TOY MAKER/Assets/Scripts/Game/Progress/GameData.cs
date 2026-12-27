using System;
using System.Collections.Generic;
using Toys.Model;

namespace Game.Progress
{
    /// <summary>Сохранение игры. Имена полей входят в файл — переименование ломает старые сохранения.</summary>
    [Serializable]
    public class GameData
    {
        public int Version = 1;
        public int Money;
        /// <summary>Купленное и подаренное: «Раздел/id».</summary>
        public List<string> Owned = new();
        public List<ClientRecord> Clients = new();
        public List<ToyState> Shelf = new();
        public WorkRecord Work = new();
    }

    [Serializable]
    public class ClientRecord
    {
        public string Id;
        /// <summary>Сколько заказов выполнено.</summary>
        public int Visits;
        /// <summary>Что игрок ответил на главный вопрос клиента: 0 или 1; -1 — ещё не спрашивали.</summary>
        public int Choice = -1;
    }

    /// <summary>Игрушка на столе.</summary>
    [Serializable]
    public class WorkRecord
    {
        public bool Active;
        /// <summary>Пусто — игрок шьёт для себя.</summary>
        public string Client;
        /// <summary>Номер этапа; больше последнего — игрушка готова, осталось отдать.</summary>
        public int Stage;
        public ToyState Toy = new();
    }
}
