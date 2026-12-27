using Core.DI.DependencyRegistrators;

namespace Game.Registrators
{
    public class SceneComponentRegistrator : ComponentRegistrator
    {
        /// <summary>
        /// Этот класс скорее как пример
        /// Под каждую сцену можно создать свой собственный регистратор,
        /// который будет добавлять сервисы под уникальную задачу игровой сцены
        /// </summary>
        
        protected override void RegisterDependency()
        {

        }
    }
}
