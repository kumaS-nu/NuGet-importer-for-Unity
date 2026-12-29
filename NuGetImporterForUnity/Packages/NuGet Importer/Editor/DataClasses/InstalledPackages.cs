using System.Collections.Generic;
using System.Xml.Serialization;

namespace kumaS.NuGetImporter.Editor.DataClasses
{
    // メモ: 生成されたコードは、少なくとも .NET Framework 4.5または .NET Core/Standard 2.0 が必要な可能性があります。
    /// <remarks/>
    [System.SerializableAttribute()]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true)]
    [System.Xml.Serialization.XmlRootAttribute("packages", Namespace = "", IsNullable = false)]
    public partial class InstalledPackages
    {
        /// <value>
        /// <para>Serializer for the package list files. It is configured here because it also needs to support the files of version 4.x, whose attribute names start with an uppercase letter.</para>
        /// <para>パッケージ一覧のファイル用のシリアライザ。属性名が大文字で始まる version 4 系のファイルにも対応する必要があるので、ここで設定する。</para>
        /// </value>
        internal static readonly XmlSerializer Serializer = CreateSerializer();

        private List<Package> _packageField;

        /// <remarks/>
        [System.Xml.Serialization.XmlElementAttribute("package")]
        public List<Package> Package
        {
            get => _packageField;
            set => _packageField = value;
        }

        private static XmlSerializer CreateSerializer()
        {
            var serializer = new XmlSerializer(typeof(InstalledPackages));
            serializer.UnknownAttribute += ReadAttributeOfVersion4;
            return serializer;
        }

        private static void ReadAttributeOfVersion4(object sender, XmlAttributeEventArgs e)
        {
            if (!(e.ObjectBeingDeserialized is Package package))
            {
                return;
            }

            switch (e.Attr.Name)
            {
                case "ID":
                    package.ID = e.Attr.Value;
                    break;
                case "Version":
                    package.Version = e.Attr.Value;
                    break;
                case "TargetFramework":
                    package.TargetFramework = e.Attr.Value;
                    break;
                case "AllowedVersions":
                    package.AllowedVersions = e.Attr.Value;
                    break;
            }
        }
    }

    /// <remarks/>
    [System.SerializableAttribute]
    [System.ComponentModel.DesignerCategoryAttribute("code")]
    [System.Xml.Serialization.XmlTypeAttribute(AnonymousType = true)]
    public class Package
    {
        private string _idField;

        [System.Xml.Serialization.XmlIgnore] public SemVer VersionField = new SemVer();

        private string _targetFrameworkField;

        /// <remarks/>
        [System.Xml.Serialization.XmlAttributeAttribute("id")]
        public string ID
        {
            get => _idField;
            set => _idField = value;
        }

        /// <remarks/>
        [System.Xml.Serialization.XmlAttributeAttribute("version")]
        public string Version
        {
            get => VersionField.SelectedVersion;
            set => VersionField.SelectedVersion = value;
        }

        /// <remarks/>
        [System.Xml.Serialization.XmlAttributeAttribute("targetFramework")]
        public string TargetFramework
        {
            get => _targetFrameworkField;
            set => _targetFrameworkField = value;
        }

        /// <remarks/>
        [System.Xml.Serialization.XmlAttributeAttribute("allowedVersions")]
        public string AllowedVersions
        {
            get => VersionField.AllowedVersion;
            set => VersionField.AllowedVersion = value;
        }
    }
}
