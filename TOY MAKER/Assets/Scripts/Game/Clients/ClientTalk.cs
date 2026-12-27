using System.Collections.Generic;
using Core.Services.Localization;
using Core.Services.Windows;
using Cysharp.Threading.Tasks;
using Game.Progress;
using Game.UI.Windows.Clients;

namespace Game.Clients
{
    /// <summary>Разговоры с клиентом: приём заказа и выдача игрушки.</summary>
    public sealed class ClientTalk
    {
        private readonly WindowService _windows;
        private readonly LocalizationService _texts;
        private readonly GameProgress _progress;

        public ClientTalk(WindowService windows, LocalizationService texts, GameProgress progress)
        {
            _windows = windows;
            _texts = texts;
            _progress = progress;
        }

        /// <returns>true — игрок взял заказ.</returns>
        public async UniTask<bool> TakeOrder(ClientDefinition client, VisitDefinition visit)
        {
            ClientRecord record = _progress.GetClient(client.Id);
            string prefix = $"{record.Visits + 1}.";
            string hello = client.Key(prefix + "hello");
            if (!_texts.Has(hello))
                hello += Suffix(record.Choice);

            string accept = client.IsFinale ? "talk.finale" : "talk.accept";
            int answer = await Say(client, Mood.Neutral, hello, visit, client.Key(prefix + "wish"), accept, "talk.later");
            await Close();
            return answer == 0;
        }

        /// <returns>Ответ на главный вопрос клиента или -1, если его не было.</returns>
        public async UniTask<int> HandOver(ClientDefinition client, VisitDefinition visit, OrderVerdict verdict)
        {
            ClientRecord record = _progress.GetClient(client.Id);
            string prefix = $"{record.Visits + 1}.";
            int choice = -1;

            if (!client.IsFinale)
            {
                Mood mood = !verdict.AllMet ? Mood.Sad : verdict.IsRough ? Mood.Neutral : Mood.Happy;
                string review = !verdict.AllMet ? "miss" : verdict.IsRough ? "rough" : "good";
                await Say(client, mood, client.Key(review));

                bool guessed = verdict.Wish >= 0;
                await Say(client, guessed ? Mood.Happy : Mood.Neutral, client.Key(prefix + (guessed ? $"w{verdict.Wish + 1}" : "none")));
            }

            if (visit.AsksChoice)
            {
                choice = await Say(client, Mood.Neutral, client.Key(prefix + "choice"), null, null, client.Key(prefix + "a"), client.Key(prefix + "b"));
                await Say(client, choice == 0 ? Mood.Happy : Mood.Neutral, client.Key(prefix + "ans" + Suffix(choice)));
            }

            if (record.Visits + 1 == client.Visits.Count)
                await Say(client, Mood.Happy, client.Key(prefix + "end" + (client.IsFinale ? string.Empty : Suffix(record.Choice))));

            await Close();
            return choice;
        }

        private static string Suffix(int choice) => choice == 1 ? ".b" : ".a";

        private UniTask<int> Say(ClientDefinition client, Mood mood, string line, VisitDefinition order = null, string wish = null, params string[] options)
        {
            var args = new DialogueArgs
            {
                Name = _texts.Get(client.NameKey),
                Portrait = client.GetPortrait(mood),
                Text = _texts.Get(line),
                Options = new List<string>(),
            };
            foreach (string option in options)
                args.Options.Add(_texts.Get(option));

            if (order is { Conditions: { Count: > 0 } })
            {
                args.Order = OrderText.List(order, _texts);
                args.Wish = _texts.Get(wish);
                args.Toy = _texts.Get(order.Blueprint.NameKey);
                args.Pay = order.Pay;
                args.Missing = string.Join(", ", OrderText.Missing(order, _progress.Owns).ConvertAll(supply => OrderText.NameOf(supply, _texts)));
            }

            _windows.Show<DialogueWindow, DialogueArgs>(args).Forget();
            return args.Answer.Task;
        }

        private UniTask Close() => _windows.Hide<DialogueWindow>();
    }
}
