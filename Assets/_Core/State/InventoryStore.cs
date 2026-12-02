using System;
using System.Collections.Generic;

namespace Perceptron.Core.State
{
    /// <summary>
    /// Pure C# inventory for data crystals, repair parts, and island resources.
    /// </summary>
    public sealed class InventoryStore
    {
        private readonly Dictionary<string, int> _items = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public int GetQuantity(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return 0;
            return _items.TryGetValue(itemId.Trim(), out int qty) ? qty : 0;
        }

        public int AddItem(string itemId, int amount)
        {
            if (string.IsNullOrWhiteSpace(itemId) || amount <= 0) return GetQuantity(itemId);
            string key = itemId.Trim();
            int next = GetQuantity(key) + amount;
            _items[key] = next;
            return next;
        }

        public bool TryConsumeItem(string itemId, int amount)
        {
            if (string.IsNullOrWhiteSpace(itemId) || amount <= 0) return false;
            string key = itemId.Trim();
            int current = GetQuantity(key);
            if (current < amount) return false;
            int rem = current - amount;
            if (rem == 0) _items.Remove(key);
            else _items[key] = rem;
            return true;
        }

        public IReadOnlyDictionary<string, int> ExportItems() => new Dictionary<string, int>(_items, StringComparer.OrdinalIgnoreCase);

        public void ImportItems(IEnumerable<KeyValuePair<string, int>> items)
        {
            _items.Clear();
            if (items == null) return;
            foreach (KeyValuePair<string, int> kv in items)
            {
                if (!string.IsNullOrWhiteSpace(kv.Key) && kv.Value > 0)
                {
                    _items[kv.Key.Trim()] = kv.Value;
                }
            }
        }
    }
}
