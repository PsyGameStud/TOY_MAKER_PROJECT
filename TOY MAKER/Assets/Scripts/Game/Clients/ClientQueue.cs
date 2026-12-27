using System.Collections.Generic;
using Game.Progress;

namespace Game.Clients
{
    /// <summary>
    /// Кто стоит за дверью. Первым идёт тот, у кого меньше визитов, поэтому истории движутся вместе.
    /// Игрок может попросить клиента подождать и позвать следующего.
    /// </summary>
    public sealed class ClientQueue
    {
        private readonly IReadOnlyList<ClientDefinition> _clients;
        private readonly GameProgress _progress;
        private readonly List<ClientDefinition> _postponed = new();

        public ClientQueue(IReadOnlyList<ClientDefinition> clients, GameProgress progress)
        {
            _clients = clients;
            _progress = progress;
        }

        /// <summary>null — заказов больше нет.</summary>
        public ClientDefinition Current
        {
            get
            {
                ClientDefinition next = Find(_postponed);
                if (next != null || _postponed.Count == 0)
                    return next;

                // Отложили всех — начинаем круг заново.
                _postponed.Clear();
                return Find(_postponed);
            }
        }

        /// <summary>За дверью есть кто-то ещё.</summary>
        public bool HasOther
        {
            get
            {
                int waiting = 0;
                foreach (ClientDefinition client in _clients)
                {
                    if (!client.IsFinale && HasVisits(client))
                        waiting++;
                }

                return waiting > 1;
            }
        }

        public void Postpone(ClientDefinition client) => _postponed.Add(client);

        public VisitDefinition GetVisit(ClientDefinition client) => client.Visits[_progress.GetClient(client.Id).Visits];

        private bool HasVisits(ClientDefinition client) => _progress.GetClient(client.Id).Visits < client.Visits.Count;

        private ClientDefinition Find(List<ClientDefinition> except)
        {
            ClientDefinition best = null, finale = null;
            bool storiesLeft = false;
            foreach (ClientDefinition client in _clients)
            {
                if (!HasVisits(client))
                    continue;
                if (client.IsFinale)
                {
                    finale = client;
                    continue;
                }

                storiesLeft = true;
                if (!except.Contains(client) && (best == null || _progress.GetClient(client.Id).Visits < _progress.GetClient(best.Id).Visits))
                    best = client;
            }

            return storiesLeft ? best : except.Contains(finale) ? null : finale;
        }
    }
}
