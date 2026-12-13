// 4.8's SessionStateUtility (reference source State/SessionStateUtil.cs): what a session state module uses to attach its session
// to the request, read the request's session needs, raise Session_End, and (internally) serialize SessionStateStoreData in 4.8's format.
using System.IO;
using System.IO.Compression;
using System.Runtime.Serialization;

namespace System.Web.SessionState {
  public static class SessionStateUtility {
    internal const string SESSION_KEY = SessionStateHooks.SessionKey;

    // Kept for code that sets it; 4.8 handed it to BinaryFormatter, which .NET 10 does not have, so nothing reads it.
    public static ISurrogateSelector SerializationSurrogateSelector { get; set; }

    // Runs global.asax's Session_End for the session, as 4.8's HttpApplicationFactory.EndSession.
    public static void RaiseSessionEnd(IHttpSessionState session, object eventSource, EventArgs eventArgs)
      => HttpApplication.EndSession(new HttpSessionState(session));

    public static void AddHttpSessionStateToContext(HttpContext context, IHttpSessionState container) {
      var sessionState = new HttpSessionState(container);
      try {
        context.Items.Add(SESSION_KEY, sessionState);
      }
      catch (ArgumentException) {
        throw new HttpException(SessionStateMessages.Cant_have_multiple_session_module);
      }
    }

    public static void RemoveHttpSessionStateFromContext(HttpContext context) => context.Items.Remove(SESSION_KEY);

    public static IHttpSessionState GetHttpSessionStateFromContext(HttpContext context) => context.Session?.Container;

    // 4.8 clones the session-scoped <object runat="server"> declarations of global.asax; an MVC application has none.
    public static HttpStaticObjectsCollection GetSessionStaticObjects(HttpContext context) => new HttpStaticObjectsCollection();

    public static bool IsSessionStateRequired(HttpContext context) => context.RequiresSessionState;

    public static bool IsSessionStateReadOnly(HttpContext context) => context.ReadOnlySessionState;

    internal static SessionStateStoreData CreateLegitStoreData(HttpContext context, ISessionStateItemCollection sessionItems, HttpStaticObjectsCollection staticObjects, int timeout) {
      sessionItems ??= new SessionStateItemCollection();
      if (staticObjects == null && context != null) staticObjects = GetSessionStaticObjects(context);
      return new SessionStateStoreData(sessionItems, staticObjects, timeout);
    }

    // 4.8's format: timeout, has-items, has-static-objects, the items, 0xff.
    internal static void Serialize(SessionStateStoreData item, Stream stream) {
      var writer = new BinaryWriter(stream);
      writer.Write(item.Timeout);
      bool hasItems = item.Items != null && item.Items.Count != 0;
      writer.Write(hasItems);
      // Static objects are never accessed here (see GetSessionStaticObjects), so there are none to write.
      writer.Write(false);
      if (hasItems) {
        if (item.Items is not SessionStateItemCollection items)
          throw new HttpException(SessionStateMessages.Cant_serialize_session_state);
        items.Serialize(writer);
      }
      writer.Write(unchecked((byte)0xff));
      writer.Flush();
    }

    internal static SessionStateStoreData Deserialize(HttpContext context, Stream stream) {
      int timeout;
      SessionStateItemCollection sessionItems;
      HttpStaticObjectsCollection staticObjects;
      try {
        var reader = new BinaryReader(stream);
        timeout = reader.ReadInt32();
        bool hasItems = reader.ReadBoolean();
        bool hasStaticObjects = reader.ReadBoolean();
        sessionItems = hasItems ? SessionStateItemCollection.Deserialize(reader) : new SessionStateItemCollection();
        // 4.8 writes session static objects with BinaryFormatter; only a Web Forms global.asax declares them.
        if (hasStaticObjects) throw new HttpException(SessionStateMessages.Invalid_session_state, new NotSupportedException(SessionStateMessages.BinaryFormatterGoneRead));
        staticObjects = GetSessionStaticObjects(context);
        if (reader.ReadByte() != 0xff) throw new HttpException(SessionStateMessages.Invalid_session_state);
      }
      catch (EndOfStreamException) {
        throw new HttpException(SessionStateMessages.Invalid_session_state);
      }
      return new SessionStateStoreData(sessionItems, staticObjects, timeout);
    }

    internal static void SerializeStoreData(SessionStateStoreData item, int initialStreamSize, out byte[] buf, out int length, bool compressionEnabled) {
      using var s = new MemoryStream(initialStreamSize);
      Serialize(item, s);
      if (compressionEnabled) {
        byte[] serializedBuffer = s.GetBuffer();
        int serializedLength = (int)s.Length;
        s.SetLength(0);
        using (var zipStream = new DeflateStream(s, CompressionMode.Compress, true)) zipStream.Write(serializedBuffer, 0, serializedLength);
        s.WriteByte(0xff);
      }
      buf = s.GetBuffer();
      length = (int)s.Length;
    }

    internal static SessionStateStoreData DeserializeStoreData(HttpContext context, Stream stream, bool compressionEnabled) {
      if (compressionEnabled) {
        using var zipStream = new DeflateStream(stream, CompressionMode.Decompress, true);
        return Deserialize(context, zipStream);
      }
      return Deserialize(context, stream);
    }
  }
}
