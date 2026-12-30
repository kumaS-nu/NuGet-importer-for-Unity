using System;

namespace kumaS.NuGetImporter.Editor.DataClasses
{
    /// <summary>
    /// <para>String compared without distinguishing uppercase and lowercase letters. The original spelling is kept for display and saving.</para>
    /// <para>大文字と小文字を区別せずに比較する文字列。元の綴りは、表示と保存のために保持する。</para>
    /// </summary>
    public readonly struct CaseInsensitiveString : IEquatable<CaseInsensitiveString>
    {
        private readonly string _value;

        private CaseInsensitiveString(string value)
        {
            _value = value;
        }

        public static implicit operator CaseInsensitiveString(string value)
        {
            return new CaseInsensitiveString(value);
        }

        public static bool operator ==(CaseInsensitiveString left, CaseInsensitiveString right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(CaseInsensitiveString left, CaseInsensitiveString right)
        {
            return !left.Equals(right);
        }

        /// <inheritdoc/>
        public bool Equals(CaseInsensitiveString other)
        {
            return StringComparer.OrdinalIgnoreCase.Equals(_value, other._value);
        }

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            return obj is CaseInsensitiveString other && Equals(other);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return _value == null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(_value);
        }

        /// <summary>
        /// <para>Get the string in the original spelling.</para>
        /// <para>元の綴りの文字列を取得する。</para>
        /// </summary>
        /// <returns>
        /// <para>The original string. Null if it was created from null.</para>
        /// <para>元の文字列。nullから作られたときはnull。</para>
        /// </returns>
        public override string ToString()
        {
            return _value;
        }
    }
}
