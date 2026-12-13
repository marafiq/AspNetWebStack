// 4.8's System.Web.HttpWriter (System.Web/HttpWriter.cs), the TextWriter behind HttpResponse.Output. 4.8 buffered characters and
// bytes in the response's own buffers; here the text is encoded straight into the response body (HttpResponse.OutputStream), which
// the adapters already buffer, through a StreamWriter that is rebuilt when the response encoding or the body stream changes.
// As in 4.8, the writer never writes a byte-order mark, ends lines with CRLF, and Close / Flush do not flush or end the response.
// 4.8's IgnoreFurtherWrites (after Response.End) and the substitution / static-buffer fast paths are not ported.
#nullable disable
using System.IO;
using System.Text;

namespace System.Web
{
    public sealed class HttpWriter : TextWriter
    {
        private readonly HttpResponse _response;
        private StreamWriter _writer;
        private Stream _stream;

        internal HttpWriter(HttpResponse response) : base(null)
        {
            _response = response;
            CoreNewLine = "\r\n".ToCharArray();
        }

        // Called by HttpResponse.ContentEncoding's setter: the next write uses the new encoding.
        internal void UpdateResponseEncoding()
        {
            if (_writer != null)
            {
                _writer.Flush();
                _writer = null;
            }
        }

        // 4.8: true once text was encoded with the response encoding; the Content-Type header then carries its charset.
        internal bool ResponseEncodingUsed { get; private set; }

        private StreamWriter Writer
        {
            get
            {
                ResponseEncodingUsed = true;
                var body = _response.OutputStream;
                if (_writer == null || !ReferenceEquals(body, _stream))
                {
                    _writer?.Flush();
                    _stream = body;
                    // Doesn't own the stream; autoflush keeps the encoded text in the response body after every write.
                    _writer = new StreamWriter(body, HttpResponse.NoPreamble(_response.ContentEncoding), bufferSize: 1024, leaveOpen: true)
                    {
                        AutoFlush = true,
                    };
                }

                return _writer;
            }
        }

        public override Encoding Encoding => Writer.Encoding;

        // 4.8: does nothing (it could be called from a wrapping text writer).
        public override void Close()
        {
        }

        // 4.8: does not flush the response. Pending characters are already in the response body.
        public override void Flush() => _writer?.Flush();

        public override void Write(char ch) => Writer.Write(ch);

        public override void Write(char[] buffer, int index, int count)
        {
            ArgumentNullException.ThrowIfNull(buffer);
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfNegative(count);
            if (buffer.Length - index < count)
            {
                throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            }

            if (count == 0)
            {
                return;
            }

            Writer.Write(buffer, index, count);
        }

        public override void Write(string s)
        {
            if (s == null)
            {
                return;
            }

            Writer.Write(s);
        }

        // Writes a string or a part of it.
        public void WriteString(string s, int index, int count)
        {
            if (s == null)
            {
                return;
            }

            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (index + count > s.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (count > 0)
            {
                Writer.Write(s.AsSpan(index, count));
            }
        }

        public override void Write(object obj)
        {
            if (obj != null)
            {
                Write(obj.ToString());
            }
        }

        // Binary data, after any text written before it.
        public void WriteBytes(byte[] buffer, int index, int count)
        {
            _writer?.Flush();
            _response.OutputStream.Write(buffer, index, count);
        }

        public override void WriteLine() => Writer.Write("\r\n");

        public Stream OutputStream => _response.OutputStream;
    }
}
