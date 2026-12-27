using System;
using System.Collections.Generic;
using Toys.Model;

namespace Game.Workshop.Stages
{
    /// <summary>
    /// Этап пошива. Меняет <see cref="CraftSession.State"/>, а всё, что показывает на столе, создаёт в Enter и убирает в Exit.
    /// </summary>
    public abstract class CraftStage
    {
        protected Workbench Bench { get; private set; }
        protected CraftSession Session { get; private set; }

        /// <summary>Имя этапа для ключей текстов: stage.cut, stage.punch…</summary>
        public abstract string Id { get; }

        /// <summary>Ключ подсказки, что делать сейчас.</summary>
        public string Hint { get; private set; }

        /// <summary>0..1 внутри этапа.</summary>
        public virtual float Progress => 0f;

        public bool IsDone { get; private set; }

        /// <summary>Поменялось то, что показывает интерфейс: подсказка, выбор, кнопки.</summary>
        public event Action Changed;

        /// <summary>Закончена деталь: результат уже лежит в <see cref="CraftSession.State"/>.</summary>
        public event Action Checkpoint;

        // ------------------------------ Выбор материала ------------------------------
        private static readonly IReadOnlyList<SupplyDefinition> NoChoices = Array.Empty<SupplyDefinition>();

        public virtual IReadOnlyList<SupplyDefinition> Choices => NoChoices;
        public virtual SupplyDefinition Choice => null;
        public virtual void Choose(SupplyDefinition supply) { }

        // ------------------------------ Вкладки ------------------------------
        /// <summary>Ключи вкладок этапа; пусто — вкладок нет.</summary>
        public virtual IReadOnlyList<string> Tabs => Array.Empty<string>();
        public virtual int Tab => 0;
        public virtual void SelectTab(int index) { }

        // ------------------------------ Кнопки ------------------------------
        /// <summary>Есть что распороть.</summary>
        public virtual bool CanUnpick => false;
        public virtual void Unpick() { }

        /// <summary>Этап заканчивает сам игрок кнопкой «Готово».</summary>
        public virtual bool CanFinish => false;
        public virtual void Finish() { }

        public void Begin(Workbench bench, CraftSession session)
        {
            Bench = bench;
            Session = session;
            Enter();
        }

        public void End() => Exit();

        protected abstract void Enter();
        public abstract void Tick(in PointerState pointer, float deltaTime);
        protected abstract void Exit();

        /// <summary>
        /// Что нужно сделать мышью прямо сейчас. По этому подсказывает призрачная рука, если игрок замешкался,
        /// и этим же проходит игру автотест.
        /// </summary>
        /// <param name="current">Где мышь сейчас и нажата ли — для жестов из нескольких движений.</param>
        /// <returns>false — ждём анимацию или решения игрока.</returns>
        public abstract bool Guide(in PointerState current, out PointerState next);

        protected void SetHint(string key)
        {
            if (Hint == key)
                return;
            Hint = key;
            NotifyChanged();
        }

        protected void NotifyChanged() => Changed?.Invoke();

        protected void SaveProgress() => Checkpoint?.Invoke();

        protected void Complete()
        {
            IsDone = true;
            NotifyChanged();
        }
    }
}
