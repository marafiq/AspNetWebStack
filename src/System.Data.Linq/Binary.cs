// System.Data.Linq.Binary, as in .NET Framework 4.8: an immutable byte array with value equality.
using System.Runtime.Serialization;
using System.Text;

namespace System.Data.Linq
{
    [DataContract]
    [Serializable]
    public sealed class Binary : IEquatable<Binary>
    {
        [DataMember(Name = "Bytes")]
        private byte[] bytes;
        private int? hashCode;

        public Binary(byte[] value)
        {
            if (value == null)
            {
                bytes = Array.Empty<byte>();
            }
            else
            {
                bytes = new byte[value.Length];
                Array.Copy(value, bytes, value.Length);
            }
            ComputeHash();
        }

        public byte[] ToArray()
        {
            byte[] copy = new byte[bytes.Length];
            Array.Copy(bytes, copy, copy.Length);
            return copy;
        }

        public int Length => bytes.Length;

        public static implicit operator Binary(byte[] value) => new Binary(value);

        public bool Equals(Binary other) => EqualsTo(other);

        public static bool operator ==(Binary binary1, Binary binary2)
        {
            if ((object)binary1 == (object)binary2) return true;
            if ((object)binary1 == null && (object)binary2 == null) return true;
            if ((object)binary1 == null || (object)binary2 == null) return false;
            return binary1.EqualsTo(binary2);
        }

        public static bool operator !=(Binary binary1, Binary binary2) => !(binary1 == binary2);

        public override bool Equals(object obj) => EqualsTo(obj as Binary);

        public override int GetHashCode()
        {
            if (!hashCode.HasValue) ComputeHash();
            return hashCode.Value;
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append('"');
            sb.Append(Convert.ToBase64String(bytes, 0, bytes.Length));
            sb.Append('"');
            return sb.ToString();
        }

        private bool EqualsTo(Binary binary)
        {
            if ((object)this == (object)binary) return true;
            if ((object)binary == null) return false;
            if (bytes.Length != binary.bytes.Length) return false;
            if (GetHashCode() != binary.GetHashCode()) return false;
            for (int i = 0, n = bytes.Length; i < n; i++)
            {
                if (bytes[i] != binary.bytes[i]) return false;
            }
            return true;
        }

        // Same hash as 4.8 so persisted hashes and ordering match.
        private void ComputeHash()
        {
            int s = 314, t = 159;
            hashCode = 0;
            for (int i = 0; i < bytes.Length; i++)
            {
                hashCode = hashCode * s + bytes[i];
                s = s * t;
            }
        }
    }
}
