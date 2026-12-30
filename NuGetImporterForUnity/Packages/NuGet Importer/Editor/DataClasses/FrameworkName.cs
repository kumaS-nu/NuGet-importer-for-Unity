using System;
using System.Collections.Generic;
using System.Linq;

using UnityEditor;

namespace kumaS.NuGetImporter.Editor.DataClasses
{
    public static class FrameworkName
    {
        public static readonly string[] net48 = { ".NETFramework4.8", "net48" };
        public static readonly string[] net472 = { ".NETFramework4.7.2", "net472" };
        public static readonly string[] net471 = { ".NETFramework4.7.1", "net471" };
        public static readonly string[] net47 = { ".NETFramework4.7", "net47" };
        public static readonly string[] net463 = { ".NETFramework4.6.3", "net463" };
        public static readonly string[] net462 = { ".NETFramework4.6.2", "net462" };
        public static readonly string[] net461 = { ".NETFramework4.6.1", "net461" };
        public static readonly string[] net46 = { ".NETFramework4.6", "net46" };
        public static readonly string[] net452 = { ".NETFramework4.5.2", "net452" };
        public static readonly string[] net451 = { ".NETFramework4.5.1", "net451" };
        public static readonly string[] net45 = { ".NETFramework4.5", "net45" };
        public static readonly string[] net403 = { ".NETFramework4.0.3", "net403" };
        public static readonly string[] net40 = { ".NETFramework4.0", "net40" };
        public static readonly string[] net35 = { ".NETFramework3.5", "net35" };
        public static readonly string[] net20 = { ".NETFramework2.0", "net20" };
        public static readonly string[] standard21 = { ".NETStandard2.1", "netstandard2.1" };
        public static readonly string[] standard20 = { ".NETStandard2.0", "netstandard2.0" };
        public static readonly string[] standard17 = { ".NETStandard1.7", "netstandard1.7" };
        public static readonly string[] standard16 = { ".NETStandard1.6", "netstandard1.6" };
        public static readonly string[] standard15 = { ".NETStandard1.5", "netstandard1.5" };
        public static readonly string[] standard14 = { ".NETStandard1.4", "netstandard1.4" };
        public static readonly string[] standard13 = { ".NETStandard1.3", "netstandard1.3" };
        public static readonly string[] standard12 = { ".NETStandard1.2", "netstandard1.2" };
        public static readonly string[] standard11 = { ".NETStandard1.1", "netstandard1.1" };
        public static readonly string[] standard10 = { ".NETStandard1.0", "netstandard1.0" };

        /// <summary>
        /// <para>Available .NETFramework4.6 or lower names</para>
        /// <para>利用可能な.NETFramework4.6以下のの名前</para>
        /// </summary>
        public static List<string> NET4_6
        {
            get
            {
                var ret = new List<string>();
                ret.AddRange(net463);
                ret.AddRange(net462);
                ret.AddRange(net461);
                ret.AddRange(net46);
                ret.AddRange(net452);
                ret.AddRange(net451);
                ret.AddRange(net45);
                ret.AddRange(net403);
                ret.AddRange(net40);
                return ret;
            }
        }

        /// <summary>
        /// <para>Available .NETFramework4.8 or lower names</para>
        /// <para>利用可能な.NETFramework4.8以下のの名前</para>
        /// </summary>
        public static List<string> NET4_8
        {
            get
            {
                var ret = new List<string>();
                ret.AddRange(net48);
                ret.AddRange(net472);
                ret.AddRange(net471);
                ret.AddRange(net47);
                ret.AddRange(NET4_6);
                return ret;
            }
        }

        /// <summary>
        /// <para>Available .NETStandard1.x name</para>
        /// <para>利用可能な.NETStandard1.xの名前</para>
        /// </summary>
        public static List<string> STANDARD1_X
        {
            get
            {
                var ret = new List<string>();
                ret.AddRange(standard17);
                ret.AddRange(standard16);
                ret.AddRange(standard15);
                ret.AddRange(standard14);
                ret.AddRange(standard13);
                ret.AddRange(standard12);
                ret.AddRange(standard11);
                ret.AddRange(standard10);
                return ret;
            }
        }

        /// <summary>
        /// <para>Available .NETStandard name</para>
        /// <para>利用可能な.NETStandardの名前</para>
        /// </summary>
        public static List<string> STANDARD2_0
        {
            get
            {
                var ret = new List<string>();
                ret.AddRange(standard20);
                ret.AddRange(STANDARD1_X);
                return ret;
            }
        }

        /// <summary>
        /// <para>Available .NETStandard2.1 or lower names</para>
        /// <para>利用可能な.NETStandard2.1以下の名前</para>
        /// </summary>
        public static List<string> STANDARD2_1
        {
            get
            {
                var ret = new List<string>();
                ret.AddRange(standard21);
                ret.AddRange(STANDARD2_0);
                return ret;
            }
        }

        /// <summary>
        /// <para>List of framework names to target</para>
        /// <para>対象とするフレームワーク名のリスト</para>
        /// </summary>
        /// <exception cref="System.NotSupportedException">
        /// <para>Thrown when the environment is not .Net4.x equivalent.</para>
        /// <para>.Net4.x equivalent以外の環境のときスローされる。</para>
        /// </exception>
        public static List<string> TARGET
        {
            get
            {
                List<string> ret;
                switch (SelectedBuildTarget.ApiCompatibilityLevel)
                {
                    case ApiCompatibilityLevel.NET_Unity_4_8:
                        ret = NET4_8;
                        ret.AddRange(STANDARD2_1);
                        break;
                    case ApiCompatibilityLevel.NET_Standard:
                        ret = STANDARD2_1;
                        ret.AddRange(NET4_8);
                        break;
                    default:
                        throw new NotSupportedException("Now this is only suppoort .Net4.x equivalent");
                }

                // These are older than any other framework, so use them only when the package has nothing else.
                ret.AddRange(net35);
                ret.AddRange(net20);
                return ret;
            }
        }

        /// <summary>
        /// <para>Get the list of framework names to target with the specified framework first. Use it to match a choice already made: the framework recorded in packages.config when restoring, or the framework whose dependencies were selected when adding.</para>
        /// <para>指定したフレームワークを先頭にした、対象とするフレームワーク名のリストを取得する。すでに決まっている選択に合わせるために使う。復元のときは packages.config に記録されたフレームワークを、新しく追加するときは依存関係の選択に使われたフレームワークを指定する。</para>
        /// </summary>
        /// <param name="framework">
        /// <para>Framework name to put first. The order does not change if it is not a target.</para>
        /// <para>先頭にするフレームワーク名。対象でなければ、順番は変わらない。</para>
        /// </param>
        /// <returns>
        /// <para>List of framework names in order of priority.</para>
        /// <para>優先度の高い順に並べたフレームワーク名のリスト。</para>
        /// </returns>
        /// <exception cref="System.NotSupportedException">
        /// <para>Thrown when the environment is not .Net4.x equivalent.</para>
        /// <para>.Net4.x equivalent以外の環境のときスローされる。</para>
        /// </exception>
        public static List<string> GetTargetWithFirst(string framework)
        {
            IEnumerable<string> names = ALLPLATFORM.FirstOrDefault(platform => platform.Contains(framework))
                                        ?? Enumerable.Empty<string>();
            return names.Union(TARGET).ToList();
        }

        /// <summary>
        /// <para>All framework name</para>
        /// <para>全てのフレームワークの名前</para>
        /// </summary>
        public static List<string[]> ALLPLATFORM
        {
            get
            {
                var ret = new List<string[]>
                {
                    net48,
                    net472,
                    net471,
                    net47,
                    net463,
                    net462,
                    net461,
                    net46,
                    net452,
                    net451,
                    net45,
                    net403,
                    net40,
                    net35,
                    net20,
                    standard21,
                    standard20,
                    standard17,
                    standard16,
                    standard15,
                    standard14,
                    standard13,
                    standard12,
                    standard11,
                    standard10
                };
                return ret;
            }
        }

        /// <summary>
        /// <para>All framework name</para>
        /// <para>全てのフレームワークの名前</para>
        /// </summary>
        public static List<string> ALLFLATPLATFORM
        {
            get => ALLPLATFORM.SelectMany(p => p).ToList();
        }
    }
}
