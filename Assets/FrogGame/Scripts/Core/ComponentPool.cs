using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Minimal reusable pool for prefab instances.</summary>
    public class ComponentPool<T> where T : Component
    {
        private readonly T prefab;
        private readonly Transform parent;
        private readonly Stack<T> inactive = new Stack<T>();

        public ComponentPool(T prefab, Transform parent, int prewarm = 0)
        {
            this.prefab = prefab;
            this.parent = parent;
            for (int i = 0; i < prewarm; i++) Release(Object.Instantiate(prefab, parent));
        }

        public T Get()
        {
            T item = inactive.Count > 0 ? inactive.Pop() : Object.Instantiate(prefab, parent);
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            item.gameObject.SetActive(false);
            inactive.Push(item);
        }
    }
}
