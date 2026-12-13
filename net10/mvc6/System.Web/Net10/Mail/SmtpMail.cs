// 4.8's obsolete System.Web.Mail. 4.8 sent through the CDOSYS/CDONTS COM objects; here SmtpMail.Send builds a
// System.Net.Mail.MailMessage and sends it with System.Net.Mail.SmtpClient. The CDO configuration fields 4.8 users put in
// MailMessage.Fields are honoured: .../smtpserver, .../smtpserverport, .../smtpauthenticate with .../sendusername and
// .../sendpassword, and .../smtpusessl. Without a server SmtpMail.SmtpServer, then "localhost", is used on port 25.
#nullable disable
#pragma warning disable CS0618 // the types are obsolete in 4.8 and use each other
using System.Collections;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mime;
using System.Text;
using NetMail = System.Net.Mail;

namespace System.Web.Mail {
  [Obsolete("The recommended alternative is System.Net.Mail.SmtpClient. http://go.microsoft.com/fwlink/?linkid=14202")]
  public class SmtpMail {
    const string CdoConfig = "http://schemas.microsoft.com/cdo/configuration/";
    static readonly object s_lock = new();
    static string s_server;

    SmtpMail() { }

    public static string SmtpServer {
      get => s_server ?? string.Empty;
      set => s_server = value;
    }

    public static void Send(string from, string to, string subject, string messageText) {
      var m = new MailMessage { From = from, To = to, Subject = subject, Body = messageText };
      Send(m);
    }

    public static void Send(MailMessage message) {
      ArgumentNullException.ThrowIfNull(message);
      lock (s_lock) {
        using var mail = ToNetMail(message, out var attachmentStreams);
        try {
          using var client = CreateClient(message);
          client.Send(mail);
        }
        finally {
          foreach (var s in attachmentStreams) s.Dispose();
        }
      }
    }

    static string Field(MailMessage message, string name) {
      var value = message.Fields[CdoConfig + name];
      return value?.ToString();
    }

    static NetMail.SmtpClient CreateClient(MailMessage message) {
      var host = Field(message, "smtpserver");
      if (string.IsNullOrEmpty(host)) host = string.IsNullOrEmpty(s_server) ? "localhost" : s_server;
      int port = int.TryParse(Field(message, "smtpserverport"), out var p) ? p : 25;
      var client = new NetMail.SmtpClient(host, port) { DeliveryMethod = NetMail.SmtpDeliveryMethod.Network };
      var auth = Field(message, "smtpauthenticate");
      if (auth == "1") client.Credentials = new NetworkCredential(Field(message, "sendusername"), Field(message, "sendpassword"));
      else if (auth == "2") client.UseDefaultCredentials = true;
      var ssl = Field(message, "smtpusessl");
      if (ssl != null && (ssl == "1" || ssl.Equals("true", StringComparison.OrdinalIgnoreCase))) client.EnableSsl = true;
      return client;
    }

    static void AddAddresses(NetMail.MailAddressCollection target, string list) {
      if (string.IsNullOrWhiteSpace(list)) return;
      foreach (var a in list.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) target.Add(a);
    }

    internal static NetMail.MailMessage ToNetMail(MailMessage message, out Stream[] attachmentStreams) {
      var mail = new NetMail.MailMessage();
      var streams = new System.Collections.Generic.List<Stream>();
      try {
        if (!string.IsNullOrEmpty(message.From)) mail.From = new NetMail.MailAddress(message.From);
        AddAddresses(mail.To, message.To);
        AddAddresses(mail.CC, message.Cc);
        AddAddresses(mail.Bcc, message.Bcc);
        mail.Subject = message.Subject ?? string.Empty;
        mail.Body = message.Body ?? string.Empty;
        mail.IsBodyHtml = message.BodyFormat == MailFormat.Html;
        mail.BodyEncoding = message.BodyEncoding;
        mail.SubjectEncoding = message.BodyEncoding;
        mail.Priority = message.Priority switch { MailPriority.High => NetMail.MailPriority.High, MailPriority.Low => NetMail.MailPriority.Low, _ => NetMail.MailPriority.Normal };
        if (message.UrlContentBase != null) mail.Headers["Content-Base"] = message.UrlContentBase;
        if (message.UrlContentLocation != null) mail.Headers["Content-Location"] = message.UrlContentLocation;
        foreach (DictionaryEntry h in message.Headers) if (h.Key != null) mail.Headers[h.Key.ToString()] = h.Value?.ToString();
        foreach (var item in message.Attachments) {
          if (item is not MailAttachment a) throw new HttpException($"Invalid mail attachment '{item}'.");
          var stream = new FileStream(a.Filename, FileMode.Open, FileAccess.Read, FileShare.Read);
          streams.Add(stream);
          var attachment = new NetMail.Attachment(stream, Path.GetFileName(a.Filename));
          // System.Net.Mail has no uuencode; 4.8's UUEncode attachments go out as base64.
          attachment.TransferEncoding = TransferEncoding.Base64;
          mail.Attachments.Add(attachment);
        }
      }
      catch {
        mail.Dispose();
        foreach (var s in streams) s.Dispose();
        throw;
      }
      attachmentStreams = streams.ToArray();
      return mail;
    }
  }

  [Obsolete("The recommended alternative is System.Net.Mail.MailMessage.IsBodyHtml. http://go.microsoft.com/fwlink/?linkid=14202")]
  public enum MailFormat {
    Text = 0,
    Html = 1,
  }

  [Obsolete("The recommended alternative is System.Net.Mail.MailPriority. http://go.microsoft.com/fwlink/?linkid=14202")]
  public enum MailPriority {
    Normal = 0,
    Low = 1,
    High = 2,
  }

  [Obsolete("The recommended alternative is System.Net.Mime.TransferEncoding. http://go.microsoft.com/fwlink/?linkid=14202")]
  public enum MailEncoding {
    UUEncode = 0,
    Base64 = 1,
  }

  [Obsolete("The recommended alternative is System.Net.Mail.Attachment. http://go.microsoft.com/fwlink/?linkid=14202")]
  public class MailAttachment {
    readonly string _filename;
    readonly MailEncoding _encoding;

    public string Filename => _filename;
    public MailEncoding Encoding => _encoding;

    public MailAttachment(string filename) : this(filename, MailEncoding.Base64) { }

    public MailAttachment(string filename, MailEncoding encoding) {
      _filename = filename;
      _encoding = encoding;
      try {
        File.Open(_filename, FileMode.Open, FileAccess.Read, FileShare.Read).Close();
      }
      catch {
        throw new HttpException($"Invalid mail attachment '{_filename}'.");
      }
    }
  }

  [Obsolete("The recommended alternative is System.Net.Mail.MailMessage. http://go.microsoft.com/fwlink/?linkid=14202")]
  public class MailMessage {
    readonly Hashtable _headers = new();
    readonly Hashtable _fields = new();
    readonly ArrayList _attachments = new();

    public string From { get; set; }
    public string To { get; set; }
    public string Cc { get; set; }
    public string Bcc { get; set; }
    public string Subject { get; set; }
    public MailPriority Priority { get; set; } = MailPriority.Normal;
    public string UrlContentBase { get; set; }
    public string UrlContentLocation { get; set; }
    public string Body { get; set; }
    public MailFormat BodyFormat { get; set; } = MailFormat.Text;
    public Encoding BodyEncoding { get; set; } = Encoding.Default;
    public IDictionary Headers => _headers;
    public IDictionary Fields => _fields;
    public IList Attachments => _attachments;
  }
}
