using System;
using System.Collections.Generic;

namespace Farbound
{
    /// <summary>Registration lives until disposal. Use the game thread for all calls.</summary>
    public static partial class FarboundExtensions
    {
        public const int ApiVersion = 2;

        private static readonly List<Panel> panels = new List<Panel>();
        internal static Panel[] Snapshot { get; private set; } = new Panel[0];

        public static IDisposable Register(string id, string title, Action draw, Func<string> summary = null)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Length > 80)
                throw new ArgumentException("Supply a short unique panel ID.", nameof(id));
            if (string.IsNullOrWhiteSpace(title) || title.Length > 42 ||
                title.IndexOfAny(new[] { '<', '>', '\n', '\r' }) >= 0)
                throw new ArgumentException("Supply a short plain-text title.", nameof(title));
            if (draw == null) throw new ArgumentNullException(nameof(draw));
            if (panels.Exists(item => item.Id == id))
                throw new ArgumentException("A panel with that ID is already registered.", nameof(id));
            var panel = new Panel(id, title, draw, summary);
            panels.Add(panel);
            Snapshot = panels.ToArray();
            return panel;
        }

        internal sealed class Panel : IDisposable
        {
            internal readonly string Id, Title;
            internal readonly Action Draw;
            internal readonly Func<string> Summary;
            internal bool Disposed;
            internal Panel(string id, string title, Action draw, Func<string> summary)
            {
                Id = id;
                Title = title;
                Draw = draw;
                Summary = summary;
            }
            public void Dispose()
            {
                if (Disposed) return;
                Disposed = true;
                panels.Remove(this);
                Snapshot = panels.ToArray();
            }
        }
    }
}
