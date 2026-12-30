using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class CatalogTest
    {
        [Test]
        public void EntryIsFoundInAllPages()
        {
            var expected = new Catalogentry { version = "2.0.0" };
            Catalog catalog = CreateCatalog(expected);

            Assert.That(catalog.FindEntry("2.0.0"), Is.SameAs(expected));
        }

        [Test]
        public void EntryIsNullWhenTheCatalogDoesNotHaveTheVersion()
        {
            Catalog catalog = CreateCatalog(new Catalogentry { version = "2.0.0" });

            Assert.That(catalog.FindEntry("3.0.0"), Is.Null);
        }

        private static Catalog CreateCatalog(Catalogentry entryInSecondPage)
        {
            return new Catalog
            {
                items = new[]
                {
                    new Item { items = new[] { new Item1 { catalogEntry = new Catalogentry { version = "1.0.0" } } } },
                    new Item { items = new[] { new Item1 { catalogEntry = entryInSecondPage } } }
                }
            };
        }
    }
}
