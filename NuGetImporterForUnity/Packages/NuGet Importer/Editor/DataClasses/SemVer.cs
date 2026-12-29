using System;
using System.Collections.Generic;
using System.Linq;

namespace kumaS.NuGetImporter.Editor.DataClasses
{
    /// <summary>
    /// <para>Simple Semantic Versioning</para>
    /// <para>簡易的なセマンティックバージョニング(2.0.0)</para>
    /// </summary>
    public class SemVer
    {
        private string _allowedVersion = "";
        private List<string> _selectedVersion = new List<string>();
        private List<string> _minimumVersion;
        private bool _excludeMinimum;
        private List<string> _maximumVersion;
        private bool _excludeMaximum;
        private List<List<string>> _existVersions;
        private List<string> _existVersion;

        /// <summary>
        /// <para>Returns a mathematical representation of given versions.</para>
        /// <para>与えられた許可されたバージョンを数学的表現に直して返す。</para>
        /// </summary>
        /// <param name="allowedVersion">
        /// <para>Interval notation for specifying version ranges in NuGet. Null or empty means any version.<see href="https://docs.microsoft.com/en-us/nuget/concepts/package-versioning#version-ranges"/></para>
        /// <para>NuGetで用いられるバージョン範囲を指定するために間隔表記。nullか空文字のときは、すべてのバージョンを表す。<see href="https://docs.microsoft.com/ja-jp/nuget/concepts/package-versioning#version-ranges"/></para>
        /// </param>
        /// <returns>
        /// <para>Mathematical representation</para>
        /// <para>数学的表現</para>
        /// </returns>
        public static string ToMathExpression(string allowedVersion)
        {
            var ret = "";
            var splitedNotion = SplitRange(allowedVersion);
            switch (splitedNotion.Length)
            {
                case 1 when allowedVersion.StartsWith("["):
                    ret = "v = " + allowedVersion.Substring(1, allowedVersion.Length - 2);
                    break;
                case 1:
                    ret = allowedVersion;
                    ret += " <= v";
                    break;
                case 2:
                    {
                        var minimumSymbol = splitedNotion[0].StartsWith("(") ? " < " : " <= ";
                        var maximumSymbol = splitedNotion[1].EndsWith(")") ? " < " : " <= ";
                        var minimum = splitedNotion[0].Length == 1 ? "" : splitedNotion[0].Substring(1) + minimumSymbol;
                        var maximum = splitedNotion[1].Length == 1
                            ? ""
                            : maximumSymbol + splitedNotion[1].Remove(splitedNotion[1].Length - 1);
                        ret = minimum + "v" + maximum;
                        break;
                    }
            }

            return ret;
        }

        /// <summary>
        /// <para>Sort the given version in descending order.</para>
        /// <para>与えられたバージョンを降順にソートする。</para>
        /// </summary>
        /// <param name="versions">
        /// <para>Versions to be sorted.</para>
        /// <para>ソートされるバージョン。</para>
        /// </param>
        /// <returns>
        /// <para>Sorted version</para>
        /// <para>ソートされたバージョン</para>
        /// </returns>
        public static List<string> SortVersion(IEnumerable<string> versions)
        {
            var sortedVersion = new List<List<string>>();
            foreach (var version in versions)
            {
                var index = sortedVersion.Count;
                var splitedVersion = version.Split('.').ToList();
                for (; index > 0; index--)
                {
                    if (CompareVersion(sortedVersion[index - 1], splitedVersion) >= 0)
                    {
                        break;
                    }
                }

                sortedVersion.Insert(index, splitedVersion);
            }

            return sortedVersion.Select(v => v.Aggregate((now, next) => now + "." + next)).ToList();
        }

        /// <value>
        /// <para>Allowed version. Null or empty means any version.</para>
        /// <para>許可されたバージョン。nullか空文字のときは、すべてのバージョンを許可する。</para>
        /// </value>
        public string AllowedVersion
        {
            get => _allowedVersion;
            set
            {
                _allowedVersion = value;
                var splitedNotion = SplitRange(value);
                switch (splitedNotion.Length)
                {
                    case 1:
                        {
                            _excludeMinimum = false;
                            if (value.StartsWith("["))
                            {
                                _excludeMaximum = false;
                                var version = value.Substring(1, value.Length - 2).Split('.').ToList();
                                _minimumVersion = version;
                                _maximumVersion = version;
                            }
                            else
                            {
                                _minimumVersion = value.Split('.').ToList();
                                _maximumVersion = null;
                            }

                            break;
                        }
                    case 2:
                        _excludeMinimum = splitedNotion[0].StartsWith("(");
                        _excludeMaximum = splitedNotion[1].EndsWith(")");
                        _minimumVersion = splitedNotion[0].Length == 1
                            ? null
                            : splitedNotion[0].Substring(1).Split('.').ToList();
                        _maximumVersion = splitedNotion[1].Length == 1
                            ? null
                            : splitedNotion[1].Remove(splitedNotion[1].Length - 1).Split('.').ToList();
                        break;
                }
            }
        }

        /// <value>
        /// <para>Selected version</para>
        /// <para>選択されたバージョン</para>
        /// </value>
        /// <exception cref="System.ArgumentException">
        /// <para>Thrown when given version is not in the exist version.</para>
        /// <para>与えられたversionがexist versionの中にない場合にthrowされる。</para>
        /// </exception>
        /// <exception cref="System.IndexOutOfRangeException">
        /// <para>Thrown when given version is not allowed.</para>
        /// <para>与えられたバージョンが許可されたものの中にない場合にthrowされる。</para>
        /// </exception>
        public string SelectedVersion
        {
            get => _selectedVersion.Aggregate((now, next) => now + "." + next);
            set
            {
                if (_existVersion == null)
                {
                    _selectedVersion = value.Split('.').ToList();
                    return;
                }

                if (_existVersion.All(v => v != value))
                {
                    throw new ArgumentException(value + " is not exist version.");
                }

                var splitedVersion = value.Split('.').ToList();
                _selectedVersion = IsAllowedVersion(splitedVersion)
                    ? splitedVersion
                    : throw new IndexOutOfRangeException(value + " is not in allowed version");
            }
        }

        /// <value>
        /// <para>Exist versions. When set, ascending order. Returns in descending order.</para>
        /// <para>存在するバージョン。セットする時は昇順。返るのは降順。</para>
        /// </summary>
        public List<string> ExistVersion
        {
            get => new List<string>(_existVersion);
            set
            {
                _existVersion = value.AsEnumerable().Reverse().ToList();
                _existVersions = _existVersion.Select(version => version.Split('.').ToList()).ToList();
            }
        }

        /// <summary>
        /// <para>Return a merged version of this object and the given object. The allowed version is the intersection of both ranges. An exist version in the intersection is not guaranteed.</para>
        /// <para>このオブジェクトと引数のオブジェクトをマージしたものを返す。許可されたバージョンは、両方の範囲の共通部分になる。共通部分に存在するバージョンがあるとは限らない。</para>
        /// </summary>
        /// <param name="newVersion">
        /// <para>Objects to be merged.</para>
        /// <para>マージされるオブジェクト。</para>
        /// </param>
        /// <returns>
        /// <para>Merged Semantic Versioning.</para>
        /// <para>マージされたセマンティックバージョニング。</para>
        /// </returns>
        /// <exception cref="System.ArgumentException">
        /// <para>Thrown when different exist version or the ranges don't overlap.</para>
        /// <para>exist versionが違うときや範囲の共通部分がないときにthrowされる。</para>
        /// </exception>
        public SemVer Merge(SemVer newVersion)
        {
            var ret = new SemVer();
            if (!ExistVersion.SequenceEqual(newVersion.ExistVersion))
            {
                throw new ArgumentException("These version can't merge. Because exist versions are different.");
            }

            ret._selectedVersion = _selectedVersion;
            ret._existVersions = _existVersions;
            ret._existVersion = _existVersion;

            if (_minimumVersion == null)
            {
                ret._minimumVersion = newVersion._minimumVersion;
                ret._excludeMinimum = newVersion._excludeMinimum;
            }
            else if (newVersion._minimumVersion == null)
            {
                ret._minimumVersion = _minimumVersion;
                ret._excludeMinimum = _excludeMinimum;
            }
            else
            {
                var minDiff = CompareVersion(_minimumVersion, newVersion._minimumVersion);
                ret._minimumVersion = minDiff > 0 ? _minimumVersion : newVersion._minimumVersion;
                ret._excludeMinimum = minDiff > 0 ? _excludeMinimum :
                    minDiff == 0 ? _excludeMinimum || newVersion._excludeMinimum : newVersion._excludeMinimum;
            }

            if (_maximumVersion == null)
            {
                ret._maximumVersion = newVersion._maximumVersion;
                ret._excludeMaximum = newVersion._excludeMaximum;
            }
            else if (newVersion._maximumVersion == null)
            {
                ret._maximumVersion = _maximumVersion;
                ret._excludeMaximum = _excludeMaximum;
            }
            else
            {
                var maxDiff = CompareVersion(_maximumVersion, newVersion._maximumVersion);
                ret._maximumVersion = maxDiff < 0 ? _maximumVersion : newVersion._maximumVersion;
                ret._excludeMaximum = maxDiff < 0 ? _excludeMaximum :
                    maxDiff == 0 ? _excludeMaximum || newVersion._excludeMaximum : newVersion._excludeMaximum;
            }

            if (ret._minimumVersion != null && ret._maximumVersion != null)
            {
                var rangeDiff = CompareVersion(ret._minimumVersion, ret._maximumVersion);
                if (rangeDiff > 0 || (rangeDiff == 0 && (ret._excludeMinimum || ret._excludeMaximum)))
                {
                    throw new ArgumentException("These version can't merge. Because the ranges don't overlap.");
                }
            }

            var allowVer = "";
            if (ret._minimumVersion != null && ret._maximumVersion == null && !ret._excludeMinimum)
            {
                allowVer = ret._minimumVersion.Aggregate((now, next) => now + "." + next);
            }
            else if (ret._minimumVersion != null
                     && ret._maximumVersion != null
                     && ret._minimumVersion.Aggregate((now, next) => now + "." + next)
                     == ret._maximumVersion.Aggregate((now, next) => now + "." + next)
                     && !ret._excludeMinimum
                     && !ret._excludeMaximum)
            {
                allowVer = "[" + ret._minimumVersion.Aggregate((now, next) => now + "." + next) + "]";
            }
            else
            {
                // NuGet always writes an end without a version with a parenthesis.
                allowVer += ret._minimumVersion == null || ret._excludeMinimum ? "(" : "[";
                allowVer += ret._minimumVersion == null
                    ? ""
                    : ret._minimumVersion.Aggregate((now, next) => now + "." + next);
                allowVer += ",";
                allowVer += ret._maximumVersion == null
                    ? ""
                    : ret._maximumVersion.Aggregate((now, next) => now + "." + next);
                allowVer += ret._maximumVersion == null || ret._excludeMaximum ? ")" : "]";
            }

            ret._allowedVersion = allowVer;

            return ret;
        }

        /// <summary>
        /// <para>Get suitable version.</para>
        /// <para>最適なバージョンを取得する。</para>
        /// </summary>
        /// <param name="onlyStable">
        /// <para>Whether use only stable version.</para>
        /// <para>安定版のみつかうか。</para>
        /// </param>
        /// <param name="method">
        /// <para>How to select a version.</para>
        /// <para>バージョンを選択する方法。</para>
        /// </param>
        /// <returns>
        /// <para>Suitable version</para>
        /// <para>最適なバージョン</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when there is no suitable version.</para>
        /// <para>最適なバージョンがないときthrowされる。</para>
        /// </exception>
        /// <exception cref="System.ArgumentException">
        /// <para>Thrown when given invalid method.</para>
        /// <para>無効な選択方法が与えられたときthrowされる。</para>
        /// </exception>
        public string GetSuitVersion(bool onlyStable = true, VersionSelectMethod method = VersionSelectMethod.Suit)
        {
            return method switch
            {
                VersionSelectMethod.Suit => GetSuitVersion(onlyStable),
                VersionSelectMethod.Highest => GetHighestVersion(onlyStable),
                VersionSelectMethod.Lowest => GetLowestVersion(onlyStable),
                _ => throw new ArgumentException("method : " + method + " is invalid")
            };
        }

        private string GetHighestVersion(bool onlyStable)
        {
            List<string> maxVersion = _maximumVersion ?? _existVersions.First();
            foreach (List<string> version in _existVersions.SkipWhile(ver => !ver.SequenceEqual(maxVersion)))
            {
                if (onlyStable && (version.Any(v => v.Contains('-')) || version[0][0] == '0'))
                {
                    continue;
                }

                var maxDiff = _maximumVersion != null ? CompareVersion(version, _maximumVersion) : -1;
                var minDiff = _minimumVersion != null ? CompareVersion(version, _minimumVersion) : 1;
                var stringVersion = version.Aggregate((prev, curr) => $"{prev}.{curr}");
                if (maxDiff == 0 && !_excludeMaximum)
                {
                    return minDiff == 0 && !_excludeMinimum
                        ? stringVersion
                        : minDiff > 0
                            ? stringVersion
                            : throw new InvalidOperationException(
                                $@"There is no available version. Version: {stringVersion} Min: {
                                    _minimumVersion?.Aggregate(
                                        (prev, curr) => $"{prev}.{curr}"
                                    )} Max: {_maximumVersion?.Aggregate(
                                    (prev, curr) => $"{prev}.{curr}"
                                )}"
                            );
                }

                if (maxDiff < 0)
                {
                    return minDiff == 0 && !_excludeMinimum
                        ? stringVersion
                        : minDiff > 0
                            ? stringVersion
                            : throw new InvalidOperationException(
                                $@"There is no available version. Version: {stringVersion} Min: {
                                    _minimumVersion?.Aggregate(
                                        (prev, curr) => $"{prev}.{curr}"
                                    )} Max: {_maximumVersion?.Aggregate(
                                    (prev, curr) => $"{prev}.{curr}"
                                )}"
                            );
                }
            }

            throw new InvalidOperationException(
                $@"There is no available version. Versions: {
                    _existVersions.Select(it => it?.Aggregate((prev, curr) => $"{prev}.{curr}"))
                                  .Aggregate((prev, curr) => $"{prev}, {curr}")} Min: {
                                  _minimumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")} Max: {
                                      _maximumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")}"
            );
        }

        private string GetLowestVersion(bool onlyStable)
        {
            List<string> minVersion = _minimumVersion ?? _existVersions.Last();
            foreach (List<string> version in _existVersions.AsEnumerable()!.Reverse()
                                                           .SkipWhile(ver => !ver.SequenceEqual(minVersion)))
            {
                if (onlyStable && (version.Any(v => v.Contains('-')) || version[0][0] == '0'))
                {
                    continue;
                }

                var minDiff = _minimumVersion != null ? CompareVersion(version, _minimumVersion) : 1;
                var maxDiff = _maximumVersion != null ? CompareVersion(version, _maximumVersion) : -1;
                var stringVersion = version.Aggregate((prev, curr) => $"{prev}.{curr}");
                if (minDiff == 0 && !_excludeMinimum)
                {
                    return maxDiff == 0 && !_excludeMaximum
                        ? stringVersion
                        : maxDiff < 0
                            ? stringVersion
                            : throw new InvalidOperationException(
                                $@"There is no available version. Version: {stringVersion} Min: {
                                    _minimumVersion?.Aggregate(
                                        (prev, curr) => $"{prev}.{curr}"
                                    )} Max: {_maximumVersion?.Aggregate(
                                    (prev, curr) => $"{prev}.{curr}"
                                )}"
                            );
                }

                if (minDiff > 0)
                {
                    return maxDiff == 0 && !_excludeMaximum
                        ? stringVersion
                        : maxDiff < 0
                            ? stringVersion
                            : throw new InvalidOperationException(
                                $@"There is no available version. Version: {stringVersion} Min: {
                                    _minimumVersion?.Aggregate(
                                        (prev, curr) => $"{prev}.{curr}"
                                    )} Max: {_maximumVersion?.Aggregate(
                                    (prev, curr) => $"{prev}.{curr}"
                                )}"
                            );
                }
            }

            throw new InvalidOperationException(
                $@"There is no available version. Versions: {
                    _existVersions?.Select(it => it?.Aggregate((prev, curr) => $"{prev}.{curr}"))
                                  .Aggregate((prev, curr) => $"{prev}, {curr}")} Min: {
                                  _minimumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")} Max: {
                                      _maximumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")}"
            );
        }

        private string GetSuitVersion(bool onlyStable)
        {
            if (_maximumVersion != null)
            {
                foreach (List<string> version in _existVersions.SkipWhile(
                             ver => !ver.SequenceEqual(_maximumVersion)
                         ))
                {
                    if (onlyStable && (version.Any(v => v.Contains('-')) || version[0][0] == '0'))
                    {
                        continue;
                    }

                    var maxDiff = CompareVersion(version, _maximumVersion);
                    var minDiff = _minimumVersion != null ? CompareVersion(version, _minimumVersion) : 1;
                    var stringVersion = version.Aggregate((prev, curr) => $"{prev}.{curr}");
                    if (maxDiff == 0 && !_excludeMaximum)
                    {
                        return minDiff == 0 && !_excludeMinimum
                            ? stringVersion
                            : minDiff > 0
                                ? stringVersion
                                : throw new InvalidOperationException(
                                    $@"There is no available version. Version: {stringVersion} Min: {
                                        _minimumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")} Max: {
                                            _maximumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")}"
                                );
                    }

                    if (maxDiff < 0)
                    {
                        return minDiff == 0 && !_excludeMinimum
                            ? stringVersion
                            : minDiff > 0
                                ? stringVersion
                                : throw new InvalidOperationException(
                                    $@"There is no available version. Version: {stringVersion} Min: {
                                        _minimumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")} Max: {
                                            _maximumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")}"
                                );
                    }
                }

                throw new InvalidOperationException(
                    $@"There is no available version. Versions: {
                        _existVersions.Select(it => it?.Aggregate((prev, curr) => $"{prev}.{curr}"))
                                      .Aggregate((prev, curr) => $"{prev}, {curr}")} Min: {
                                      _minimumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")} Max: {
                                          _maximumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")}"
                );
            }

            var highList = new List<List<string>>();
            var majorVersion = new List<string>();

            foreach (var version in _existVersions
                                    .Where(
                                        version => !onlyStable
                                                   || (!version.Any(v => v.Contains('-')) && version[0][0] != '0')
                                    )
                                    .Where(version => !majorVersion.Contains(version[0])))
            {
                highList.Add(version);
                majorVersion.Add(version[0]);
            }

            highList.Reverse();

            foreach (var high in highList.Where(IsAllowedVersion))
            {
                return high.Aggregate((now, next) => now + "." + next);
            }

            throw new InvalidOperationException(
                $@"There is no available version. Versions: {
                    _existVersions.Select(it => it?.Aggregate((prev, curr) => $"{prev}.{curr}"))
                                  .Aggregate((prev, curr) => $"{prev}, {curr}")} Min: {
                                  _minimumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")} Max: {
                                      _maximumVersion?.Aggregate((prev, curr) => $"{prev}.{curr}")}"
            );
        }

        /// <summary>
        /// <para>Wherether given version is allowed version.</para>
        /// <para>与えられたバージョンが許可されているか。</para>
        /// </summary>
        /// <param name="version">
        /// <para>Version to be checked.</para>
        /// <para>調べるバージョン。</para>
        /// </param>
        /// <returns>
        /// <para>Returns <c>true</c> if allowed.</para>
        /// <para>許可されていれば<c>true</c>が返る。</para>
        /// </returns>
        internal bool IsAllowedVersion(List<string> version)
        {
            var minDiff = _minimumVersion != null ? CompareVersion(version, _minimumVersion) : 1;
            var maxDiff = _maximumVersion != null ? CompareVersion(version, _maximumVersion) : -1;

            return minDiff >= 0
                   && maxDiff <= 0
                   && ((!_excludeMinimum || minDiff != 0) && (!_excludeMaximum || maxDiff != 0));
        }

        private static string[] SplitRange(string range)
        {
            // An unspecified range means any version, as NuGet defines.
            var notation = string.IsNullOrEmpty(range) ? "(, )" : range;
            return notation.Replace(" ", "").Split(',');
        }

        /// <summary>
        /// <para>Compare versions by the same rules as NuGet. Omitted numbers are 0, build metadata is ignored, and pre-release labels are case-insensitive.</para>
        /// <para>NuGetと同じ規則でバージョンを比較する。省略された数字は0とみなし、ビルドメタデータは無視し、プレリリースのラベルは大文字と小文字を区別しない。</para>
        /// </summary>
        /// <param name="compareVersion">compare version</param>
        /// <param name="baseVersion">base version</param>
        /// <returns>If compareVersion is newer version than baseVersion, return positive number. If baseVersion is newer version than compareVersion, return negative number. If both are same version, return 0.</returns>
        private static int CompareVersion(IReadOnlyList<string> compareVersion, IReadOnlyList<string> baseVersion)
        {
            var compareWithoutMetadata = string.Join(".", compareVersion).Split('+')[0];
            var baseWithoutMetadata = string.Join(".", baseVersion).Split('+')[0];

            // Only the first hyphen separates the numbers from the labels. The labels can also contain hyphens.
            var splitedCompare = compareWithoutMetadata.Split('-', 2);
            var splitedBase = baseWithoutMetadata.Split('-', 2);

            var numberDiff = CompareIdentifiers(PadNumbers(splitedCompare[0]), PadNumbers(splitedBase[0]));
            if (numberDiff != 0)
            {
                return numberDiff;
            }

            var isCompareStable = splitedCompare.Length == 1;
            var isBaseStable = splitedBase.Length == 1;
            if (isCompareStable || isBaseStable)
            {
                // A stable version is newer than the pre-release versions of the same numbers.
                return isCompareStable.CompareTo(isBaseStable);
            }

            var compareLabels = splitedCompare[1].Split('.');
            var baseLabels = splitedBase[1].Split('.');
            var labelDiff = CompareIdentifiers(compareLabels, baseLabels);
            return labelDiff != 0 ? labelDiff : compareLabels.Length - baseLabels.Length;
        }

        private static IEnumerable<string> PadNumbers(string numbers)
        {
            // NuGet versions have up to four numbers.
            return numbers.Split('.').Concat(Enumerable.Repeat("0", 4)).Take(4);
        }

        /// <summary>
        /// <para>Compare identifiers in order and return the first difference. When the lengths differ, the extra identifiers are not compared, so the caller must handle the difference in length.</para>
        /// <para>識別子を先頭から順に比較し、最初の差を返す。長さが違うとき、余った識別子は比較しないので、長さの違いは呼び出し元で扱う必要がある。</para>
        /// </summary>
        private static int CompareIdentifiers(IEnumerable<string> compareIdentifiers, IEnumerable<string> baseIdentifiers)
        {
            return compareIdentifiers
                .Zip(baseIdentifiers, (compareIdentifier, baseIdentifier) => (compareIdentifier, baseIdentifier))
                .Select(pair => CompareIdentifier(pair.compareIdentifier, pair.baseIdentifier))
                .FirstOrDefault(diff => diff != 0);
        }

        private static int CompareIdentifier(string compareIdentifier, string baseIdentifier)
        {
            var isNumberCompare = int.TryParse(compareIdentifier, out var compareNumber);
            var isNumberBase = int.TryParse(baseIdentifier, out var baseNumber);
            if (isNumberCompare && isNumberBase)
            {
                return compareNumber.CompareTo(baseNumber);
            }

            if (isNumberCompare != isNumberBase)
            {
                // Numbers are older than strings.
                return isNumberCompare ? -1 : 1;
            }

            return string.Compare(compareIdentifier, baseIdentifier, StringComparison.OrdinalIgnoreCase);
        }
    }
}
