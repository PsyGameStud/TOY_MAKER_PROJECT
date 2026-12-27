using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace Core.Foundation.Tweening
{
    /// <summary>
    /// Обновляет все активные твины раз в кадр. Встраивается прямо в PlayerLoop Unity (после Update),
    /// поэтому не нужен ни служебный GameObject, ни DontDestroyOnLoad.
    /// </summary>
    internal static class TweenRunner
    {
        /// <summary>Маркер нашей системы в PlayerLoop.</summary>
        private struct TweenUpdate { }

        private static readonly List<Tween> ACTIVE = new();

        public static int Count => ACTIVE.Count;

        public static void Add(Tween tween)
        {
            ACTIVE.Add(tween);
        }

        public static int Kill(object id, bool complete)
        {
            int killed = 0;

            // Kill может вызвать колбэки, которые создают новые твины, — идём по снимку.
            foreach (Tween tween in ACTIVE.ToArray())
            {
                if (!tween.IsActive || !Equals(tween.Id, id))
                    continue;

                tween.Kill(complete);
                killed++;
            }

            return killed;
        }

        public static void KillAll()
        {
            foreach (Tween tween in ACTIVE.ToArray())
                tween.Kill();

            ACTIVE.Clear();
        }

        // SubsystemRegistration срабатывает при каждом входе в Play Mode, в том числе
        // с выключенным Domain Reload, — поэтому здесь же сбрасываем состояние.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            ACTIVE.Clear();

            PlayerLoopSystem root = PlayerLoop.GetCurrentPlayerLoop();
            if (Contains(root))
                return;

            for (int i = 0; i < root.subSystemList.Length; i++)
            {
                if (root.subSystemList[i].type != typeof(Update))
                    continue;

                PlayerLoopSystem update = root.subSystemList[i];
                var systems = new List<PlayerLoopSystem>(update.subSystemList ?? new PlayerLoopSystem[0])
                {
                    new() { type = typeof(TweenUpdate), updateDelegate = Tick }
                };
                update.subSystemList = systems.ToArray();
                root.subSystemList[i] = update;
                break;
            }

            PlayerLoop.SetPlayerLoop(root);
        }

        private static bool Contains(PlayerLoopSystem system)
        {
            if (system.type == typeof(TweenUpdate))
                return true;

            if (system.subSystemList == null)
                return false;

            foreach (PlayerLoopSystem child in system.subSystemList)
            {
                if (Contains(child))
                    return true;
            }

            return false;
        }

        private static void Tick()
        {
            if (ACTIVE.Count == 0)
                return;

#if UNITY_EDITOR
            // PlayerLoop живёт и вне Play Mode — там твины не крутим.
            if (!Application.isPlaying)
                return;
#endif

            float deltaTime = Time.deltaTime;
            float unscaledDeltaTime = Time.unscaledDeltaTime;

            // Твины, созданные во время обновления, начнут двигаться со следующего кадра.
            int count = ACTIVE.Count;
            for (int i = 0; i < count; i++)
                ACTIVE[i].Update(deltaTime, unscaledDeltaTime);

            ACTIVE.RemoveAll(tween => !tween.IsActive);
        }
    }
}
