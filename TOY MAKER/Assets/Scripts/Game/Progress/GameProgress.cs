using System;
using Core.DI.Dependency;
using Core.Services.Saves;
using Toys.Model;

namespace Game.Progress
{
    /// <summary>Прогресс игрока: деньги, покупки, клиенты, полка и работа на столе. Каждое изменение сразу сохраняется.</summary>
    public sealed class GameProgress : IDependency
    {
        public const string SLOT = "game";
        public const int START_MONEY = 40;
        /// <summary>Мест на полке; ещё одно придержано для последней игрушки.</summary>
        public const int SHELF_SIZE = 12;

        [Inject] private SaveService _saves;

        private GameData _data;

        /// <summary>Поменялись деньги или покупки.</summary>
        public event Action Changed;

        public bool HasSave => _saves.Exists(SLOT);
        public GameData Data => _data ??= _saves.TryLoad(SLOT, out GameData data) ? data : Create();
        public int Money => Data.Money;
        public bool IsShelfFull => Data.Shelf.Count >= SHELF_SIZE;

        public void StartNew()
        {
            _data = Create();
            Save();
            Changed?.Invoke();
        }

        /// <summary>Перечитать с диска при следующем обращении.</summary>
        public void Reload() => _data = null;

        public void Save() => _saves.Save(SLOT, Data);

        private static GameData Create() => new() { Money = START_MONEY };

        // --------------------------------------------------------------------
        #region Goods

        public bool Owns(IGoods goods) => goods.Starter || Data.Owned.Contains(goods.Key());

        public bool CanBuy(IGoods goods) => !Owns(goods) && Money >= goods.Price;

        public bool TryBuy(IGoods goods)
        {
            if (!CanBuy(goods))
                return false;

            Data.Money -= goods.Price;
            Grant(goods);
            return true;
        }

        /// <summary>Отдать даром: выкройку приносит клиент.</summary>
        public void Grant(IGoods goods)
        {
            if (!Owns(goods))
                Data.Owned.Add(goods.Key());
            Save();
            Changed?.Invoke();
        }

        #endregion

        // --------------------------------------------------------------------
        #region Clients

        public ClientRecord GetClient(string id)
        {
            ClientRecord record = Data.Clients.Find(client => client.Id == id);
            if (record == null)
                Data.Clients.Add(record = new ClientRecord { Id = id });
            return record;
        }

        /// <summary>Заказ отдан: визит, ответ, плата и освобождённый стол записываются разом.</summary>
        public void CompleteVisit(string client, int choice, int pay)
        {
            ClientRecord record = GetClient(client);
            record.Visits++;
            if (choice >= 0)
                record.Choice = choice;
            Data.Money += pay;
            Data.Work = new WorkRecord();
            Save();
            Changed?.Invoke();
        }

        #endregion

        // --------------------------------------------------------------------
        #region Work and shelf

        public void StartWork(string client, ToyState toy)
        {
            Data.Work = new WorkRecord { Active = true, Client = client, Toy = toy };
            Save();
        }

        public void SaveStage(int stage)
        {
            Data.Work.Stage = stage;
            Save();
        }

        /// <summary>Игрушка со стола — на полку.</summary>
        public void PutOnShelf()
        {
            Data.Shelf.Add(Data.Work.Toy);
            Data.Work = new WorkRecord();
            Save();
        }

        public void RemoveFromShelf(ToyState toy)
        {
            Data.Shelf.Remove(toy);
            Save();
        }

        #endregion
    }
}
