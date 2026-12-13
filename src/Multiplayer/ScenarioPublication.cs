using System;
using System.Collections.Generic;

namespace Farbound
{
    // Luna's own save backup uses one server-wide record per scenario. Permit only the
    // designated client to publish the shared records. Flight preferences stay local.
    internal sealed class ScenarioPublication : IDisposable
    {
        private static readonly string[] Shared = { "SettlementScenario", "YardScenario", "FarboundExpeditionScenario", "FarboundAgencyScenario" };
        private const string Local = "FarboundFlightDeck";
        private readonly List<string> send, receive;
        private readonly HashSet<string> added = new HashSet<string>();
        private readonly bool addedLocal;

        internal ScenarioPublication(List<string> ignoreSend, List<string> ignoreReceive)
        {
            send = ignoreSend;
            receive = ignoreReceive;
            if (!receive.Contains(Local)) { receive.Add(Local); addedLocal = true; }
            Restrict();
        }

        private void Block(string module)
        {
            if (send.Contains(module)) return;
            send.Add(module);
            added.Add(module);
        }

        internal void Restrict()
        {
            Block(Local);
            foreach (string module in Shared) Block(module);
        }

        internal bool Publish()
        {
            foreach (string module in Shared)
                if (receive.Contains(module) || (send.Contains(module) && !added.Contains(module))) return false;
            foreach (string module in Shared)
                if (added.Remove(module)) send.Remove(module);
            return true;
        }

        public void Dispose()
        {
            foreach (string module in added) send.Remove(module);
            if (addedLocal) receive.Remove(Local);
            added.Clear();
        }
    }
}
