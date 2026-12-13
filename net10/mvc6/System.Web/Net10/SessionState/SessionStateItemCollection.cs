// 4.8's SessionStateItemCollection (reference source State/SessionStateItemCollection.cs) and AltSerialization (Util/altserialization.cs):
// the same binary format, so data written by 4.8 for the types below reads back here and the other way round, and the same lazy,
// per-item deserialization. 4.8 writes any other type with BinaryFormatter; .NET 10 has no BinaryFormatter, so such an item throws
// an HttpException that names its type, when it is written and when a 4.8-written one is read.
using System.Collections;
using System.Collections.Specialized;
using System.IO;
using System.Runtime.Serialization;

namespace System.Web.SessionState {
  public sealed class SessionStateItemCollection : NameObjectCollectionBase, ISessionStateItemCollection {
    // 4.8's Misc.CaseInsensitiveInvariantKeyComparer.
    static readonly StringComparer s_keyComparer = StringComparer.Create(System.Globalization.CultureInfo.InvariantCulture, true);

    sealed class KeyedCollection : NameObjectCollectionBase {
      internal KeyedCollection(int count) : base(count, s_keyComparer) { }

      internal object this[string name] {
        get => BaseGet(name);
        set {
          object oldValue = BaseGet(name);
          if (oldValue == null && value == null) return;
          BaseSet(name, value);
        }
      }

      internal object this[int index] => BaseGet(index);

      internal void Remove(string name) => BaseRemove(name);

      internal void RemoveAt(int index) => BaseRemoveAt(index);

      internal void Clear() => BaseClear();

      internal string GetKey(int index) => BaseGetKey(index);

      internal bool ContainsKey(string name) => BaseGet(name) != null;
    }

    sealed class SerializedItemPosition {
      int _offset;
      readonly int _dataLength;

      internal SerializedItemPosition(int offset, int dataLength) {
        _offset = offset;
        _dataLength = dataLength;
      }

      internal int Offset => _offset;

      internal int DataLength => _dataLength;

      internal void MarkDeserializedOffset() => _offset = -1;

      internal void MarkDeserializedOffsetAndCheck() {
        if (_offset >= 0) MarkDeserializedOffset();
      }

      internal bool IsDeserialized => _offset < 0;
    }

    static readonly Hashtable s_immutableTypes;
    const int NO_NULL_KEY = -1;
    const int SIZE_OF_INT32 = 4;
    bool _dirty;
    KeyedCollection _serializedItems;
    Stream _stream;
    int _iLastOffset;
    readonly object _serializedItemsLock = new object();

    public SessionStateItemCollection() : base(s_keyComparer) { }

    static SessionStateItemCollection() {
      s_immutableTypes = new Hashtable(19);
      foreach (var t in new[] { typeof(string), typeof(int), typeof(bool), typeof(DateTime), typeof(decimal), typeof(byte), typeof(char), typeof(float),
        typeof(double), typeof(sbyte), typeof(short), typeof(long), typeof(ushort), typeof(uint), typeof(ulong), typeof(TimeSpan), typeof(Guid),
        typeof(IntPtr), typeof(UIntPtr) })
        s_immutableTypes.Add(t, t);
    }

    internal static bool IsImmutable(object o) => s_immutableTypes[o.GetType()] != null;

    internal void DeserializeAllItems() {
      if (_serializedItems == null) return;
      lock (_serializedItemsLock) {
        for (int i = 0; i < _serializedItems.Count; i++) DeserializeItem(_serializedItems.GetKey(i), false);
      }
    }

    void DeserializeItem(int index) {
      if (_serializedItems == null) return;
      lock (_serializedItemsLock) {
        if (index >= _serializedItems.Count) return;
        DeserializeItem(_serializedItems.GetKey(index), false);
      }
    }

    void DeserializeItem(string name, bool check) {
      lock (_serializedItemsLock) {
        if (check) {
          if (_serializedItems == null) return;
          if (!_serializedItems.ContainsKey(name)) return;
        }
        var position = (SerializedItemPosition)_serializedItems[name];
        if (position.IsDeserialized) return;
        _stream.Seek(position.Offset, SeekOrigin.Begin);
        object val = AltSerialization.ReadValueFromStream(new BinaryReader(_stream));
        BaseSet(name, val);
        position.MarkDeserializedOffsetAndCheck();
      }
    }

    void MarkItemDeserialized(string name) {
      if (_serializedItems == null) return;
      lock (_serializedItemsLock) {
        if (_serializedItems.ContainsKey(name)) ((SerializedItemPosition)_serializedItems[name]).MarkDeserializedOffset();
      }
    }

    void MarkItemDeserialized(int index) {
      if (_serializedItems == null) return;
      lock (_serializedItemsLock) {
        if (index >= _serializedItems.Count) return;
        ((SerializedItemPosition)_serializedItems[index]).MarkDeserializedOffset();
      }
    }

    public bool Dirty {
      get => _dirty;
      set => _dirty = value;
    }

    public object this[string name] {
      get {
        DeserializeItem(name, true);
        object obj = BaseGet(name);
        // A mutable item can be changed without the setter, so reading one marks the collection dirty.
        if (obj != null && !IsImmutable(obj)) _dirty = true;
        return obj;
      }
      set {
        MarkItemDeserialized(name);
        BaseSet(name, value);
        _dirty = true;
      }
    }

    public object this[int index] {
      get {
        DeserializeItem(index);
        object obj = BaseGet(index);
        if (obj != null && !IsImmutable(obj)) _dirty = true;
        return obj;
      }
      set {
        MarkItemDeserialized(index);
        BaseSet(index, value);
        _dirty = true;
      }
    }

    public void Remove(string name) {
      lock (_serializedItemsLock) {
        _serializedItems?.Remove(name);
        BaseRemove(name);
        _dirty = true;
      }
    }

    public void RemoveAt(int index) {
      lock (_serializedItemsLock) {
        if (_serializedItems != null && index < _serializedItems.Count) _serializedItems.RemoveAt(index);
        BaseRemoveAt(index);
        _dirty = true;
      }
    }

    public void Clear() {
      lock (_serializedItemsLock) {
        _serializedItems?.Clear();
        BaseClear();
        _dirty = true;
      }
    }

    // Every item is deserialized first, or deserializing one while enumerating would change the collection.
    public override IEnumerator GetEnumerator() {
      DeserializeAllItems();
      return base.GetEnumerator();
    }

    public override KeysCollection Keys {
      get {
        DeserializeAllItems();
        return base.Keys;
      }
    }

    public void Serialize(BinaryWriter writer) {
      ArgumentNullException.ThrowIfNull(writer);
      int count;
      int i;
      long iOffsetStart;
      long iValueStart;
      string key;
      long curPos;
      byte[] buffer = null;
      Stream baseStream = writer.BaseStream;

      lock (_serializedItemsLock) {
        count = Count;
        writer.Write(count);
        if (count > 0) {
          if (BaseGet(null) != null) {
            for (i = 0; i < count; i++) {
              key = BaseGetKey(i);
              if (key == null) {
                writer.Write(i);
                break;
              }
            }
          }
          else {
            writer.Write(NO_NULL_KEY);
          }

          for (i = 0; i < count; i++) {
            key = BaseGetKey(i);
            if (key != null) writer.Write(key);
          }

          // Room for the offsets: the end offset of each item, counted from the start of the values.
          iOffsetStart = baseStream.Position;
          baseStream.Seek(SIZE_OF_INT32 * count, SeekOrigin.Current);
          iValueStart = baseStream.Position;

          for (i = 0; i < count; i++) {
            if (_serializedItems != null && i < _serializedItems.Count && !((SerializedItemPosition)_serializedItems[i]).IsDeserialized) {
              // Read from the store and never touched: copy its bytes over as they are.
              var position = (SerializedItemPosition)_serializedItems[i];
              _stream.Seek(position.Offset, SeekOrigin.Begin);
              if (buffer == null || buffer.Length < position.DataLength) buffer = new byte[position.DataLength];
              _stream.ReadExactly(buffer, 0, position.DataLength);
              baseStream.Write(buffer, 0, position.DataLength);
            }
            else {
              AltSerialization.WriteValueToStream(BaseGet(i), writer);
            }

            curPos = baseStream.Position;
            baseStream.Seek(i * SIZE_OF_INT32 + iOffsetStart, SeekOrigin.Begin);
            writer.Write((int)(curPos - iValueStart));
            baseStream.Seek(curPos, SeekOrigin.Begin);
          }
        }
      }
    }

    public static SessionStateItemCollection Deserialize(BinaryReader reader) {
      ArgumentNullException.ThrowIfNull(reader);
      var d = new SessionStateItemCollection();
      int count = reader.ReadInt32();
      if (count > 0) {
        int nullKey = reader.ReadInt32();
        d._serializedItems = new KeyedCollection(count);
        for (int i = 0; i < count; i++) {
          string key = i == nullKey ? null : reader.ReadString();
          // Added with a null value first, so the items keep their order.
          d.BaseSet(key, null);
        }

        int offset0 = reader.ReadInt32();
        d._serializedItems[d.BaseGetKey(0)] = new SerializedItemPosition(0, offset0);
        int offset1;
        for (int i = 1; i < count; i++) {
          offset1 = reader.ReadInt32();
          d._serializedItems[d.BaseGetKey(i)] = new SerializedItemPosition(offset0, offset1 - offset0);
          offset0 = offset1;
        }

        // The end of the last item is the length of all the values.
        d._iLastOffset = offset0;
        var buffer = new byte[d._iLastOffset];
        int bytesRead = reader.BaseStream.ReadAtLeast(buffer, d._iLastOffset, throwOnEndOfStream: false);
        if (bytesRead != d._iLastOffset) throw new HttpException(SessionStateMessages.Invalid_session_state);
        d._stream = new MemoryStream(buffer);
      }
      d._dirty = false;
      return d;
    }
  }

  internal static class AltSerialization {
    enum TypeID : byte {
      String = 1, Int32, Boolean, DateTime, Decimal, Byte, Char, Single, Double, SByte, Int16, Int64, UInt16, UInt32, UInt64, TimeSpan, Guid,
      IntPtr, UIntPtr, Object, Null,
    }

    internal static void WriteValueToStream(object value, BinaryWriter writer) {
      switch (value) {
        case null: writer.Write((byte)TypeID.Null); break;
        case string v: writer.Write((byte)TypeID.String); writer.Write(v); break;
        case int v: writer.Write((byte)TypeID.Int32); writer.Write(v); break;
        case bool v: writer.Write((byte)TypeID.Boolean); writer.Write(v); break;
        // 4.8 writes the ticks alone; the Kind is not kept.
        case DateTime v: writer.Write((byte)TypeID.DateTime); writer.Write(v.Ticks); break;
        case decimal v:
          writer.Write((byte)TypeID.Decimal);
          foreach (var bit in decimal.GetBits(v)) writer.Write(bit);
          break;
        case byte v: writer.Write((byte)TypeID.Byte); writer.Write(v); break;
        case char v: writer.Write((byte)TypeID.Char); writer.Write(v); break;
        case float v: writer.Write((byte)TypeID.Single); writer.Write(v); break;
        case double v: writer.Write((byte)TypeID.Double); writer.Write(v); break;
        case sbyte v: writer.Write((byte)TypeID.SByte); writer.Write(v); break;
        case short v: writer.Write((byte)TypeID.Int16); writer.Write(v); break;
        case long v: writer.Write((byte)TypeID.Int64); writer.Write(v); break;
        case ushort v: writer.Write((byte)TypeID.UInt16); writer.Write(v); break;
        case uint v: writer.Write((byte)TypeID.UInt32); writer.Write(v); break;
        case ulong v: writer.Write((byte)TypeID.UInt64); writer.Write(v); break;
        case TimeSpan v: writer.Write((byte)TypeID.TimeSpan); writer.Write(v.Ticks); break;
        case Guid v: writer.Write((byte)TypeID.Guid); writer.Write(v.ToByteArray()); break;
        case IntPtr v:
          writer.Write((byte)TypeID.IntPtr);
          if (IntPtr.Size == 4) writer.Write(v.ToInt32()); else writer.Write(v.ToInt64());
          break;
        case UIntPtr v:
          writer.Write((byte)TypeID.UIntPtr);
          if (UIntPtr.Size == 4) writer.Write(v.ToUInt32()); else writer.Write(v.ToUInt64());
          break;
        default:
          throw new HttpException(SessionStateMessages.Cant_serialize_session_state,
            new NotSupportedException(SessionStateMessages.BinaryFormatterGone(value.GetType())));
      }
    }

    internal static object ReadValueFromStream(BinaryReader reader) {
      var id = (TypeID)reader.ReadByte();
      switch (id) {
        case TypeID.String: return reader.ReadString();
        case TypeID.Int32: return reader.ReadInt32();
        case TypeID.Boolean: return reader.ReadBoolean();
        case TypeID.DateTime: return new DateTime(reader.ReadInt64());
        case TypeID.Decimal: {
          var bits = new int[4];
          for (int i = 0; i < 4; i++) bits[i] = reader.ReadInt32();
          return new decimal(bits);
        }
        case TypeID.Byte: return reader.ReadByte();
        case TypeID.Char: return reader.ReadChar();
        case TypeID.Single: return reader.ReadSingle();
        case TypeID.Double: return reader.ReadDouble();
        case TypeID.SByte: return reader.ReadSByte();
        case TypeID.Int16: return reader.ReadInt16();
        case TypeID.Int64: return reader.ReadInt64();
        case TypeID.UInt16: return reader.ReadUInt16();
        case TypeID.UInt32: return reader.ReadUInt32();
        case TypeID.UInt64: return reader.ReadUInt64();
        case TypeID.TimeSpan: return new TimeSpan(reader.ReadInt64());
        case TypeID.Guid: return new Guid(reader.ReadBytes(16));
        case TypeID.IntPtr: return IntPtr.Size == 4 ? new IntPtr(reader.ReadInt32()) : new IntPtr(reader.ReadInt64());
        case TypeID.UIntPtr: return UIntPtr.Size == 4 ? new UIntPtr(reader.ReadUInt32()) : new UIntPtr(reader.ReadUInt64());
        case TypeID.Object:
          throw new HttpException(SessionStateMessages.Invalid_session_state,
            new NotSupportedException(SessionStateMessages.BinaryFormatterGoneRead));
        case TypeID.Null: return null;
        default: return null;
      }
    }
  }

  // 4.8's messages (System.Web.txt) for session state, and this runtime's own where .NET 10 differs.
  internal static class SessionStateMessages {
    internal const string Invalid_session_state = "The session state information is invalid and might be corrupted.";
    internal const string Cant_serialize_session_state = "Unable to serialize the session state. In 'StateServer' and 'SQLServer' mode, ASP.NET will serialize the session state objects, and as a result non-serializable objects or MarshalByRef objects are not permitted. The same restriction applies if similar serialization is done by the custom session state store in 'Custom' mode.";
    internal const string Null_value_for_SessionStateItemCollection = "The SessionStateStoreData returned by ISessionStateStore has a null value for Items.";
    internal const string Cant_have_multiple_session_module = "Another component has already added an HttpSessionState to the context. Please make sure only one session state module should be registered.";
    internal const string Missing_session_custom_provider = "The custom session state store provider '{0}' is not found.";
    internal const string Invalid_session_custom_provider = "The custom session state store provider name '{0}' is invalid.";
    internal const string SessionIDManager_uninit = "SessionIDManager is not initialized. Call Initialize() method first.";
    internal const string SessionIDManager_InitializeRequest_not_called = "ISessionIDManager.InitializeRequest has not been called for this request yet. In each request, please first call ISessionIDManager.InitializeRequest before calling other methods.";
    internal const string Cant_save_session_id_because_response_was_flushed = "Session state has created a session id, but cannot save it because the response was already flushed by the application.";
    internal const string Cant_save_session_id_because_id_is_invalid = "Cannot save the session id because it is invalid.  Session ID={0}";
    internal const string Session_id_too_long = "The session ID is longer than the maximum limit of {0} characters. Session ID={1}";
    internal const string Request_timed_out = "Request timed out.";
    internal const string Cookieless_not_supported = "Cookieless session state (<sessionState cookieless=\"UseUri\">) is not supported on .NET 10: the session ID cannot be carried in the URL. Use cookies.";

    internal static string BinaryFormatterGone(Type type) =>
      $"Session item of type '{type.FullName}' cannot be serialized: ASP.NET 4.8 wrote non-primitive session items with BinaryFormatter, which .NET 10 does not have. " +
      "Only String, Boolean, Char, the integer and floating-point types, Decimal, DateTime, TimeSpan, Guid, IntPtr, UIntPtr and null are serialized. " +
      "Store such values in a form of one of those types (for example a JSON string), or use a session state store provider that serializes items itself.";

    internal const string BinaryFormatterGoneRead =
      "The serialized session state holds an item that ASP.NET 4.8 wrote with BinaryFormatter (a non-primitive type), which .NET 10 cannot read.";
  }
}
