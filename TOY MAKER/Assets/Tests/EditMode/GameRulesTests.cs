using System.Collections.Generic;
using System.IO;
using System.Linq;
using Core.Services.Localization;
using Core.Services.Saves;
using Game.Clients;
using Game.Progress;
using Game.Workshop;
using NUnit.Framework;
using Toys.Model;
using UnityEditor;
using UnityEngine;

namespace Core.Tests
{
    /// <summary>Правила вокруг пошива: заказы, оплата, сохранения и полнота данных.</summary>
    public class GameRulesTests
    {
        private static WorkshopCatalog Catalog => AssetDatabase.LoadAssetAtPath<WorkshopCatalog>("Assets/Resources/Configurations/WorkshopCatalog.asset");
        private static LocalizationTable Texts => LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/Localization/texts.txt").text);

        private static ToyState Sewn(ToyBlueprint blueprint, string leather, float evenness = 1f)
        {
            var toy = new ToyState { Blueprint = blueprint.Id, Thread = "cream" };
            foreach (string pattern in blueprint.GetPatterns())
                toy.GetPattern(pattern).Leather = leather;
            foreach (ToyPart part in blueprint.Parts)
            {
                toy.GetPart(part.Id).Seam.Offsets = new float[10];
                toy.GetPart(part.Id).Seam.Evenness = evenness;
            }

            return toy;
        }

        private static OrderCondition Condition(OrderConditionType type, SupplyDefinition supply, string pattern = null, int count = 1) =>
            new() { Type = type, Supply = supply, Pattern = pattern, Count = count };

        [Test]
        public void Order_PaysFullForGoodWork_AndHalfForAnyToy()
        {
            WorkshopCatalog catalog = Catalog;
            ToyBlueprint monster = catalog.GetBlueprint("monster");
            var visit = new VisitDefinition { Blueprint = monster, Pay = 100 };
            visit.Conditions.Add(Condition(OrderConditionType.Leather, catalog.GetLeather("red"), "Leg"));
            visit.Conditions.Add(Condition(OrderConditionType.Accessory, catalog.GetAccessory("teeth")));
            visit.Wishes.Add(Condition(OrderConditionType.Accessory, catalog.GetAccessory("bell")));

            ToyState toy = Sewn(monster, "tan");
            toy.GetPattern("Leg").Leather = "red";
            toy.Accessories.Add(new AccessoryState { Id = "teeth", Part = "Head" });
            OrderVerdict verdict = OrderJudge.Judge(visit, toy, monster);
            Assert.That(verdict.AllMet, Is.True);
            Assert.That(verdict.Wish, Is.EqualTo(-1));
            Assert.That(verdict.Pay, Is.EqualTo(100));

            toy.Accessories.Add(new AccessoryState { Id = "bell", Part = "Head" });
            Assert.That(OrderJudge.Judge(visit, toy, monster).Pay, Is.EqualTo(115), "A guessed wish earns a tip.");

            verdict = OrderJudge.Judge(visit, Sewn(monster, "black", 0.1f), monster);
            Assert.That(verdict.Met, Is.All.False);
            Assert.That(verdict.Pay, Is.EqualTo(50));
        }

        [Test]
        public void Order_ThreadOfOnePart_AndDyeOfAllParts()
        {
            WorkshopCatalog catalog = Catalog;
            ToyBlueprint ghost = catalog.GetBlueprint("ghost");
            ToyState toy = Sewn(ghost, "tan");
            OrderCondition red = Condition(OrderConditionType.Thread, catalog.GetThread("red"));
            Assert.That(OrderJudge.IsMet(red, toy, ghost), Is.False);
            toy.Parts[1].Thread = "red";
            Assert.That(OrderJudge.IsMet(red, toy, ghost), Is.True);

            OrderCondition dye = Condition(OrderConditionType.EdgeDye, catalog.GetDye("black"));
            toy.Parts[0].EdgeDye = "black";
            Assert.That(OrderJudge.IsMet(dye, toy, ghost), Is.False);
            toy.Parts.ForEach(part => part.EdgeDye = "black");
            Assert.That(OrderJudge.IsMet(dye, toy, ghost), Is.True);
        }

        [Test]
        public void Clients_OrdersArePossible_AndEveryLineIsWritten()
        {
            WorkshopCatalog catalog = Catalog;
            LocalizationTable texts = Texts;
            Assert.That(catalog.Clients.Count(client => client.IsFinale), Is.EqualTo(1));

            var missing = new List<string>();
            void Need(string key)
            {
                foreach (string language in texts.Languages)
                {
                    if (string.IsNullOrEmpty(texts.Get(key, language)))
                        missing.Add($"{key} / {language}");
                }
            }

            foreach (ClientDefinition client in catalog.Clients)
            {
                Need(client.NameKey);
                Assert.That(client.GetPortrait(Mood.Neutral), Is.Not.Null, client.Id);
                for (int i = 0; i < client.Visits.Count; i++)
                {
                    VisitDefinition visit = client.Visits[i];
                    string prefix = $"{i + 1}.";
                    bool last = i == client.Visits.Count - 1;
                    if (client.IsFinale)
                    {
                        Need(client.Key(prefix + "hello"));
                        Need(client.Key(prefix + "end"));
                        continue;
                    }

                    foreach (string line in new[] { "good", "miss", "rough" })
                        Need(client.Key(line));
                    if (texts.Get(client.Key(prefix + "hello"), "en") == null)
                    {
                        Need(client.Key(prefix + "hello.a"));
                        Need(client.Key(prefix + "hello.b"));
                    }

                    Need(client.Key(prefix + "wish"));
                    Need(client.Key(prefix + "none"));
                    for (int wish = 1; wish <= visit.Wishes.Count; wish++)
                        Need(client.Key(prefix + "w" + wish));
                    foreach (string line in visit.AsksChoice ? new[] { "choice", "a", "b", "ans.a", "ans.b" } : last ? new[] { "end.a", "end.b" } : new string[0])
                        Need(client.Key(prefix + line));

                    Assert.That(visit.Blueprint, Is.Not.Null, client.Key(prefix));
                    foreach (OrderCondition condition in visit.Conditions.Concat(visit.Wishes))
                    {
                        Assert.That(condition.Supply != null, Is.EqualTo(condition.Type != OrderConditionType.NeatSeams), client.Key(prefix));
                        if (!string.IsNullOrEmpty(condition.Pattern))
                            Assert.That(visit.Blueprint.GetPatterns(), Does.Contain(condition.Pattern), client.Key(prefix));
                    }

                    // Пожелание — подсказка, а не ещё одно условие: угаданное не должно выполняться само.
                    foreach (OrderCondition wish in visit.Wishes)
                        Assert.That(visit.Conditions.Any(condition => condition.Type == wish.Type && condition.Supply == wish.Supply), Is.False, client.Key(prefix));
                }
            }

            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void Goods_HaveUniqueIds_Names_AndPictures()
        {
            WorkshopCatalog catalog = Catalog;
            LocalizationTable texts = Texts;
            var keys = new HashSet<string>();
            foreach (GoodsKind kind in System.Enum.GetValues(typeof(GoodsKind)))
            {
                Assert.That(texts.Get("shop." + kind, "ru"), Is.Not.Null);
                foreach (IGoods goods in catalog.GetGoods(kind))
                {
                    Assert.That(goods.Kind, Is.EqualTo(kind));
                    Assert.That(keys.Add(goods.Key()), Is.True, goods.Key());
                    Assert.That(texts.Get(goods.NameKey, "ru"), Is.Not.Null, goods.NameKey);
                    Assert.That(goods.Starter || goods.Price > 0, Is.True, goods.Key());
                    if (kind is GoodsKind.Blueprint or GoodsKind.Accessory or GoodsKind.Tool or GoodsKind.Decor)
                        Assert.That(goods.Icon != null, Is.True, goods.Key());
                }
            }

            foreach (ToyBlueprint blueprint in catalog.Blueprints)
            foreach (string pattern in blueprint.GetPatterns())
                Assert.That(texts.Get("part." + pattern, "ru"), Is.Not.Null, pattern);
        }

        [Test]
        public void Saves_SurviveBrokenFile()
        {
            string folder = SaveService.FolderName;
            SaveService.FolderName = "EditModeTestSaves";
            string directory = Path.Combine(Application.persistentDataPath, SaveService.FolderName);
            try
            {
                var saves = new SaveService();
                Assert.That(saves.TryLoad("slot", out GameData _), Is.False);
                saves.Save("slot", new GameData { Money = 1 });
                saves.Save("slot", new GameData { Money = 2, Work = new WorkRecord { Active = true, Toy = new ToyState { Blueprint = "cat" } } });
                Assert.That(saves.TryLoad("slot", out GameData data), Is.True);
                Assert.That(data.Money, Is.EqualTo(2));
                Assert.That(data.Work.Toy.Blueprint, Is.EqualTo("cat"));

                File.WriteAllText(Path.Combine(directory, "slot.json"), "{\"Money\":");
                UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("damaged"));
                Assert.That(saves.TryLoad("slot", out data), Is.True, "The previous save is the spare one.");
                Assert.That(data.Money, Is.EqualTo(1));
            }
            finally
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, true);
                SaveService.FolderName = folder;
            }
        }
    }
}
