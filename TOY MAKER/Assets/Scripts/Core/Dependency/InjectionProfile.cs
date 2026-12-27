using System;
using System.Collections.Generic;
using System.Reflection;

namespace Core.DI.Dependency
{
    /// <summary>
    /// Разобранное описание [Inject]-точек одного типа: какие поля, свойства и методы
    /// нужно заполнить и в каком порядке. Строится рефлексией один раз на тип и кешируется,
    /// поэтому инъекция в тысячу объектов одного типа стоит один разбор.
    ///
    /// Не зависит от UnityEngine — логику можно проверять обычными тестами.
    /// </summary>
    internal sealed class InjectionProfile
    {
        private const BindingFlags FLAGS =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static readonly InjectionProfile Empty =
            new(Array.Empty<InjectionMember>(), Array.Empty<InjectionMethod>());

        /// <summary>
        /// Сообщения об ошибках разметки (readonly-поле, свойство без сеттера и т.п.).
        /// Вызывается один раз на тип — в момент построения профиля.
        /// </summary>
        public static Action<string> Diagnostics;

        private static Dictionary<Type, InjectionProfile> _cache = new();

        public readonly InjectionMember[] Members;
        public readonly InjectionMethod[] Methods;

        public bool IsEmpty => Members.Length == 0 && Methods.Length == 0;

        private InjectionProfile(InjectionMember[] members, InjectionMethod[] methods)
        {
            Members = members;
            Methods = methods;
        }

        public static InjectionProfile Get(Type type)
        {
            if (_cache.TryGetValue(type, out InjectionProfile profile))
                return profile;

            profile = Build(type);
            _cache.Add(type, profile);
            return profile;
        }

        public static void ClearCache() => _cache = new Dictionary<Type, InjectionProfile>();

        private static InjectionProfile Build(Type type)
        {
            List<InjectionMember> members = new();
            List<InjectionMethod> methods = new();

            List<InjectionMember> levelMembers = new();
            List<InjectionMethod> levelMethods = new();

            // Переопределённые методы и сеттеры: идём от производного типа к базовому,
            // поэтому первым встречается самый производный вариант — базовые пропускаем.
            HashSet<MethodInfo> handledOverrides = new();

            for (Type current = type; current != null && current != typeof(object); current = current.BaseType)
            {
                levelMembers.Clear();
                levelMethods.Clear();

                CollectFields(current, levelMembers);
                CollectProperties(current, levelMembers, handledOverrides);
                CollectMethods(current, levelMethods, handledOverrides);

                // Зависимости базового класса заполняются первыми.
                members.InsertRange(0, levelMembers);
                methods.InsertRange(0, levelMethods);
            }

            if (members.Count == 0 && methods.Count == 0)
                return Empty;

            return new InjectionProfile(members.ToArray(), methods.ToArray());
        }

        private static void CollectFields(Type type, List<InjectionMember> output)
        {
            foreach (FieldInfo field in type.GetFields(FLAGS))
            {
                InjectAttribute attribute = field.GetCustomAttribute<InjectAttribute>();
                if (attribute == null)
                    continue;

                if (field.IsInitOnly)
                {
                    Report($"[Inject] on readonly field '{Describe(field.DeclaringType, field.Name)}' is not supported — remove the readonly modifier.");
                    continue;
                }

                output.Add(new InjectionMember(field, attribute.Optional));
            }
        }

        private static void CollectProperties(Type type, List<InjectionMember> output, HashSet<MethodInfo> handledOverrides)
        {
            foreach (PropertyInfo property in type.GetProperties(FLAGS))
            {
                // inherit: true — переопределённое свойство наследует атрибут базового.
                InjectAttribute attribute = property.GetCustomAttribute<InjectAttribute>(true);
                if (attribute == null)
                    continue;

                if (property.GetIndexParameters().Length > 0)
                {
                    Report($"[Inject] on indexer '{Describe(property.DeclaringType, property.Name)}' is not supported.");
                    continue;
                }

                MethodInfo setter = property.GetSetMethod(true);
                if (setter == null)
                {
                    Report($"[Inject] property '{Describe(property.DeclaringType, property.Name)}' has no setter.");
                    continue;
                }

                if (!handledOverrides.Add(setter.GetBaseDefinition()))
                    continue;

                output.Add(new InjectionMember(property, setter, attribute.Optional));
            }
        }

        private static void CollectMethods(Type type, List<InjectionMethod> output, HashSet<MethodInfo> handledOverrides)
        {
            foreach (MethodInfo method in type.GetMethods(FLAGS))
            {
                if (method.IsSpecialName)
                    continue;

                // inherit: true — override без атрибута всё равно считается точкой внедрения.
                InjectAttribute attribute = method.GetCustomAttribute<InjectAttribute>(true);
                if (attribute == null)
                    continue;

                if (method.IsGenericMethodDefinition)
                {
                    Report($"[Inject] on generic method '{Describe(method.DeclaringType, method.Name)}' is not supported.");
                    continue;
                }

                // Виртуальный метод объявлен в базовом классе и переопределён в производном:
                // вызвать нужно один раз, самую производную реализацию.
                if (!handledOverrides.Add(method.GetBaseDefinition()))
                    continue;

                ParameterInfo[] parameters = method.GetParameters();
                InjectionParameter[] injectionParameters = new InjectionParameter[parameters.Length];
                bool supported = true;

                for (int i = 0; i < parameters.Length; i++)
                {
                    ParameterInfo parameter = parameters[i];

                    if (parameter.ParameterType.IsByRef)
                    {
                        Report($"[Inject] method '{Describe(method.DeclaringType, method.Name)}' has a ref/out parameter '{parameter.Name}' — not supported.");
                        supported = false;
                        break;
                    }

                    InjectAttribute parameterAttribute = parameter.GetCustomAttribute<InjectAttribute>();
                    bool optional = attribute.Optional
                                    || parameter.HasDefaultValue
                                    || (parameterAttribute != null && parameterAttribute.Optional);

                    injectionParameters[i] = new InjectionParameter(parameter, optional);
                }

                if (supported)
                    output.Add(new InjectionMethod(method, injectionParameters));
            }
        }

        private static string Describe(Type type, string member) => $"{type?.Name}.{member}";

        private static void Report(string message) => Diagnostics?.Invoke(message);
    }

    /// <summary>Поле или свойство, помеченное [Inject].</summary>
    internal readonly struct InjectionMember
    {
        public readonly Type ValueType;
        public readonly Type DeclaringType;
        public readonly string Name;
        public readonly bool Optional;

        private readonly FieldInfo _field;
        private readonly MethodInfo _setter;

        public InjectionMember(FieldInfo field, bool optional)
        {
            _field = field;
            _setter = null;
            ValueType = field.FieldType;
            DeclaringType = field.DeclaringType;
            Name = field.Name;
            Optional = optional;
        }

        public InjectionMember(PropertyInfo property, MethodInfo setter, bool optional)
        {
            _field = null;
            _setter = setter;
            ValueType = property.PropertyType;
            DeclaringType = property.DeclaringType;
            Name = property.Name;
            Optional = optional;
        }

        public void SetValue(object target, object value)
        {
            if (_field != null)
                _field.SetValue(target, value);
            else
                _setter.Invoke(target, new[] { value });
        }
    }

    /// <summary>Метод, помеченный [Inject]: аргументы разрешаются из контейнера.</summary>
    internal readonly struct InjectionMethod
    {
        public readonly MethodInfo Method;
        public readonly InjectionParameter[] Parameters;

        public InjectionMethod(MethodInfo method, InjectionParameter[] parameters)
        {
            Method = method;
            Parameters = parameters;
        }

        public string Name => Method.Name;
        public Type DeclaringType => Method.DeclaringType;
    }

    /// <summary>Параметр [Inject]-метода.</summary>
    internal readonly struct InjectionParameter
    {
        public readonly Type Type;
        public readonly string Name;
        public readonly bool Optional;
        public readonly object FallbackValue;

        public InjectionParameter(ParameterInfo parameter, bool optional)
        {
            Type = parameter.ParameterType;
            Name = parameter.Name;
            Optional = optional;

            if (parameter.HasDefaultValue)
                FallbackValue = parameter.DefaultValue;
            else if (parameter.ParameterType.IsValueType)
                FallbackValue = Activator.CreateInstance(parameter.ParameterType);
            else
                FallbackValue = null;
        }
    }
}
