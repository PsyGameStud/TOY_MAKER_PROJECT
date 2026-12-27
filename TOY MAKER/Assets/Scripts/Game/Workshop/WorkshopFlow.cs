using System;
using System.Collections.Generic;
using Core.Services.Configurations.Audio;
using Game.Workshop.Stages;
using UnityEngine;

namespace Game.Workshop
{
    /// <summary>Ведёт игрушку по этапам: раскрой → отверстия → шов → сборка → отделка.</summary>
    public class WorkshopFlow : MonoBehaviour
    {
        /// <summary>Этапов в полной работе над игрушкой.</summary>
        public const int STAGE_COUNT = 5;

        [SerializeField] private Workbench _bench;

        private readonly List<CraftStage> _stages = new();
        private PointerState _last;

        public CraftSession Session { get; private set; }
        public CraftStage Stage { get; private set; }
        public IReadOnlyList<CraftStage> Stages => _stages;
        public int StageIndex => _stages.IndexOf(Stage);
        public Workbench Bench => _bench;

        /// <summary>Откуда берётся ввод: мышь, а в автотесте — робот.</summary>
        public IBenchPointer Pointer { get; set; } = new MousePointer();

        /// <summary>Пауза: стол не принимает ввод (открыто меню).</summary>
        public bool IsPaused { get; set; }

        /// <summary>Сменился этап.</summary>
        public event Action StageChanged;

        /// <summary>Закончена очередная деталь — можно сохранить.</summary>
        public event Action Checkpoint;

        /// <summary>Игрушка готова.</summary>
        public event Action<CraftSession> Finished;

        /// <summary>Шить с начала или с того этапа, на котором остановились.</summary>
        public void Begin(CraftSession session, int stage = 0) =>
            Begin(session, stage, new CutStage(), new PunchStage(), new SewStage(), new AssembleStage(), new FinishStage());

        /// <summary>Только указанные этапы.</summary>
        public void Begin(CraftSession session, params CraftStage[] stages) => Begin(session, 0, stages);

        private void Begin(CraftSession session, int first, params CraftStage[] stages)
        {
            Cancel();
            Session = session;
            _stages.AddRange(stages);
            StartStage(first);
        }

        /// <summary>Убрать работу со стола.</summary>
        public void Cancel()
        {
            Stage?.End();
            Stage = null;
            _stages.Clear();
        }

        private void StartStage(int index)
        {
            Stage = _stages[index];
            Stage.Checkpoint += OnCheckpoint;
            Stage.Begin(_bench, Session);
            StageChanged?.Invoke();
        }

        private void OnCheckpoint() => Checkpoint?.Invoke();

        private void Update()
        {
            if (Stage == null || IsPaused)
                return;

            _last = Pointer.Read();
            Stage.Tick(_last, Time.deltaTime);
            if (!Stage.IsDone)
                return;

            int next = StageIndex + 1;
            Stage.End();
            if (next < _stages.Count)
            {
                _bench.Play(SfxId.UI_Select);
                StartStage(next);
                return;
            }

            CraftSession finished = Session;
            Stage = null;
            _stages.Clear();
            _bench.Play(SfxId.Craft_Finished);
            Finished?.Invoke(finished);
        }

        private void OnDestroy() => Cancel();
    }
}
