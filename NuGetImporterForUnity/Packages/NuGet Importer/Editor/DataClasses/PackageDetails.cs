using System;

namespace kumaS.NuGetImporter.Editor.DataClasses
{
    /// <summary>
    /// <para>Details of a package version, located at the nuget_id of <see cref="Catalogentry"/>.<see href="https://learn.microsoft.com/en-us/nuget/api/catalog-resource#package-details-catalog-items"/></para>
    /// <para>パッケージのバージョンの詳細。<see cref="Catalogentry"/>のnuget_idの場所にある。<see href="https://learn.microsoft.com/ja-jp/nuget/api/catalog-resource#package-details-catalog-items"/></para>
    /// </summary>
    /// <remarks>
    /// <para>NuGet returns some arrays as a single object when they have only one element. JsonUtility cannot read them as arrays, so they become null. The comments of the fields indicate which arrays are affected.</para>
    /// <para>NuGetは、一部の配列を、要素が1つのときに単体のオブジェクトとして返す。JsonUtilityはこれを配列として読めないので、nullになる。該当する配列は、フィールドのコメントに示す。</para>
    /// </remarks>
    [Serializable]
    public class PackageDetails
    {
        public string nuget_id;
        public string[] nuget_type;
        public string commitId;
        public string commitTimeStamp;
        public string authors;
        public string contentFiles;
        public string copyright;
        public string created;
        public Dependencygroup[] dependencyGroups;
        public PackageDeprecation deprecation;
        public string description;
        public bool developmentDependency;

        /// <value>
        /// <para>Assemblies of .NET Framework that the package refers to. Null if there is only one group.</para>
        /// <para>パッケージが参照する.NET Frameworkのアセンブリ。グループが1つだけのときはnull。</para>
        /// </value>
        public FrameworkAssemblyGroup[] frameworkAssemblyGroup;

        public string frameworkReferences;
        public string iconFile;
        public string iconUrl;
        public string id;
        public bool isPrerelease;
        public string language;
        public string lastEdited;
        public string licenseExpression;
        public string licenseFile;
        public string licenseUrl;
        public bool listed;
        public string minClientVersion;

        /// <value>
        /// <para>Files and folders in the package. The NuGet API documentation does not describe this property.</para>
        /// <para>パッケージの中のファイルとフォルダー。NuGetのAPIの文書には記載がない。</para>
        /// </value>
        public PackageEntry[] packageEntries;

        public string packageHash;
        public string packageHashAlgorithm;
        public long packageSize;
        public Packagetype[] packageTypes;
        public string projectUrl;
        public string published;
        public string readmeFile;
        public PackageReferences references;
        public string releaseNotes;
        public PackageRepository repository;
        public bool requireLicenseAcceptance;
        public bool serviceable;
        public string summary;
        public string[] tags;
        public string title;
        public string verbatimVersion;
        public string version;
        public PackageVulnerability[] vulnerabilities;
    }

    /// <summary>
    /// <para>File or folder in a package.</para>
    /// <para>パッケージの中のファイルまたはフォルダー。</para>
    /// </summary>
    [Serializable]
    public class PackageEntry
    {
        public string nuget_id;
        public string nuget_type;
        public long compressedLength;

        /// <value>
        /// <para>Path from the root of the package, separated by slashes. The path of a folder ends with a slash.</para>
        /// <para>パッケージのルートからの、スラッシュ区切りのパス。フォルダーのパスはスラッシュで終わる。</para>
        /// </value>
        public string fullName;

        public long length;
        public string name;
    }

    [Serializable]
    public class PackageDeprecation
    {
        public string nuget_id;
        public AlternatePackage alternatePackage;
        public string message;
        public string[] reasons;
    }

    [Serializable]
    public class AlternatePackage
    {
        public string nuget_id;
        public string id;
        public string range;
    }

    [Serializable]
    public class FrameworkAssemblyGroup
    {
        public string nuget_id;

        /// <value>
        /// <para>Names of the assemblies. Null if there is only one assembly.</para>
        /// <para>アセンブリの名前。アセンブリが1つだけのときはnull。</para>
        /// </value>
        public string[] assembly;

        public string targetFramework;
    }

    /// <summary>
    /// <para>Assemblies that a project should refer to when it uses the package.</para>
    /// <para>パッケージを使うプロジェクトが参照するべきアセンブリ。</para>
    /// </summary>
    [Serializable]
    public class PackageReferences
    {
        public string nuget_id;

        /// <value>
        /// <para>Assemblies for each framework.</para>
        /// <para>フレームワークごとのアセンブリ。</para>
        /// </value>
        public PackageReferenceGroup[] dependencyGroups;

        /// <value>
        /// <para>Assemblies when they are not divided by framework.</para>
        /// <para>フレームワークごとに分かれていないときのアセンブリ。</para>
        /// </value>
        public PackageReferenceGroup group;
    }

    [Serializable]
    public class PackageReferenceGroup
    {
        public string nuget_id;
        public string nuget_type;

        /// <value>
        /// <para>Assemblies to refer to. Null if there is only one assembly.</para>
        /// <para>参照するアセンブリ。アセンブリが1つだけのときはnull。</para>
        /// </value>
        public PackageReferenceFile[] reference;

        public string targetFramework;
    }

    [Serializable]
    public class PackageReferenceFile
    {
        public string nuget_id;
        public string file;
    }

    [Serializable]
    public class PackageRepository
    {
        public string nuget_id;
        public string branch;
        public string commit;
        public string type;
        public string url;
    }

    [Serializable]
    public class PackageVulnerability
    {
        public string nuget_id;
        public string nuget_type;
        public string advisoryUrl;

        /// <value>
        /// <para>"0" is low, "1" is moderate, "2" is high, and "3" is critical.</para>
        /// <para>"0"は低、"1"は中、"2"は高、"3"は重大。</para>
        /// </value>
        public string severity;
    }
}