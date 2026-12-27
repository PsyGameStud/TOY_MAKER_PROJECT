using System;
using System.Collections.Generic;
using Core.DI.Scopes;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Core.DI.DependencyRegistrators
{
    /// <summary>
    /// Кладёт сервисы и конфиги в scope: глобальный (живёт всю игру) или scope своей сцены.
    /// Регистрация — в Awake; инициализацию всего scope (в порядке зависимостей) запускает
    /// SceneInjector после Awake всех объектов сцены, а Start регистратора — страховка
    /// для регистраторов, созданных уже после загрузки сцены.
    /// </summary>
    public abstract class DependencyRegistrator : MonoBehaviour
    {
        [SerializeField] private ScopeType _scopeType;

        protected readonly List<Type> RegisteredTypes = new();

        /// <summary>Scope, в который регистрирует этот регистратор.</summary>
        protected DependencyScope Scope { get; private set; }

#if UNITY_EDITOR
        private void Reset()
        {
            OnScopeValueChanged();
        }

        private void OnScopeValueChanged()
        {
            string str = gameObject.name;
            int startBracket = str.IndexOf('[');
            int endBracket = str.IndexOf(']');

            if (startBracket != -1 && endBracket != -1)
                str = str.Remove(startBracket, endBracket - startBracket + 1);
            else
                str = " " + str;

            switch (_scopeType)
            {
                case ScopeType.Global:
                    gameObject.name = "[GLOBAL]" + str;
                    break;
                case ScopeType.Scene:
                    gameObject.name = "[SCENE]" + str;
                    break;
            }
        }
#endif

        private void Awake()
        {
            Scope = _scopeType == ScopeType.Global
                ? Container.Global
                : Container.GetSceneScope(gameObject.scene, create: true);

            if (_scopeType == ScopeType.Global)
                DontDestroyOnLoad(this);

            RegisterDependency();
        }

        private void Start()
        {
            Container.InitializeAsync(gameObject.scene).Forget(exception => Debug.LogException(exception));
        }

        private void OnDestroy()
        {
            UnregisterDependency();
        }

        protected virtual void RegisterDependency() {}

        protected virtual void UnregisterDependency() {}

        private enum ScopeType
        {
            Scene,
            Global
        }
    }
}
