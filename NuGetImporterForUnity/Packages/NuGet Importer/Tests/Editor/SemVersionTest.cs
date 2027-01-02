using System;
using System.Collections.Generic;
using System.Linq;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

namespace kumaS.NuGetImporter.Editor.Tests
{
    public class SemVersionTest
    {
        private readonly string[] developmentVersions = { "0.5.0", "0.6.0", "0.7.0", "1.0.0-alpha", "1.0.0-beta" };

        private readonly string[] setVersion = new string[]
            {
                "1.0.0-alpha",
                "1.0.0-alpha.1",
                "1.0.0-alpha.beta",
                "1.0.0-beta",
                "1.0.0-beta.2",
                "1.0.0-beta.11",
                "1.0.0-beta-23019",
                "1.0.0-beta-23109",
                "1.0.0-preview.8",
                "1.0.0-preview.2-runtime",
                "1.0.0-rc.1",
                "1.0.0-RC1",
                "1.0.0",
                "2.0.0-9",
                "2.0.0-10",
                "2.0.0",
                "2.1.0",
                "2.1.1",
                "2.2.0-alpha"
            };

        private readonly string[] rightVersion = new string[]
            {
                "2.2.0-alpha",
                "2.1.1",
                "2.1.0",
                "2.0.0",
                "2.0.0-10",
                "2.0.0-9",
                "1.0.0",
                "1.0.0-RC1",
                "1.0.0-rc.1",
                "1.0.0-preview.2-runtime",
                "1.0.0-preview.8",
                "1.0.0-beta-23109",
                "1.0.0-beta-23019",
                "1.0.0-beta.11",
                "1.0.0-beta.2",
                "1.0.0-beta",
                "1.0.0-alpha.beta",
                "1.0.0-alpha.1",
                "1.0.0-alpha"
            };

        #region Test of ToMathExpression

        [Test]
        public void MathExpressionTest1GraterEqual()
        {
            Assert.That(SemVer.ToMathExpression("1.0"), Is.EqualTo("1.0 <= v"));
        }

        [Test]
        public void MathExpressionTest2Grater()
        {
            Assert.That(SemVer.ToMathExpression("(1.0,)"), Is.EqualTo("1.0 < v"));
        }

        [Test]
        public void MathExpressionTest3Equal()
        {
            Assert.That(SemVer.ToMathExpression("[1.0]"), Is.EqualTo("v = 1.0"));
        }

        [Test]
        public void MathExpressionTest4LessEqual()
        {
            Assert.That(SemVer.ToMathExpression("(,1.0]"), Is.EqualTo("v <= 1.0"));
        }

        [Test]
        public void MathExpressionTest5Less()
        {
            Assert.That(SemVer.ToMathExpression("(,1.0)"), Is.EqualTo("v < 1.0"));
        }

        [Test]
        public void MathExpressionTest6GraterEqualLessEqual()
        {
            Assert.That(SemVer.ToMathExpression("[1.0,2.0]"), Is.EqualTo("1.0 <= v <= 2.0"));
        }

        [Test]
        public void MathExpressionTest7GraterLess()
        {
            Assert.That(SemVer.ToMathExpression("(1.0,2.0)"), Is.EqualTo("1.0 < v < 2.0"));
        }

        [Test]
        public void MathExpressionTest8GraterEqualLess()
        {
            Assert.That(SemVer.ToMathExpression("[1.0,2.0)"), Is.EqualTo("1.0 <= v < 2.0"));
        }

        [TestCase("(, )")]
        [TestCase("")]
        [TestCase(null)]
        public void MathExpressionTest9AnyVersion(string range)
        {
            Assert.That(SemVer.ToMathExpression(range), Is.EqualTo("v"));
        }

        #endregion

        #region Test of SortVersion

        [Test]
        public void SortVersionTest()
        {
            Assert.That(SemVer.SortVersion(setVersion), Is.EqualTo(rightVersion));
        }

        #endregion

        #region Test of Marge

        [Test]
        public void MargeTest1Same()
        {
            var semVer1 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[1.0.0]" };
            var semVer2 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[1.0.0]" };
            var rightSemVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[1.0.0]" };

            SemVer marged = semVer1.Merge(semVer2);

            Assert.That(marged.ExistVersion, Is.EqualTo(rightSemVer.ExistVersion));
            Assert.That(marged.AllowedVersion, Is.EqualTo(rightSemVer.AllowedVersion));
        }

        [Test]
        public void MargeTest2GraterEqual()
        {
            var semVer1 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "1.0.0" };
            var semVer2 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.0.0" };
            var rightSemVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.0.0" };

            SemVer marged = semVer1.Merge(semVer2);

            Assert.That(marged.ExistVersion, Is.EqualTo(rightSemVer.ExistVersion));
            Assert.That(marged.AllowedVersion, Is.EqualTo(rightSemVer.AllowedVersion));
        }

        [Test]
        public void MargeTest3GraterEqual()
        {
            var semVer1 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.0.0" };
            var semVer2 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "1.0.0" };
            var rightSemVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.0.0" };

            SemVer marged = semVer1.Merge(semVer2);

            Assert.That(marged.ExistVersion, Is.EqualTo(rightSemVer.ExistVersion));
            Assert.That(marged.AllowedVersion, Is.EqualTo(rightSemVer.AllowedVersion));
        }

        [Test]
        public void MargeTest4LessEqual()
        {
            var semVer1 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(,2.0.0]" };
            var semVer2 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(,1.0.0]" };
            var rightSemVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(,1.0.0]" };

            SemVer marged = semVer1.Merge(semVer2);

            Assert.That(marged.ExistVersion, Is.EqualTo(rightSemVer.ExistVersion));
            Assert.That(marged.AllowedVersion, Is.EqualTo(rightSemVer.AllowedVersion));
        }

        [Test]
        public void MargeTest5PreRelease()
        {
            var semVer1 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[1.0.0-alpha,2.0.0]" };
            var semVer2 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[1.0.0-rc.1,2.1.0]" };
            var rightSemVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[1.0.0-rc.1,2.0.0]" };

            SemVer marged = semVer1.Merge(semVer2);

            Assert.That(marged.ExistVersion, Is.EqualTo(rightSemVer.ExistVersion));
            Assert.That(marged.AllowedVersion, Is.EqualTo(rightSemVer.AllowedVersion));
        }

        [Test]
        public void MargeTest6PreRelease()
        {
            var semVer1 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0-alpha,2.0.0)" };
            var semVer2 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0-rc.1,2.1.0)" };
            var rightSemVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0-rc.1,2.0.0)" };

            SemVer marged = semVer1.Merge(semVer2);

            Assert.That(marged.ExistVersion, Is.EqualTo(rightSemVer.ExistVersion));
            Assert.That(marged.AllowedVersion, Is.EqualTo(rightSemVer.AllowedVersion));
        }

        [TestCase("(1.0.0-alpha,1.0.0)", "2.0.0")]
        [TestCase("[1.0.0,2.0.0)", "2.0.0")]
        [TestCase("(2.0.0,)", "(,2.0.0]")]
        public void MargeTest7NoVersion(string allowedVersion1, string allowedVersion2)
        {
            var semVer1 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = allowedVersion1 };
            var semVer2 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = allowedVersion2 };

            Assert.Throws<ArgumentException>(() => semVer1.Merge(semVer2));
        }

        [TestCase("[1.0.0,2.0.0)", "1.0.0", "[1.0.0,2.0.0)")]
        [TestCase("1.0.0", "[1.0.0,2.0.0)", "[1.0.0,2.0.0)")]
        [TestCase("(1.0.0,)", "(,2.0.0]", "(1.0.0,2.0.0]")]
        [TestCase("(,2.0.0]", "(1.0.0,)", "(1.0.0,2.0.0]")]
        [TestCase("(1.0.0,)", "1.0.0", "(1.0.0,)")]
        [TestCase("(, )", "1.0.0", "1.0.0")]
        [TestCase("(, )", "(, )", "(,)")]
        public void MargeTest8WithoutEnd(string allowedVersion1, string allowedVersion2, string expected)
        {
            var semVer1 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = allowedVersion1 };
            var semVer2 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = allowedVersion2 };

            Assert.That(semVer1.Merge(semVer2).AllowedVersion, Is.EqualTo(expected));
        }

        [Test]
        public void MargeTest9NotMatch()
        {
            var semVer1 = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0-alpha,1.0.0)" };
            var semVer2 = new SemVer() { ExistVersion = new List<string>() { "1.0.0" }, AllowedVersion = "(1.0.0-beta,2.0.0)" };

            Assert.Throws<ArgumentException>(() => semVer1.Merge(semVer2));
        }

        #endregion

        #region Test of GetSuitVersion Suit

        [Test]
        public void GetSuitVersionTest01SuitGraterEqual()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "1.0.0-alpha" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Suit), Is.EqualTo("1.0.0"));
        }

        [Test]
        public void GetSuitVersionTest02SuitGraterEqual()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.0.0" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Suit), Is.EqualTo("2.1.1"));
        }

        [Test]
        public void GetSuitVersionTest03SuitGraterEqualPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "1.0.0-alpha" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Suit), Is.EqualTo("1.0.0"));
        }

        [Test]
        public void GetSuitVersionTest04SuitGraterEqualPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.0.0" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Suit), Is.EqualTo("2.2.0-alpha"));
        }

        [Test]
        public void GetSuitVersionTest05SuitGrater()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0-beta,]" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Suit), Is.EqualTo("1.0.0"));
        }

        [Test]
        public void GetSuitVersionTest06SuitGraterPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0-beta,]" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Suit), Is.EqualTo("1.0.0"));
        }

        [Test]
        public void GetSuitVersionTest07SuitLessEqual()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,2.2.0-alpha]" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Suit), Is.EqualTo("2.1.1"));
        }

        [Test]
        public void GetSuitVersionTest08SuitLessEqualPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,2.2.0-alpha]" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Suit), Is.EqualTo("2.2.0-alpha"));
        }

        [Test]
        public void GetSuitVersionTest09SuitLessPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,2.2.0-alpha)" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Suit), Is.EqualTo("2.1.1"));
        }

        [Test]
        public void GetSuitVersionTest10SuitNoVersion()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.2.0-alpha" };

            Assert.Throws<InvalidOperationException>(() => semVer.GetSuitVersion(true, VersionSelectMethod.Suit));
        }

        [Test]
        public void GetSuitVersionTest11SuitNoVersion()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,1.0.0)" };

            Assert.Throws<InvalidOperationException>(() => semVer.GetSuitVersion(true, VersionSelectMethod.Suit));
        }

        #endregion

        #region Test of GetSuitVersion Highest

        [Test]
        public void GetSuitVersionTest12HighestGraterEqual()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "1.0.0-alpha" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Highest), Is.EqualTo("2.1.1"));
        }

        [Test]
        public void GetSuitVersionTest13HighestGraterEqual()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.0.0" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Highest), Is.EqualTo("2.1.1"));
        }

        [Test]
        public void GetSuitVersionTest14HighestGraterEqualPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "1.0.0-alpha" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Highest), Is.EqualTo("2.2.0-alpha"));
        }

        [Test]
        public void GetSuitVersionTest15HighestGraterEqualPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.0.0" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Highest), Is.EqualTo("2.2.0-alpha"));
        }

        [Test]
        public void GetSuitVersionTest16HighestGrater()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0-beta,]" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Highest), Is.EqualTo("2.1.1"));
        }

        [Test]
        public void GetSuitVersionTest17HighestGraterPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0-beta,]" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Highest), Is.EqualTo("2.2.0-alpha"));
        }

        [Test]
        public void GetSuitVersionTest18HighestLessEqual()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,2.2.0-alpha]" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Highest), Is.EqualTo("2.1.1"));
        }

        [Test]
        public void GetSuitVersionTest19HighestLessEqualPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,1.0.0]" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Highest), Is.EqualTo("1.0.0"));
        }

        [Test]
        public void GetSuitVersionTest20HighestLessPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,2.2.0-alpha)" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Highest), Is.EqualTo("2.1.1"));
        }

        [Test]
        public void GetSuitVersionTest21HighestNoVersion()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.2.0-alpha" };

            Assert.Throws<InvalidOperationException>(() => semVer.GetSuitVersion(true, VersionSelectMethod.Highest));
        }

        [Test]
        public void GetSuitVersionTest22HighestNoVersion()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,1.0.0)" };

            Assert.Throws<InvalidOperationException>(() => semVer.GetSuitVersion(true, VersionSelectMethod.Highest));
        }

        #endregion

        #region Test of GetSuitVersion Lowest

        [Test]
        public void GetSuitVersionTest23LowestGraterEqual()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "1.0.0-alpha" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Lowest), Is.EqualTo("1.0.0"));
        }

        [Test]
        public void GetSuitVersionTest24LowestGraterEqual()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.0.0" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Lowest), Is.EqualTo("2.0.0"));
        }

        [Test]
        public void GetSuitVersionTest25LowestGraterEqualPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "1.0.0-alpha" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Lowest), Is.EqualTo("1.0.0-alpha"));
        }

        [Test]
        public void GetSuitVersionTest26LowestGraterEqualPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.0.0" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Lowest), Is.EqualTo("2.0.0"));
        }

        [Test]
        public void GetSuitVersionTest27LowestGrater()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0-beta,]" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Lowest), Is.EqualTo("1.0.0"));
        }

        [Test]
        public void GetSuitVersionTest28LowestGraterPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0-beta,]" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Lowest), Is.EqualTo("1.0.0-beta.2"));
        }

        [Test]
        public void GetSuitVersionTest29LowestLessEqual()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,2.2.0-alpha]" };

            Assert.That(semVer.GetSuitVersion(true, VersionSelectMethod.Lowest), Is.EqualTo("1.0.0"));
        }

        [Test]
        public void GetSuitVersionTest30LowestLessEqualPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,1.0.0]" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Lowest), Is.EqualTo("1.0.0-alpha"));
        }

        [Test]
        public void GetSuitVersionTest31LowestLessPreRelease()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,2.2.0-alpha)" };

            Assert.That(semVer.GetSuitVersion(false, VersionSelectMethod.Lowest), Is.EqualTo("1.0.0-alpha"));
        }

        [Test]
        public void GetSuitVersionTest32LowestNoVersion()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "2.2.0-alpha" };

            Assert.Throws<InvalidOperationException>(() => semVer.GetSuitVersion(true, VersionSelectMethod.Lowest));
        }

        [Test]
        public void GetSuitVersionTest33LowestNoVersion()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[,1.0.0)" };

            Assert.Throws<InvalidOperationException>(() => semVer.GetSuitVersion(true, VersionSelectMethod.Lowest));
        }

        #endregion

        #region Test of GetSuitVersion All methods

        [TestCase(VersionSelectMethod.Suit, "[1.0.0,3.0.0)", true, "2.1.1")]
        [TestCase(VersionSelectMethod.Suit, "[1.0.0,3.0.0)", false, "2.2.0-alpha")]
        [TestCase(VersionSelectMethod.Suit, "[1.5.0,2.0.5]", true, "2.0.0")]
        [TestCase(VersionSelectMethod.Highest, "[1.0.0,3.0.0)", true, "2.1.1")]
        [TestCase(VersionSelectMethod.Highest, "[1.0.0,3.0.0)", false, "2.2.0-alpha")]
        [TestCase(VersionSelectMethod.Highest, "[1.5.0,2.0.5]", true, "2.0.0")]
        [TestCase(VersionSelectMethod.Lowest, "1.5.0", true, "2.0.0")]
        [TestCase(VersionSelectMethod.Lowest, "1.5.0", false, "2.0.0-9")]
        [TestCase(VersionSelectMethod.Lowest, "(1.5.0,3.0.0)", true, "2.0.0")]
        public void GetSuitVersionTest34NotExistEnd(VersionSelectMethod method, string allowedVersion, bool onlyStable, string expected)
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = allowedVersion };

            Assert.That(semVer.GetSuitVersion(onlyStable, method), Is.EqualTo(expected));
        }

        [TestCase(VersionSelectMethod.Suit, true, "1.0.0")]
        [TestCase(VersionSelectMethod.Suit, false, "2.0.0-10")]
        [TestCase(VersionSelectMethod.Highest, true, "1.0.0")]
        [TestCase(VersionSelectMethod.Highest, false, "2.0.0-10")]
        public void GetSuitVersionTest35PreReleaseOfExcludedMaximum(VersionSelectMethod method, bool onlyStable, string expected)
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[1.0.0,2.0.0)" };

            Assert.That(semVer.GetSuitVersion(onlyStable, method), Is.EqualTo(expected));
        }

        [Test]
        public void GetSuitVersionTest36NoVersionInRange([Values] VersionSelectMethod method)
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[1.2.0,1.9.0]" };

            Assert.Throws<InvalidOperationException>(() => semVer.GetSuitVersion(false, method));
        }

        [Test]
        public void GetSuitVersionTest37SpecifiedVersion([Values] VersionSelectMethod method)
        {
            IEnumerable<string> selected = setVersion.Select(
                version => new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "[" + version + "]" }
                    .GetSuitVersion(false, method)
            );

            Assert.That(selected, Is.EqualTo(setVersion));
        }

        [TestCase("[0.6.0]", "0.6.0")]
        [TestCase("0.5.0", "0.6.0")]
        [TestCase("[1.0.0-alpha]", "1.0.0-alpha")]
        [TestCase("0.5.0", "1.0.0-alpha")]
        public void InstalledDevelopmentVersionIsSelected(string allowedVersion, string installedVersion)
        {
            var semVer = new SemVer() { ExistVersion = developmentVersions.ToList(), AllowedVersion = allowedVersion };

            Assert.That(semVer.GetSuitVersion(installedVersions: new[] { installedVersion }), Is.EqualTo(installedVersion));
        }

        [TestCase("[0.6.0]", "0.5.0")]
        [TestCase("[1.0.0-beta]", "1.0.0-alpha")]
        public void DevelopmentVersionThatIsNotInstalledIsNotSelected(string allowedVersion, string installedVersion)
        {
            var semVer = new SemVer() { ExistVersion = developmentVersions.ToList(), AllowedVersion = allowedVersion };

            Assert.Throws<InvalidOperationException>(() => semVer.GetSuitVersion(installedVersions: new[] { installedVersion }));
        }

        [TestCase(VersionSelectMethod.Suit, ExpectedResult = "0.6.0")]
        [TestCase(VersionSelectMethod.Highest, ExpectedResult = "1.1.0")]
        [TestCase(VersionSelectMethod.Lowest, ExpectedResult = "0.6.0")]
        public string MethodSelectsFromStableVersionsAndInstalledVersion(VersionSelectMethod method)
        {
            var semVer = new SemVer()
            {
                ExistVersion = new List<string>() { "0.5.0", "0.6.0", "0.7.0", "1.0.0", "1.1.0" },
                AllowedVersion = "0.5.0"
            };

            return semVer.GetSuitVersion(true, method, new[] { "0.6.0" });
        }

        #endregion

        #region Test of IsAllowedVersion

        [Test]
        public void IsAllowedVersionTest1Low()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0, 2.1.1]" };
            Assert.IsTrue(semVer.IsAllowedVersion(new List<string>() { "2", "0", "0" }));
        }

        [Test]
        public void IsAllowedVersionTest2High()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0, 2.1.1]" };
            Assert.IsTrue(semVer.IsAllowedVersion(new List<string>() { "2", "1", "1" }));
        }

        [Test]
        public void IsAllowedVersionTest3Under()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0, 2.1.1]" };
            Assert.IsFalse(semVer.IsAllowedVersion(new List<string>() { "1", "0", "0" }));
        }

        [Test]
        public void IsAllowedVersionTest4Under()
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = "(1.0.0, 2.1.1]" };
            Assert.IsFalse(semVer.IsAllowedVersion(new List<string>() { "1", "0", "0-alpha" }));
        }

        [TestCase("(, )")]
        [TestCase("")]
        [TestCase(null)]
        public void IsAllowedVersionTest5AnyVersion(string range)
        {
            var semVer = new SemVer() { ExistVersion = setVersion.ToList(), AllowedVersion = range };
            Assert.IsTrue(semVer.IsAllowedVersion(new List<string>() { "1", "0", "0" }));
        }

        [TestCase("1.0", "1.0.0")]
        [TestCase("1.0.0", "1.0.0.0")]
        [TestCase("1.0.0", "1.0.0+build.1")]
        [TestCase("1.0.0-rc.1", "1.0.0-RC.1")]
        public void IsAllowedVersionTreatsEquivalentNotationsAsSameVersion(string allowed, string version)
        {
            var semVer = new SemVer() { AllowedVersion = "[" + allowed + "]" };
            Assert.IsTrue(semVer.IsAllowedVersion(version.Split('.').ToList()));
        }

        #endregion
    }
}
