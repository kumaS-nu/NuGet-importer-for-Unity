using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class CaseInsensitiveStringTest
    {
        [TestCase("Refit", "refit", ExpectedResult = true)]
        [TestCase("Refit", "Refit", ExpectedResult = true)]
        [TestCase("Refit", "Refit2", ExpectedResult = false)]
        [TestCase("Refit", null, ExpectedResult = false)]
        [TestCase(null, null, ExpectedResult = true)]
        public bool EqualityIgnoresOnlyCase(string left, string right)
        {
            CaseInsensitiveString leftString = left;
            CaseInsensitiveString rightString = right;

            var isEqual = leftString == rightString;

            Assert.That(leftString != rightString, Is.EqualTo(!isEqual));
            Assert.That(leftString.Equals((object)rightString), Is.EqualTo(isEqual));
            return isEqual;
        }

        [TestCase("refit", ExpectedResult = true)]
        [TestCase("Refit2", ExpectedResult = false)]
        public bool CanBeComparedWithString(string text)
        {
            CaseInsensitiveString id = "Refit";

            var isEqual = id == text;

            Assert.That(text == id, Is.EqualTo(isEqual));
            Assert.That(id != text, Is.EqualTo(!isEqual));
            Assert.That(text != id, Is.EqualTo(!isEqual));
            return isEqual;
        }

        [Test]
        public void HashCodesOfEqualStringsAreEqual()
        {
            CaseInsensitiveString upper = "REFIT";
            CaseInsensitiveString lower = "refit";

            Assert.That(upper.GetHashCode(), Is.EqualTo(lower.GetHashCode()));
        }

        [Test]
        public void OriginalSpellingIsKept()
        {
            CaseInsensitiveString text = "NCrontab.Signed";

            Assert.That(text.ToString(), Is.EqualTo("NCrontab.Signed"));
        }
    }
}
