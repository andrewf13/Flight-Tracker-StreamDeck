using System;
using System.Collections.Generic;

namespace FlightStreamDeck.Logics;

/// <summary>Keeps the most recently used pictures. Each is about 10 KB.</summary>
public class ImageCache(int capacity)
{
    private readonly Dictionary<object, LinkedListNode<(object key, string image)>> entries = new();
    private readonly LinkedList<(object key, string image)> order = new();

    /// <summary>Pictures drawn because they were not in the cache</summary>
    public int Misses { get; private set; }

    public string GetOrDraw<TKey>(TKey key, Func<string> draw) where TKey : notnull
    {
        // The drawing method is part of the key, so two kinds of picture with equal inputs stay apart
        var id = (draw.Method, key);
        lock (entries)
        {
            if (entries.TryGetValue(id, out var node))
            {
                order.Remove(node);
                order.AddFirst(node);
                return node.Value.image;
            }
        }

        // Drawn outside the lock, so keys can be drawn at the same time
        var image = draw();

        lock (entries)
        {
            Misses++;
            if (entries.TryGetValue(id, out var node)) return node.Value.image;
            entries[id] = order.AddFirst((id, image));
            if (entries.Count > capacity)
            {
                entries.Remove(order.Last!.Value.key);
                order.RemoveLast();
            }
        }
        return image;
    }
}
