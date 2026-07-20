using System;
using System.Collections.Concurrent;

namespace CitosIALib.Tools
{
    public sealed class ConcurrentPool
    {
        private readonly ConcurrentDictionary<Type, ConcurrentStack<IResettable>> concurrentPool =
            new ConcurrentDictionary<Type, ConcurrentStack<IResettable>>();

        public ResettableType Get<ResettableType>(params object[] parameters)
            where ResettableType : IResettable
        {
            Type resettableType = typeof(ResettableType);

            ConcurrentStack<IResettable> stack = concurrentPool.GetOrAdd(resettableType, _ => new ConcurrentStack<IResettable>());
            ResettableType value;

            if (stack.TryPop(out IResettable resettable))
            {
                value = (ResettableType)resettable;
            }
            else
            {
                value = (ResettableType)Activator.CreateInstance(resettableType);
            }

            value.Assign(parameters);
            return value;
        }

        public void Release<ResettableType>(ResettableType ressettable) where ResettableType : IResettable 
        {
            ConcurrentStack<IResettable> stack = concurrentPool.GetOrAdd(typeof(ResettableType), _ => new ConcurrentStack<IResettable>());

            ressettable.Reset();
            stack.Push(ressettable);
        }
    }
}
