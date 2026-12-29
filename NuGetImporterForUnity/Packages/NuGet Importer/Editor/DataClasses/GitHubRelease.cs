using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

namespace kumaS.NuGetImporter.Editor.DataClasses
{
    /// <summary>
    /// <para>List of releases returned by the GitHub API.</para>
    /// <para>GitHubのAPIが返すリリースの一覧。</para>
    /// </summary>
    [Serializable]
    internal class GitHubReleaseList
    {
        public GitHubRelease[] releases;

        /// <summary>
        /// <para>Get the highest version among the releases, excluding prereleases.</para>
        /// <para>プレリリースを除いたリリースの中で、最も高いバージョンを取得する。</para>
        /// </summary>
        /// <param name="releasesJson">
        /// <para>JSON returned by the "List releases" endpoint of the GitHub API.<see href="https://docs.github.com/en/rest/releases/releases#list-releases"/></para>
        /// <para>GitHubのAPIの、リリースの一覧を取得するエンドポイントが返すJSON。<see href="https://docs.github.com/ja/rest/releases/releases#list-releases"/></para>
        /// </param>
        /// <returns>
        /// <para>Highest version</para>
        /// <para>最も高いバージョン</para>
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// <para>Thrown when the response has no released version.</para>
        /// <para>応答にリリース済みのバージョンがないときthrowされる。</para>
        /// </exception>
        internal static string GetHighestVersion(string releasesJson)
        {
            // The response is a top-level array, which JsonUtility cannot read.
            GitHubReleaseList list = JsonUtility.FromJson<GitHubReleaseList>("{\"releases\":" + releasesJson + "}");
            List<string> versions = SemVer.SortVersion(
                list.releases
                    .Where(release => !release.prerelease && !string.IsNullOrEmpty(release.tag_name))
                    .Select(release => release.tag_name)
            );
            return versions.Any()
                ? versions[0]
                : throw new InvalidOperationException("There is no released version in the response.");
        }
    }

    /// <summary>
    /// <para>Release on GitHub.</para>
    /// <para>GitHubのリリース。</para>
    /// </summary>
    [Serializable]
    internal class GitHubRelease
    {
        /// <value>
        /// <para>Name of the release tag. This project manages versions with release tags.</para>
        /// <para>リリースタグの名前。このプロジェクトでは、バージョンをリリースタグで運用している。</para>
        /// </value>
        public string tag_name;

        public bool prerelease;
    }
}
